using UnityEngine;

namespace LastLamp
{
    /// <summary>What the giant's body is doing while it is off its feet.</summary>
    internal struct CrawlState
    {
        /// <summary>From standing (0) to on its hands and knees (1).</summary>
        public float crawl;
        /// <summary>From crawling (0) to flat on the ground (1).</summary>
        public float fall;
        /// <summary>How hard it is reeling from a burn, from 0 to 1.</summary>
        public float shake;
        public bool walking;
        /// <summary>How far through a grab it is, from 0 (none) to 1 (the hand lands).</summary>
        public float grab;
        public Vector3 grabAt;
        public bool leftArmBurned;
        public bool rightArmBurned;
    }

    /// <summary>
    /// A stand-in crawl and fall for the giant, until it has animations of its own: poses the Wick's bones over whatever
    /// the Animator is playing. It goes on its knees with its burned feet held up behind, and on its hands, which step in
    /// turn with the opposite knee. A burned arm no longer steps: it drags, curled under the body. To grab, it raises a
    /// hand and brings it down. Everything is set outright each frame, so it can be applied while the game is paused.
    /// Lengths are in thigh or arm lengths unless they say metres, so they hold at any size.
    /// </summary>
    public class GiantCrawl : MonoBehaviour
    {
        [Header("Crawling")]
        [Tooltip("How far the back leans forward from upright, in degrees.")]
        [SerializeField] float lean = 78f;
        [Tooltip("How far the hips are behind its middle, in metres.")]
        [SerializeField] float hipsBack = 2.9f;
        [Tooltip("How far ahead of the hips each knee rests, in thighs.")]
        [SerializeField] float kneeAhead = 0.3f;
        [Tooltip("How far ahead of the shoulders each hand rests, in arms.")]
        [SerializeField] float handAhead = 0.45f;
        [Tooltip("How far out from the shoulders each hand rests, in arms.")]
        [SerializeField] float handOut = 0.12f;

        [Header("Heights (metres)")]
        [SerializeField] float kneeHeight = 0.45f;
        [SerializeField] float burnedFootHeight = 1.1f;
        [SerializeField] float handHeight = 0.3f;
        [Tooltip("The hips' height once it has fallen.")]
        [SerializeField] float fallenHipsHeight = 0.8f;

        [Header("Steps")]
        [Tooltip("How far a hand or knee travels in one step, in metres.")]
        [SerializeField] float stride = 1.6f;
        [Tooltip("How high a hand lifts between steps, in metres.")]
        [SerializeField] float lift = 0.8f;
        [Tooltip("The share of each step a hand or knee stays planted.")]
        [SerializeField, Range(0.5f, 0.9f)] float planted = 0.7f;

        // Turning on the spot steps as if it walked this many metres for each radian.
        const float TurnReach = 3f;

        float travelled;
        float stepping;
        Vector3 lastPosition;
        float lastHeading;

        /// <summary>
        /// Where a limb is in its step: how far ahead of its resting place, in strides, and how far it is lifted, from 0 to 1.
        /// While planted it moves back as fast as the body goes forward, so it stays put on the ground.
        /// </summary>
        internal static (float ahead, float lifted) Step(float cycle, float plantedShare)
        {
            float at = Mathf.Repeat(cycle, 1f);
            if (at < plantedShare) return (0.5f - at / plantedShare, 0f);

            float swing = (at - plantedShare) / (1f - plantedShare);
            return (Mathf.SmoothStep(-0.5f, 0.5f, swing), Mathf.Sin(swing * Mathf.PI));
        }

