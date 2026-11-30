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
    /// Also bends the Wick's spine forward while it walks, because the walk clip is upright and the Wick is hunched. The
    /// idle and the run are hunched already.
    /// Last, it sets the legs: the clips are borrowed from a body with other legs and shorter feet, so on the Wick the
    /// feet would sink and the knees would bend backward. Each leg is bent knee forward to put its foot where the clip
    /// has it, no lower than the floor, and claws that would go under are turned up level. While walking, the hips are
    /// also set high enough that the knees only bend, and don't buckle.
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
        // How far a knee points out to its side, for each unit it points ahead.
        const float KneeOut = 0.2f;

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
        [Tooltip("How far the knees give while walking, in metres: the hips ride this far below where the clip's own legs would carry them.")]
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
        // The hips and thighs as they were last left.
        Vector3 leftHips;
        Quaternion leftLeftThigh, leftRightThigh;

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

        void LateUpdate() => PoseOverClip();

        /// <summary>Bends the spine and sets the legs, on top of the pose the Animator has just written.</summary>
        internal void PoseOverClip()
        {
            if (animator == null) animator = GetComponent<Animator>();
            Transform hips = Bone(HumanBodyBones.Hips);
            Transform leftThigh = Bone(HumanBodyBones.LeftUpperLeg), rightThigh = Bone(HumanBodyBones.RightUpperLeg);
            // Off screen the Animator stops writing the pose, so one still as it was left mustn't be changed again, or the
            // changes would pile up until the Wick left its own bounds and never came back into view.
            if (hips.localPosition == leftHips && leftThigh.localRotation == leftLeftThigh &&
                rightThigh.localRotation == leftRightThigh) return;

            Bend(hunchWeight);

            float scale = transform.lossyScale.y;
            Transform leftFoot = Bone(HumanBodyBones.LeftFoot), rightFoot = Bone(HumanBodyBones.RightFoot);
            // Where the clip has the feet, and the floor under each.
            Vector3 left = leftFoot.position, right = rightFoot.position;
            float leftFloor = FloorUnder(left, StepUp * scale), rightFloor = FloorUnder(right, StepUp * scale);
            float leftAnkle = leftSole.ankleHeight * scale, rightAnkle = rightSole.ankleHeight * scale;

            // The walk clip's legs are nearly straight and reach well under the floor, furthest at each stride. Taken up
            // by the knees alone, that buckled them at every step, so the body rides up by as much, less the crouch. It
            // goes by the lower floor of the two, so one foot on a can doesn't bounce the whole body.
            float floor = Mathf.Min(leftFloor, rightFloor);
            float sunk = Mathf.Max(0f, floor + leftAnkle - left.y, floor + rightAnkle - right.y);
            float walking = HunchFor(animator.GetFloat(Speed));
            hips.position += Vector3.up * (walking * (sunk - walkDrop * scale));

            left.y = Mathf.Max(left.y, leftFloor + leftAnkle);
            right.y = Mathf.Max(right.y, rightFloor + rightAnkle);
            Stand(leftThigh, Bone(HumanBodyBones.LeftLowerLeg), leftFoot, Bone(HumanBodyBones.LeftToes), leftSole, left,
                leftFloor, -1f);
            Stand(rightThigh, Bone(HumanBodyBones.RightLowerLeg), rightFoot, Bone(HumanBodyBones.RightToes), rightSole, right,
                rightFloor, 1f);

            leftHips = hips.localPosition;
            leftLeftThigh = leftThigh.localRotation;
            leftRightThigh = rightThigh.localRotation;
        }

        // Bends the leg to put the ankle in its place, then turns up any claws still under the floor.
        void Stand(Transform upper, Transform lower, Transform foot, Transform toes, Sole sole, Vector3 ankle, float floor,
            float side)
        {
            MoveFoot(upper, lower, foot, ankle, side);

            Level(foot, sole.foot, floor);
            Level(toes, sole.toes, floor);

            // Whatever turning couldn't clear, the leg does.
            float under = floor - Mathf.Min(Lowest(foot, sole.foot), Lowest(toes, sole.toes));
            if (under > 0f) MoveFoot(upper, lower, foot, foot.position + Vector3.up * under, side);
        }

        Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);

        // Bends the leg to put the ankle there, keeping the foot turned as it was. The knee's direction is set outright
        // rather than taken from the clip: on the Wick's legs the borrowed clips bend it backward for part of each
        // stride, and a knee kept as it was found would snap from side to side.
        void MoveFoot(Transform upper, Transform lower, Transform foot, Vector3 ankle, float side)
        {
            Quaternion turned = foot.rotation;
            Vector3 knee = KneeSide(ankle - upper.position, transform.rotation, side);
            LimbIK.Reach(upper, lower, foot, ankle, knee);
            foot.rotation = turned;
        }

        /// <summary>
        /// Which way a knee points: ahead of the leg and a little out to its side. It swings with the leg, so it stays
        /// the leg's front with the foot kicked out behind or raised ahead.
        /// </summary>
        /// <param name="leg">From the hip to the ankle.</param>
        /// <param name="facing">How the whole body is turned.</param>
        /// <param name="side">-1 for the left leg, 1 for the right.</param>
        internal static Vector3 KneeSide(Vector3 leg, Quaternion facing, float side)
        {
            Vector3 ahead = facing * new Vector3(side * KneeOut, 0f, 1f);
            return Quaternion.FromToRotation(facing * Vector3.down, leg) * ahead;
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
