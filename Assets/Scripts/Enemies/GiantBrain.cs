using UnityEngine;

namespace LastLamp
{
    internal enum GiantMode
    {
        Patrol,
        /// <summary>Going to where it heard a sound.</summary>
        Investigate,
        /// <summary>Going to a tower whose bell was rung.</summary>
        Answer,
        Search,
        /// <summary>Winding up a grab.</summary>
        Attack,
        /// <summary>Reeling from a burn.</summary>
        Burned,
        /// <summary>Down for good, with all its limbs burned.</summary>
        Fallen,
    }

    /// <summary>
    /// Decides what the giant is doing. It can't see: it goes by bells and by sounds close to it. It knows nothing about
    /// Unity components, so it can be tested on its own. Distances are along the ground from its middle, in metres.
    /// </summary>
    internal sealed class GiantBrain
    {
        /// <summary>A sound this close starts a grab.</summary>
        public const float CatchRange = 4.5f;
        /// <summary>How far the grab reaches when it lands, so there is room to get away during the wind-up.</summary>
        public const float GrabReach = 6f;
        public const float WindupSeconds = 1.3f;
        public const float SearchSeconds = 4f;
        public const float BellSearchSeconds = 8f;
        public const float BurnedSeconds = 3f;
        /// <summary>How close to a tower's spot its foot must be for that tower's lamp to burn it.</summary>
        public const float SpotRadius = 2.5f;

        float secondsLeft;

        public GiantMode Mode { get; private set; } = GiantMode.Patrol;

        /// <summary>The tower whose bell it is answering or searching at, or -1.</summary>
        public int Bell { get; private set; } = -1;

        /// <summary>The nearest of the Wick's states, which its animation and the colour of its seam go by.</summary>
        public EnemyState State
        {
            get
            {
                switch (Mode)
                {
                    case GiantMode.Investigate:
                    case GiantMode.Answer: return EnemyState.Investigate;
                    case GiantMode.Search: return EnemyState.Search;
                    case GiantMode.Attack: return EnemyState.Attack;
                    case GiantMode.Burned: return EnemyState.Stunned;
                    default: return EnemyState.Patrol;
                }
            }
        }

        bool IsBusy => Mode == GiantMode.Attack || Mode == GiantMode.Burned || Mode == GiantMode.Fallen;

        /// <summary>How far through a grab's wind-up it is, from 0 to 1, or 0 when it isn't grabbing.</summary>
        public float GrabProgress => Mode == GiantMode.Attack ? Mathf.Clamp01(1f - secondsLeft / WindupSeconds) : 0f;

        public void Reset() => Enter(GiantMode.Patrol, -1, 0f);

        /// <returns>True if it sets off for that tower.</returns>
        public bool HearBell(int bell)
        {
            if (IsBusy) return false;

            Enter(GiantMode.Answer, bell, 0f);
            return true;
        }

        /// <summary>A sound the player made in the open.</summary>
        /// <returns>True if it turns to the sound, to go there or to grab.</returns>
        public bool HearSound(float distance, float radius)
        {
            if (IsBusy || distance > radius) return false;

            if (distance <= CatchRange)
            {
                Enter(GiantMode.Attack, -1, WindupSeconds);
                return true;
            }

            // A bell is far louder than a footstep a little way off.
            if (Mode == GiantMode.Answer) return false;

            Enter(GiantMode.Investigate, -1, 0f);
            return true;
        }

        /// <summary>It has reached where it was going.</summary>
        public void Arrive()
        {
            if (Mode == GiantMode.Answer) Enter(GiantMode.Search, Bell, BellSearchSeconds);
            else if (Mode == GiantMode.Investigate) Enter(GiantMode.Search, -1, SearchSeconds);
        }

        public void Burn() => Enter(GiantMode.Burned, -1, BurnedSeconds);

        /// <summary>It goes down, and hears nothing more until it is reset.</summary>
        public void Fall() => Enter(GiantMode.Fallen, -1, 0f);

        /// <returns>True on the one tick in which a grab lands.</returns>
        public bool Tick(float deltaTime)
        {
            if (Mode == GiantMode.Fallen || (Mode != GiantMode.Search && !IsBusy)) return false;

            secondsLeft -= deltaTime;
            if (secondsLeft > 0f) return false;

            bool grabbed = Mode == GiantMode.Attack;
            if (grabbed) Enter(GiantMode.Search, -1, SearchSeconds);
            else Enter(GiantMode.Patrol, -1, 0f);
            return grabbed;
        }

        public static bool Burns(bool lampLit, float distanceFromSpot) => lampLit && distanceFromSpot <= SpotRadius;

        void Enter(GiantMode mode, int bell, float seconds)
        {
            Mode = mode;
            Bell = bell;
            secondsLeft = seconds;
        }
    }
}