        internal void Pose(Animator wick, in CrawlState state)
        {
            Walked(state.walking);
            float weight = Mathf.SmoothStep(0f, 1f, state.crawl);
            if (weight <= 0f) return;

            // It drops like a weight: slowly, then all at once.
            float fall = state.fall * state.fall;
            Vector3 forward = transform.forward, right = transform.right;
            float floor = transform.position.y;

            Transform hips = Bone(wick, HumanBodyBones.Hips);
            Transform neck = Bone(wick, HumanBodyBones.Neck);
            Transform leftThigh = Bone(wick, HumanBodyBones.LeftUpperLeg);
            float thigh = Distance(leftThigh, Bone(wick, HumanBodyBones.LeftLowerLeg));
            float hipsHeight = kneeHeight + thigh * Mathf.Sqrt(1f - kneeAhead * kneeAhead);

            Vector3 rest = transform.position - forward * hipsBack;
            rest.y = floor + Mathf.Lerp(hipsHeight, fallenHipsHeight, fall);
            rest += right * (Mathf.Sin(Time.time * 28f) * 0.25f * state.shake * (1f - state.fall));
            hips.position = Vector3.Lerp(hips.position, rest, weight);

            Vector3 back = Quaternion.AngleAxis(Mathf.Lerp(lean, 92f, fall), right) * Vector3.up;
            Aim(hips, neck, back, weight);
            // The head comes up to look where it is going, and drops when it falls.
            Vector3 raised = Vector3.Slerp((forward + Vector3.up * 0.7f).normalized, (forward - Vector3.up * 0.15f).normalized, fall);
            Aim(neck, Bone(wick, HumanBodyBones.Head), raised, weight);

            Leg(wick, true, weight, fall);
            Leg(wick, false, weight, fall);
            Arm(wick, true, weight, fall, state);
            Arm(wick, false, weight, fall, state);
        }

        // Counts the ground covered, which the steps go by, and eases the steps in and out as it sets off and stops.
        void Walked(bool walking)
        {
            Vector3 moved = transform.position - lastPosition;
            moved.y = 0f;
            float turned = Mathf.Abs(Mathf.DeltaAngle(lastHeading, transform.eulerAngles.y)) * Mathf.Deg2Rad;
            lastPosition = transform.position;
            lastHeading = transform.eulerAngles.y;

            // A jump, back to where it began, isn't walking.
            if (moved.magnitude < 2f) travelled += moved.magnitude + turned * TurnReach;
            stepping = Mathf.MoveTowards(stepping, walking ? 1f : 0f, Time.deltaTime * 2f);
        }

        // The left hand steps with the right knee, and the other two half a step later.
        (float ahead, float lifted) StepOf(bool diagonal)
        {
            var step = Step(travelled * planted / stride + (diagonal ? 0f : 0.5f), planted);
            return (step.ahead * stride * stepping, step.lifted * stepping);
        }

