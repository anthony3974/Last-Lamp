using System.Collections.Generic;
using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// Something in a level the player works with Interact, such as a bell rope or a lamp lever.
    /// <see cref="PlayerDoors"/> takes the press and the HUD shows the prompt.
    /// </summary>
    public abstract class Usable : MonoBehaviour
    {
        static readonly List<Usable> Active = new List<Usable>();

        [Header("Use")]
        [Tooltip("How close the player must be to use this, along the ground, in metres.")]
        [SerializeField] float reach = 1.5f;

        /// <summary>False while it can't be used again yet, such as a bell still ringing.</summary>
        public abstract bool IsReady { get; }

        /// <summary>What the HUD says Interact will do.</summary>
        public abstract string Prompt { get; }

        public abstract void Use();

        /// <summary>What the player takes in both hands while using this, or null if it needs none. They follow it as it moves.</summary>
        public virtual Transform HandHold => null;

        /// <summary>How long they keep hold, in seconds. Moving off lets go sooner.</summary>
        public virtual float HoldSeconds => 0f;

        protected virtual void OnEnable() => Active.Add(this);
        protected virtual void OnDisable() => Active.Remove(this);

        /// <returns>The closest ready one the point can reach on its own floor, or null if there is none.</returns>
        public static Usable NearestInReach(Vector3 point)
        {
            Usable nearest = null;
            float nearestDistance = float.MaxValue;

            foreach (var usable in Active)
            {
                if (!usable.IsReady || !LevelRules.SameLevel(usable.transform.position, point)) continue;

                Vector3 offset = usable.transform.position - point;
                offset.y = 0f;
                float distance = offset.magnitude;

                if (distance <= usable.reach && distance < nearestDistance)
                {
                    nearest = usable;
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, reach);
        }
    }
}
