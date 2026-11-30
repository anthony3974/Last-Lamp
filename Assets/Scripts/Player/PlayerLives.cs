using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// Being caught costs a life and returns the player to their last checkpoint.
    /// Running out of lives refills them and sends the player back to the level's first checkpoint.
    /// The pause menu can also send the player back to their last checkpoint, without costing a life.
    /// The level sets its first checkpoint when it loads (<see cref="StartLevel"/>).
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerLives : MonoBehaviour
    {
        [SerializeField] int maxLives = 3;

        PlayerController player;
        Checkpoint firstCheckpoint;
        Checkpoint current;
        // False until the player has stood on the current checkpoint: a level may start some way from its first one.
        bool onCurrent;
        readonly HashSet<Checkpoint> reachedBefore = new HashSet<Checkpoint>();

        /// <summary>Raised after each catch. True means that catch used up the last life.</summary>
        public event Action<bool> Caught;

        /// <summary>Raised each time the player is sent back to a checkpoint: after a catch, or a restart from the pause menu.</summary>
        public event Action SentBack;

        /// <summary>Raised the first time the player reaches each checkpoint, not counting one the level starts them on.</summary>
        public event Action<Checkpoint> CheckpointReached;

        /// <summary>
        /// Raised when what a saved game holds changes in play: the player comes onto a checkpoint, the level's first one
        /// included, or is caught.
        /// </summary>
        public event Action Progressed;

        public int Lives { get; private set; }

        /// <summary>The checkpoint last touched or been sent back to, or null if there has been none since the level began.</summary>
        public Checkpoint ReachedCheckpoint => onCurrent ? current : null;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            Lives = maxLives;
        }

        /// <summary>
        /// A new level begins, with the player already at its start: full lives, and its first checkpoint to fall back on.
        /// Starting on that checkpoint counts as reaching it; a level that starts some way off announces it like any other.
        /// </summary>
        public void StartLevel(Checkpoint first)
        {
            Lives = maxLives;
            reachedBefore.Clear();
            firstCheckpoint = first;
            current = first;
            onCurrent = false;
            if (first != null && Checkpoint.At(transform.position) == first) reachedBefore.Add(first);
        }

        /// <summary>
        /// Picks a saved game back up, once its level has started: its lives, and the checkpoint it was on, if it was on one.
        /// </summary>
        public void Restore(Checkpoint checkpoint, int savedLives)
        {
            Lives = Mathf.Clamp(savedLives, 1, maxLives);
            if (checkpoint == null) return;

            current = checkpoint;
            onCurrent = true;
            reachedBefore.Add(checkpoint);
        }

        /// <summary>
        /// The player walked into the next area of a joined world. Lives carry on. Its first checkpoint is now where losing
        /// the last life sends them, and where a catch sends them once the area with their checkpoint has unloaded.
        /// </summary>
        public void EnterArea(Checkpoint first)
        {
            if (first != null) firstCheckpoint = first;
        }

        void Update()
        {
            if (player.IsHidden) return;

            Checkpoint reached = Checkpoint.At(transform.position);
            if (reached == null || (reached == current && onCurrent)) return;

            current = reached;
            onCurrent = true;
            if (reachedBefore.Add(reached)) CheckpointReached?.Invoke(reached);
            Progressed?.Invoke();
        }

        public void Catch()
        {
            Lives--;
            bool outOfLives = Lives <= 0;

            if (outOfLives)
            {
                Lives = maxLives;
                current = firstCheckpoint;
            }

            SendBack();
            // They stand on it now. After a restart from the pause menu, Update finds that out; here the save can't wait.
            onCurrent = current != null;
            Caught?.Invoke(outOfLives);
            Progressed?.Invoke();
        }

        /// <summary>The pause menu's Restart from checkpoint: back to the last checkpoint, as after a catch, but free.</summary>
        public void RestartFromCheckpoint() => SendBack();

        void SendBack()
        {
            // In a joined world, the area that held the checkpoint may have unloaded behind the player.
            if (current == null) current = firstCheckpoint;
            if (current != null) player.Respawn(current.Position);
            SentBack?.Invoke();
        }
    }
}
