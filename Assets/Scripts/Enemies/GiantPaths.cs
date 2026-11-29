using System.Collections.Generic;
using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// The ways the giant walks, so it never goes through the transformers: a spine running along Z down the middle of
    /// the yard, with a spur running along X from it to each point it must reach. Heights are ignored.
    /// </summary>
    internal sealed class GiantPaths
    {
        const float SameLine = 0.05f;

        readonly float spineX;
        readonly List<Vector2> ends = new List<Vector2>();
        readonly float spineFrom = float.MaxValue;
        readonly float spineTo = float.MinValue;

        /// <param name="spurEnds">Where each spur ends. The spine runs between the first and last of them along Z.</param>
        public GiantPaths(float spineX, IEnumerable<Vector3> spurEnds)
        {
            this.spineX = spineX;
            foreach (Vector3 end in spurEnds)
            {
                ends.Add(new Vector2(end.x, end.z));
                spineFrom = Mathf.Min(spineFrom, end.z);
                spineTo = Mathf.Max(spineTo, end.z);
            }
        }

        /// <returns>The point on the ways closest to this one.</returns>
        public Vector3 Nearest(Vector3 point)
        {
            var best = new Vector3(spineX, point.y, Mathf.Clamp(point.z, spineFrom, spineTo));
            foreach (Vector2 end in ends)
            {
                float x = Mathf.Clamp(point.x, Mathf.Min(spineX, end.x), Mathf.Max(spineX, end.x));
                var candidate = new Vector3(x, point.y, end.y);
                if ((candidate - point).sqrMagnitude < (best - point).sqrMagnitude) best = candidate;
            }
            return best;
        }

        /// <summary>The corners to walk through, in order, from one point on the ways to another.</summary>
        public void Route(Vector3 from, Vector3 to, List<Vector3> corners)
        {
            corners.Clear();
            if (Mathf.Abs(from.z - to.z) > SameLine)
            {
                corners.Add(new Vector3(spineX, from.y, from.z));
                corners.Add(new Vector3(spineX, from.y, to.z));
            }
            corners.Add(new Vector3(to.x, from.y, to.z));
        }
    }
}