        void Leg(Animator wick, bool left, float weight, float fall)
        {
            Transform upper = Bone(wick, left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            Transform lower = Bone(wick, left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            Transform foot = Bone(wick, left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            float side = left ? -1f : 1f;
            float thigh = Distance(upper, lower), shin = Distance(lower, foot);
            var step = StepOf(!left);

            float ahead = Mathf.Lerp(thigh * kneeAhead + step.ahead * 0.6f, -thigh, fall);
            Vector3 knee = upper.position + transform.forward * ahead + transform.right * (side * 0.4f);
            knee.y = transform.position.y + kneeHeight + step.lifted * lift * 0.4f * (1f - fall);
            // Where the thigh is too long to fit above the floor, it lies out further instead.
            Vector3 toKnee = knee - upper.position;
            var level = new Vector3(toKnee.x, 0f, toKnee.z);
            float flat = Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - toKnee.y * toKnee.y));
            if (level.magnitude < flat) toKnee = level.normalized * flat + Vector3.up * toKnee.y;
            Aim(upper, lower, toKnee, weight);

            // The shin trails behind, the burned foot held off the ground until it falls.
            float height = Mathf.Lerp(burnedFootHeight, kneeHeight, fall);
            float rise = Mathf.Clamp(height - (lower.position.y - transform.position.y), -shin * 0.9f, shin * 0.9f);
            Vector3 trail = -transform.forward * Mathf.Sqrt(shin * shin - rise * rise) + Vector3.up * rise;
            // Ahead of the rest of the body, or the foot would swing through the floor on the way down.
            Aim(lower, foot, trail, Mathf.Sqrt(weight));
        }

        void Arm(Animator wick, bool left, float weight, float fall, in CrawlState state)
        {
            Transform upper = Bone(wick, left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            Transform lower = Bone(wick, left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            Transform hand = Bone(wick, left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            float side = left ? -1f : 1f;
            float arm = Distance(upper, lower) + Distance(lower, hand);
            bool burned = left ? state.leftArmBurned : state.rightArmBurned;
            var step = StepOf(left);

            // A burned arm drags, drawn in under the chest.
            float ahead = burned ? arm * 0.1f : arm * handAhead + step.ahead;
            float raise = burned ? 0f : step.lifted * lift;
            Vector3 target = upper.position + transform.forward * Mathf.Lerp(ahead, arm * 0.6f, fall)
                + transform.right * (side * arm * Mathf.Lerp(burned ? 0f : handOut, 0.22f, fall));
            target.y = transform.position.y + handHeight + raise * (1f - fall);

            if (state.grab > 0f && GrabbingArm(state) == (left ? -1 : 1)) target = Grab(upper.position, target, arm, state);

            // Elbows up and back, as a crawler's are, held in clear of what it passes; low once it has fallen.
            Vector3 elbowSide = transform.right * (side * Mathf.Lerp(0.3f, 0.2f, fall)) + Vector3.up * Mathf.Lerp(0.7f, 0.35f, fall)
                - transform.forward * Mathf.Lerp(0.7f, 0.8f, fall);
            Reach(upper, lower, hand, target, elbowSide, weight);

            Transform finger = wick.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            if (finger != null) Aim(hand, finger, transform.forward - Vector3.up * 0.15f, weight);
        }

        // The arm on the side the sound came from, unless it is burned: -1 left, 1 right, 0 with neither left to use.
        int GrabbingArm(in CrawlState state)
        {
            int near = Vector3.Dot(state.grabAt - transform.position, transform.right) < 0f ? -1 : 1;
            bool nearBurned = near < 0 ? state.leftArmBurned : state.rightArmBurned;
            bool farBurned = near < 0 ? state.rightArmBurned : state.leftArmBurned;
            if (!nearBurned) return near;
            return farBurned ? 0 : -near;
        }

        // Up high for most of the wind-up, as the warning, then down on the spot.
        Vector3 Grab(Vector3 shoulder, Vector3 resting, float arm, in CrawlState state)
        {
            Vector3 high = shoulder + transform.forward * (arm * 0.35f) + Vector3.up * (arm * 0.55f);
            Vector3 down = new Vector3(state.grabAt.x, transform.position.y + handHeight, state.grabAt.z);
            return state.grab < 0.75f
                ? Vector3.Lerp(resting, high, Mathf.SmoothStep(0f, 1f, state.grab / 0.5f))
                : Vector3.Lerp(high, down, (state.grab - 0.75f) / 0.25f);
        }

        /// <summary>Bends a two-bone limb so its end reaches the target, with the middle joint towards the given side.</summary>
        internal static void Reach(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 jointSide, float weight)
        {
            Vector3 start = upper.position;
            float first = Distance(upper, lower), second = Distance(lower, end);
            target = Vector3.Lerp(end.position, target, weight);

            Vector3 along = target - start;
            float distance = Mathf.Clamp(along.magnitude, Mathf.Abs(first - second) + 0.001f, first + second - 0.001f);
            along.Normalize();
            Vector3 side = Vector3.ProjectOnPlane(jointSide, along).normalized;

            float cos = Mathf.Clamp((first * first + distance * distance - second * second) / (2f * first * distance), -1f, 1f);
            Vector3 joint = start + along * (first * cos) + side * (first * Mathf.Sqrt(1f - cos * cos));
            Aim(upper, lower, joint - start, 1f);
            Aim(lower, end, start + along * distance - lower.position, 1f);
        }

        // Turns a bone so its child lies in the direction, part of the way by the weight.
        static void Aim(Transform bone, Transform child, Vector3 direction, float weight)
        {
            Quaternion turn = Quaternion.FromToRotation(child.position - bone.position, direction);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.rotation;
        }

        static Transform Bone(Animator wick, HumanBodyBones bone) => wick.GetBoneTransform(bone);

        static float Distance(Transform from, Transform to) => Vector3.Distance(from.position, to.position);
    }
}
