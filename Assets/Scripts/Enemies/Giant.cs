using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// The giant in the substation's yard: a Wick several times life size. Gives a <see cref="GiantBrain"/> its bells and
    /// sounds, walks it along its <see cref="GiantPaths"/> and burns a limb when a tower's lamp is lit with it there
    /// (<see cref="GiantBurns"/>). With both feet burned it crawls (<see cref="GiantCrawl"/>), and with all four it falls,
    /// which unlocks the control house. Burns stay after a catch, go with the last life, and are saved with the game.
    /// It sits on the floor at its middle, with the scaled-up Wick as a child.
    /// It has no collider and can't be punched. A catch is the same as any other: a life, and back to the checkpoint.
    /// </summary>
    [RequireComponent(typeof(AudioSource), typeof(GiantCrawl))]
    // Its pose goes over the Wick's, so it comes after it.
    [DefaultExecutionOrder(100)]
    public class Giant : MonoBehaviour, IWickDriver
    {
        [Serializable]
        public class Tower
        {
            public BellRope bell;
            public LampLever lamp;
            [Tooltip("Where the giant stands when it answers this bell.")]
            public Transform spot;
            [Tooltip("The limb this lamp burns: a foot, or a hand for an arm.")]
            public HumanBodyBones limb = HumanBodyBones.LeftFoot;
            [Tooltip("Shown on the limb once it is burned.")]
            public GameObject burnMark;

            [NonSerialized] public Action pulled;
        }

        // The blend value at which the Wick's Animator plays its walk.
        const float WalkClip = 1.8f;
        const float Arrived = 0.05f;
        // Higher than anything it could be mistaken for a roof.
        const float RoofSearch = 30f;

        [Header("References")]
        [SerializeField] Animator wick;
        [SerializeField] Renderer alertLight;
        [SerializeField] Tower[] towers;
        [Tooltip("Where it wanders between bells, in order. Each must be on a spur to one of the towers' spots.")]
        [SerializeField] Transform[] patrol;
        [Tooltip("The control house's door. Locked until the giant is down.")]
        [SerializeField] Door controlDoor;
        [SerializeField] AudioClip heardSound;
        [SerializeField] AudioClip grabSound;
        [SerializeField] AudioClip burnSound;

        [Header("Movement")]
        [Tooltip("Metres per second.")]
        [SerializeField] float walkSpeed = 4.9f;
        [Tooltip("How fast the Wick's animations play, so the planted foot doesn't slide at the walking speed.")]
        [SerializeField] float playback = 0.41f;
        [Tooltip("Each burned limb multiplies its speed by this.")]
        [SerializeField] float burnedSlowing = 0.75f;
        [Tooltip("Degrees per second.")]
        [SerializeField] float turnSpeed = 60f;
        [Tooltip("Seconds it waits at each patrol point.")]
        [SerializeField] float patrolPause = 2f;

        [Header("Going down (seconds)")]
        [Tooltip("How long it takes to get down on its hands and knees once both feet are burned.")]
        [SerializeField] float crawlSeconds = 2f;
        [Tooltip("How long it takes to fall once all four limbs are burned.")]
        [SerializeField] float fallSeconds = 1.8f;

        [Header("Feet on the floor (metres)")]
        [Tooltip("How far the idle reaches under the model's origin, which it is raised by.")]
        [SerializeField] float idleLift = 0.09f;
        [Tooltip("The same for the walk.")]
        [SerializeField] float walkLift = 0.39f;

        [Header("Hearing")]
        [Tooltip("A sound with one of these over it was made indoors, where the giant can't follow, so it is ignored.")]
        [SerializeField] LayerMask roofs;

        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        readonly GiantBrain brain = new GiantBrain();
        readonly List<Vector3> route = new List<Vector3>();
        readonly GiantBurns burns = new GiantBurns();

        PlayerController player;
        PlayerLives lives;
        AudioSource voice;
        MaterialPropertyBlock alertBlock;
        GiantPaths paths;
        Vector3 startPosition;
        Quaternion startRotation;
        Vector3 heardAt;
        GiantMode shownMode;
        int patrolIndex;
        float pauseLeft;
        bool walking;
        GiantCrawl body;
        float crawling;
        float fallen;

        /// <summary>The giant in the loaded level, or null.</summary>
        public static Giant Current { get; private set; }

        /// <summary>Raised as a limb burns.</summary>
        public static event Action LimbBurned;

        public EnemyState State => brain.State;
        // Off its feet, the walk would only fight the crawl.
        public float ClipSpeed => walking && !burns.Crawls ? WalkClip : 0f;
        internal GiantMode Mode => brain.Mode;

        public int BurnedLimbs => burns.Count;
        /// <summary>Which limbs are burned, as a saved game keeps them.</summary>
        public int BurnMask => burns.Mask;

        float SpeedFactor => Mathf.Pow(burnedSlowing, BurnedLimbs);

        void Awake()
        {
            player = PlayerController.Current;
            lives = player.GetComponent<PlayerLives>();
            voice = GetComponent<AudioSource>();
            body = GetComponent<GiantCrawl>();
            alertBlock = new MaterialPropertyBlock();
            startPosition = transform.position;
            startRotation = transform.rotation;

            var spots = new List<Vector3>();
            foreach (Tower tower in towers) spots.Add(tower.spot.position);
            paths = new GiantPaths(startPosition.x, spots);

            // The burn marks follow its limbs even when it is off screen.
            wick.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            ClearBurns();
        }

        void OnEnable()
        {
            Current = this;
            Noise.Emitted += Hear;
            lives.SentBack += StartOver;
            lives.Caught += OnCaught;
            for (int i = 0; i < towers.Length; i++)
            {
                int bell = i;
                towers[i].pulled = () => HearBell(bell);
                towers[i].bell.Pulled += towers[i].pulled;
            }
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            Noise.Emitted -= Hear;
            lives.SentBack -= StartOver;
            lives.Caught -= OnCaught;
            foreach (Tower tower in towers) tower.bell.Pulled -= tower.pulled;
        }

        void Start() => ShowMode();

        // Every catch, and a restart from the pause menu, puts it back where it began. Its burns stay. Once down, it stays.
        void StartOver()
        {
            if (burns.Down) return;

            brain.Reset();
            transform.SetPositionAndRotation(startPosition, startRotation);
            route.Clear();
            patrolIndex = 0;
            pauseLeft = 0f;
            walking = false;
            ShowMode();
        }

        // Losing the last life starts the fight from the beginning.
        void OnCaught(bool outOfLives)
        {
            if (outOfLives) ClearBurns();
        }

        void ClearBurns()
        {
            burns.Clear();
            ShowBurns();
        }

        /// <summary>Takes up the burns of a saved game, already down on its knees, or flat, as they leave it.</summary>
        public void Restore(int mask)
        {
            burns.Restore(mask);
            if (burns.Down) brain.Fall();
            ShowBurns();
            ShowMode();
        }

        // The embers, the pose and the door all follow from the burns at once.
        void ShowBurns()
        {
            foreach (Tower tower in towers)
            {
                if (tower.burnMark != null) tower.burnMark.SetActive(burns.Has(tower.limb));
            }
            crawling = burns.Crawls ? 1f : 0f;
            fallen = burns.Down ? 1f : 0f;
            controlDoor.SetLocked(!burns.Down);
        }

        void HearBell(int bell)
        {
            if (brain.HearBell(bell)) GoTo(towers[bell].spot.position);
        }

        void Hear(NoiseEvent noise)
        {
            if (IsIndoors(noise.Position)) return;
            if (!brain.HearSound(FlatDistance(noise.Position), noise.Radius)) return;

            heardAt = noise.Position;
            if (brain.Mode == GiantMode.Investigate) GoTo(paths.Nearest(heardAt));
            else route.Clear();
        }

        bool IsIndoors(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 0.5f, Vector3.up, RoofSearch, roofs, QueryTriggerInteraction.Ignore);

        float FlatDistance(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        void Update()
        {
            // Time is frozen (paused, a level's end, or a level loading): nothing happens.
            if (Time.deltaTime <= 0f) return;

            if (brain.Tick(Time.deltaTime)) Grab();
            if (brain.Mode != shownMode) ShowMode();

            walking = false;
            switch (brain.Mode)
            {
                case GiantMode.Patrol:
                    Patrol();
                    break;
                case GiantMode.Investigate:
                case GiantMode.Answer:
                    if (Walk()) brain.Arrive();
                    break;
                case GiantMode.Search:
                    // Toward the tower whose bell it answered, or else toward the sound.
                    Face(brain.Bell >= 0 ? towers[brain.Bell].lamp.transform.position : heardAt);
                    break;
                case GiantMode.Attack:
                    Face(heardAt);
                    break;
            }

            CheckBurns();
            GoDown();
            wick.speed = playback * SpeedFactor;
        }

        // Onto its knees, and later flat. The door gives once it has hit the ground.
        void GoDown()
        {
            if (burns.Crawls) crawling = Mathf.MoveTowards(crawling, 1f, Time.deltaTime / crawlSeconds);
            if (!burns.Down || fallen >= 1f) return;

            fallen = Mathf.MoveTowards(fallen, 1f, Time.deltaTime / fallSeconds);
            if (fallen < 1f) return;

            controlDoor.SetLocked(false);
            Say(burnSound, 0.25f);
        }

        void Patrol()
        {
            if (patrol.Length == 0) return;

            if (pauseLeft > 0f)
            {
                pauseLeft -= Time.deltaTime;
                return;
            }

            if (route.Count == 0) GoTo(patrol[patrolIndex].position);
            if (!Walk()) return;

            patrolIndex = (patrolIndex + 1) % patrol.Length;
            pauseLeft = patrolPause;
        }

        void GoTo(Vector3 destination) => paths.Route(transform.position, destination, route);

        /// <returns>True once it is at the end of its route.</returns>
        bool Walk()
        {
            while (route.Count > 0 && FlatDistance(route[0]) <= Arrived) route.RemoveAt(0);
            if (route.Count == 0) return true;

            // It turns before it steps off, and only ever moves straight along its way, so it keeps clear of things.
            float facing = Face(route[0]);
            float step = walkSpeed * SpeedFactor * facing * facing * facing * facing * Time.deltaTime;
            var corner = new Vector3(route[0].x, transform.position.y, route[0].z);
            transform.position = Vector3.MoveTowards(transform.position, corner, step);
            walking = true;
            return false;
        }

        /// <returns>How squarely it faces the point, from 0 (side on or away) to 1.</returns>
        float Face(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return 1f;

            Quaternion toward = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, toward, turnSpeed * Time.deltaTime);
            return Mathf.Clamp01(Vector3.Dot(transform.forward, direction.normalized));
        }

        void Grab()
        {
            Vector3 position = player.transform.position;
            if (player.IsHidden || player.IsDodging || IsIndoors(position)) return;
            if (FlatDistance(position) <= GiantBrain.GrabReach) lives.Catch();
        }

        void CheckBurns()
        {
            foreach (Tower tower in towers)
            {
                if (!GiantBrain.Burns(tower.lamp.IsLit, FlatDistance(tower.spot.position))) continue;
                if (!burns.Burn(tower.limb)) continue;

                if (tower.burnMark != null) tower.burnMark.SetActive(true);
                if (burns.Down) brain.Fall();
                else brain.Burn();
                route.Clear();
                ShowMode();
                LimbBurned?.Invoke();
            }
        }

        void LateUpdate()
        {
            Transform model = wick.transform;
            Vector3 local = model.localPosition;
            local.y = Mathf.Lerp(idleLift, walkLift, wick.GetFloat(Speed) / WalkClip);
            model.localPosition = local;

            body.Pose(wick, new CrawlState
            {
                crawl = crawling,
                fall = fallen,
                shake = brain.Mode == GiantMode.Burned ? 1f : 0f,
                walking = walking,
                grab = brain.GrabProgress,
                grabAt = heardAt,
                leftArmBurned = burns.Has(HumanBodyBones.LeftHand),
                rightArmBurned = burns.Has(HumanBodyBones.RightHand),
            });

            foreach (Tower tower in towers)
            {
                if (burns.Has(tower.limb) && tower.burnMark != null) tower.burnMark.transform.position = BurnPoint(tower.limb);
            }
        }

        // The ember sits on a burned foot, or halfway along a burned arm's forearm.
        Vector3 BurnPoint(HumanBodyBones limb)
        {
            Vector3 end = wick.GetBoneTransform(limb).position;
            if (!GiantBurns.IsArm(limb)) return end;

            var elbow = limb == HumanBodyBones.LeftHand ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm;
            return Vector3.Lerp(wick.GetBoneTransform(elbow).position, end, 0.5f);
        }

        // The seam's colour, and a sound as it notices, grabs or is burned.
        void ShowMode()
        {
            shownMode = brain.Mode;
            // The seam goes dark once it is down.
            alertBlock.SetColor(BaseColor, shownMode == GiantMode.Fallen ? Color.black : AlertColours.For(brain.State));
            alertLight.SetPropertyBlock(alertBlock);

            if (shownMode == GiantMode.Investigate) Say(heardSound, 0.55f);
            else if (shownMode == GiantMode.Attack) Say(grabSound, 0.55f);
            else if (shownMode == GiantMode.Burned) Say(burnSound, 0.35f);
        }

        // Pitched far down from the Wick's own voice.
        void Say(AudioClip clip, float pitch)
        {
            voice.pitch = pitch;
            voice.PlayOneShot(clip);
        }
    }
}
