using UnityEngine;

namespace LastLamp
{
    /// <summary>Turning bones to put an arm or a leg somewhere, over whatever the Animator has posed.</summary>
    internal static class LimbIK
    {
        /// <summary>Turns a bone so its child lies in the direction, part of the way by the weight.</summary>
        public static void Aim(Transform bone, Transform child, Vector3 direction, float weight = 1f)
        {
            Quaternion turn = Quaternion.FromToRotation(child.position - bone.position, direction);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.rotation;
        }

        /// <summary>Bends a two-bone limb so its end reaches the target, with the middle joint towards the given side.</summary>
        public static void Reach(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 jointSide, float weight = 1f)
        {
            Vector3 start = upper.position;
            float first = Vector3.Distance(start, lower.position), second = Vector3.Distance(lower.position, end.position);
            target = Vector3.Lerp(end.position, target, weight);

            Vector3 along = target - start;
            float distance = Mathf.Clamp(along.magnitude, Mathf.Abs(first - second) + 0.001f, first + second - 0.001f);
            along.Normalize();
            Vector3 side = Vector3.ProjectOnPlane(jointSide, along).normalized;

            float cos = Mathf.Clamp((first * first + distance * distance - second * second) / (2f * first * distance), -1f, 1f);
            Vector3 joint = start + along * (first * cos) + side * (first * Mathf.Sqrt(1f - cos * cos));
            Aim(upper, lower, joint - start);
            Aim(lower, end, start + along * distance - lower.position);
        }
    }
}
