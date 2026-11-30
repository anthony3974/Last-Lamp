using System;
using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// Pressing Interact near a door opens or closes it. A hiding spot in reach takes the press instead, and so does
    /// a <see cref="Usable"/>, such as a bell rope or a lamp lever, which this works in the same way.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerDoors : MonoBehaviour
    {
        PlayerController player;

        /// <summary>The door Interact would open or close right now, or a locked one in reach, or null.</summary>
        public Door DoorInReach { get; private set; }

        /// <summary>The bell rope, lever or the like Interact would use right now, or null.</summary>
        public Usable UsableInReach { get; private set; }

        /// <summary>Raised as the player uses one.</summary>
        public event Action<Usable> Used;

        void Awake()
        {
            player = GetComponent<PlayerController>();
        }

        void Update()
        {
            DoorInReach = null;
            UsableInReach = null;
            if (player.IsHidden || HidingSpot.NearestInReach(transform.position) != null) return;

            Usable usable = Usable.NearestInReach(transform.position);
            if (usable != null)
            {
                UsableInReach = usable;
                if (player.InteractPressed && !player.IsAirborne)
                {
                    usable.Use();
                    Used?.Invoke(usable);
                }
                return;
            }

            Door door = Door.NearestInReach(transform.position);
            if (door == null || (!door.IsLocked && !door.CanToggle(transform.position))) return;

            DoorInReach = door;
            if (player.InteractPressed && !player.IsAirborne) door.Toggle(transform.position);
        }
    }
}
