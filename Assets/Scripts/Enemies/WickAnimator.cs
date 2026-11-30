using System;
using UnityEngine;

namespace LastLamp
{
    /// <summary>What moves a Wick's body: an <see cref="Enemy"/> or the <see cref="Giant"/>.</summary>
    public interface IWickDriver
    {
        EnemyState State { get; }

        /// <summary>The speed the Animator picks between idle, walk and run by.</summary>
        float ClipSpeed { get; }
    }

    /// <summary>
    /// Feeds an enemy's movement and state to the Wick's Animator. The animation never moves the enemy: whatever drives it does.
    /// Also bends the Wick's spine forward and lowers its hips while it walks, because the walk clip is upright with nearly
    /// straight knees and the Wick is hunched. The idle and the run are hunched already.
    /// Last, it keeps the feet on the floor: the clips are borrowed from a body with other legs and shorter feet, so on
    /// the Wick they would sink. A foot that is too low is lifted by bending its leg, and claws that would go under are
    /// turned up level.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class WickAnimator : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Attacking = Animator.StringToHash("Attacking");
        static readonly int Stunned = Animator.StringToHash("Stunned");

        static readonly HumanBodyBones[] SpineBones = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest };

        const string LookAroundLayer = "Look Around";
        const float SpeedDamping = 0.1f;
        // The Animator blends from the idle into the walk, then from the walk into the run, between these speeds.
        const float WalkSpeed = 1.8f;
        const float RunSpeed = 2.8f;
        // How far above the Wick's origin a floor can be for a foot to step onto it, in metres at life size.
        const float StepUp = 0.4f;

        /// <summary>The underside of one foot, measured on the model, in each bone's own space.</summary>
        [Serializable]
        internal class Sole
        {
            [Tooltip("How high the ankle is above the underside when the foot is flat, in metres at life size.")]
            public float ankleHeight;
            [Tooltip("Points on the underside that move with the foot bone.")]
            public Vector3[] foot;
            [Tooltip("Points on the underside, to the tips of the claws, that move with the toe bone.")]
            public Vector3[] toes;
        }

        [Tooltip("Seconds for the head to start or stop looking around when a search begins or ends.")]
        [SerializeField] float lookAroundBlend = 0.5f;
        [Tooltip("How far the spine bends forward at walking pace, in degrees, shared over its three bones.")]
        [SerializeField] float hunch = 21f;
        [Tooltip("Seconds for the hunch to come or go when the Wick grabs.")]
        [SerializeField] float hunchBlend = 0.3f;
        [Tooltip("How far the hips drop at walking pace, in metres. The feet stay where the clip puts them, so the knees bend.")]
        [SerializeField] float walkDrop = 0.12f;

        [Header("Feet on the floor")]
        [Tooltip("What the feet can stand on.")]
        [SerializeField] LayerMask ground;
        [SerializeField] Sole leftSole;
        [SerializeField] Sole rightSole;

        Animator animator;
        IWickDriver driver;
        int lookLayer;
        float lookWeight;
        float hunchWeight;
        // How far the hips were lowered this frame, which the feet are put back up by.
        float dropped;

        void Awake()
        {
            animator = GetComponent<Animator>();
            driver = GetComponentInParent<IWickDriver>();
            lookLayer = animator.GetLayerIndex(LookAroundLayer);
        }

        void Update()
        {
            EnemyState state = driver.State;
            animator.SetFloat(Speed, driver.ClipSpeed, SpeedDamping, Time.deltaTime);
            animator.SetBool(Attacking, state == EnemyState.Attack);
            animator.SetBool(Stunned, state == EnemyState.Stunned);

            float lookTarget = state == EnemyState.Search ? 1f : 0f;
            lookWeight = Mathf.MoveTowards(lookWeight, lookTarget, Time.deltaTime / lookAroundBlend);
            animator.SetLayerWeight(lookLayer, lookWeight);

            float hunchTarget = state == EnemyState.Attack ? 0f : HunchFor(animator.GetFloat(Speed));
            hunchWeight = Mathf.MoveTowards(hunchWeight, hunchTarget, Time.deltaTime / hunchBlend);
        }

        // Lowers the whole body. The legs are bent to suit once it is posed, in LateUpdate.
        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0) return;

            dropped = walkDrop * transform.lossyScale.y * HunchFor(animator.GetFloat(Speed));
            animator.bodyPosition += Vector3.down * dropped;
        }

        void LateUpdate()
        {
            Bend(hunchWeight);
            Stand(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, leftSole);
            Stand(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, rightSole);
            dropped = 0f;
        }

        // Puts the foot back where the clip had it before the hips dropped, so the knee bends, and no lower than the floor.
        void Stand(HumanBodyBones upperBone, HumanBodyBones lowerBone, HumanBodyBones footBone, HumanBodyBones toeBone, Sole sole)
        {
            Transform upper = animator.GetBoneTransform(upperBone), lower = animator.GetBoneTransform(lowerBone);
            Transform foot = animator.GetBoneTransform(footBone), toes = animator.GetBoneTransform(toeBone);
            float scale = transform.lossyScale.y;
            float floor = FloorUnder(foot.position, StepUp * scale);

            Vector3 ankle = foot.position + Vector3.up * dropped;
            ankle.y = Mathf.Max(ankle.y, floor + sole.ankleHeight * scale);
            MoveFoot(upper, lower, foot, ankle);

            Level(foot, sole.foot, floor);
            Level(toes, sole.toes, floor);

            // Whatever turning couldn't clear, the leg does.
            float under = floor - Mathf.Min(Lowest(foot, sole.foot), Lowest(toes, sole.toes));
            if (under > 0f) MoveFoot(upper, lower, foot, foot.position + Vector3.up * under);
        }

        // Bends the leg to put the ankle there, keeping the foot turned as it was and the knee bent the way it was.
        void MoveFoot(Transform upper, Transform lower, Transform foot, Vector3 ankle)
        {
            if ((ankle - foot.position).sqrMagnitude < 0.000001f) return;

            Quaternion turned = foot.rotation;
            Vector3 bend = lower.position - (upper.position + foot.position) * 0.5f;
            // A straight leg has no bend to keep, so its knee goes forward.
            LimbIK.Reach(upper, lower, foot, ankle, bend + transform.forward * (0.05f * transform.lossyScale.y));
            foot.rotation = turned;
        }

        float FloorUnder(Vector3 point, float stepUp)
        {
            var from = new Vector3(point.x, transform.position.y + stepUp, point.z);
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, stepUp * 3f, ground, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : transform.position.y;
        }

        static float Lowest(Transform bone, Vector3[] points)
        {
            float lowest = float.MaxValue;
            foreach (Vector3 point in points) lowest = Mathf.Min(lowest, bone.TransformPoint(point).y);
            return lowest;
        }

        /// <summary>
        /// Turns a bone up about its joint until none of its points is under the floor, going no further than level with
        /// the joint.
        /// </summary>
        internal static void Level(Transform bone, Vector3[] points, float floor)
        {
            foreach (Vector3 point in points)
            {
                Vector3 arm = bone.TransformPoint(point) - bone.position;
                float rise = Mathf.Min(floor - bone.position.y, 0f);
                var flat = new Vector3(arm.x, 0f, arm.z);
                if (arm.y >= rise || flat.sqrMagnitude < 0.000001f) continue;

                float length = arm.magnitude;
                rise = Mathf.Max(rise, -length);
                Vector3 raised = flat.normalized * Mathf.Sqrt(length * length - rise * rise) + Vector3.up * rise;
                bone.rotation = Quaternion.FromToRotation(arm, raised) * bone.rotation;
            }
        }

        internal static float HunchFor(float speed) =>
            Mathf.Min(Mathf.InverseLerp(0f, WalkSpeed, speed), 1f - Mathf.InverseLerp(WalkSpeed, RunSpeed, speed));

        /// <summary>Tips each spine bone forward on top of the animated pose, which the Animator writes again every frame.</summary>
        internal void Bend(float weight)
        {
            if (animator == null) animator = GetComponent<Animator>();
            Quaternion tip = Quaternion.AngleAxis(hunch * weight / SpineBones.Length, transform.right);
            foreach (HumanBodyBones bone in SpineBones)
            {
                Transform spine = animator.GetBoneTransform(bone);
                if (spine != null) spine.rotation = tip * spine.rotation;
            }
        }
    }
}
