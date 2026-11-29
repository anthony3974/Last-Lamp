using System;
using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// A tower's bell rope. Pulling it swings the bell, which tolls at each end of its swing and then settles.
    /// It sits where the player stands to pull it.
    /// </summary>
    public class BellRope : Usable
    {
        [Header("References")]
        [Tooltip("The pivot the bell hangs from. It swings about its X axis.")]
        [SerializeField] Transform bell;
        [Tooltip("The rope and its grip, which move down together as it is pulled.")]
        [SerializeField] Transform rope;
        [Tooltip("The grip on the rope, which the player's hands hold while they pull.")]
        [SerializeField] Transform grip;
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip toll;

        [Header("Ringing")]
        [Tooltip("How long one pull keeps the bell ringing, in seconds.")]
        [SerializeField] float ringSeconds = 6f;
        [Tooltip("Seconds for one swing there and back. It tolls twice in that time.")]
        [SerializeField] float swingSeconds = 1.6f;
        [SerializeField] float swingAngle = 40f;
        [Tooltip("How far the rope moves down as it is pulled, in metres.")]
        [SerializeField] float ropePull = 0.8f;
        [Tooltip("How long the first pull takes, so the rope answers the key press at once, in seconds.")]
        [SerializeField] float yankSeconds = 0.25f;

        Quaternion bellRest;
        Vector3 ropeRest;
        float elapsed;
        int tolls;

        public bool IsRinging { get; private set; }

        /// <summary>Raised as a pull starts the bell ringing.</summary>
        public event Action Pulled;

        public override bool IsReady => !IsRinging;
        public override string Prompt => "E  Ring the bell";
        public override Transform HandHold => grip;
        // They let go as the bell starts to die away.
        public override float HoldSeconds => ringSeconds - swingSeconds;

        void Awake()
        {
            bellRest = bell.localRotation;
            ropeRest = rope.localPosition;
        }

        public override void Use()
        {
            if (IsRinging) return;

            IsRinging = true;
            elapsed = 0f;
            tolls = 0;
            Pulled?.Invoke();
        }

        /// <returns>
        /// How far down the rope is, from 0 (at rest) to 1: a sharp first pull, then up and down once with each swing,
        /// dying away over the last one.
        /// </returns>
        internal static float RopeDrop(float elapsed, float yankSeconds, float swingSeconds, float ringSeconds)
        {
            if (elapsed < yankSeconds) return Mathf.SmoothStep(0f, 1f, elapsed / yankSeconds);

            float bob = 0.5f + 0.5f * Mathf.Cos((elapsed - yankSeconds) / swingSeconds * 2f * Mathf.PI);
            return bob * Mathf.Clamp01((ringSeconds - elapsed) / swingSeconds);
        }

        void Update()
        {
            if (!IsRinging) return;

            elapsed += Time.deltaTime;
            if (elapsed >= ringSeconds)
            {
                IsRinging = false;
                bell.localRotation = bellRest;
                rope.localPosition = ropeRest;
                return;
            }

            // It builds up over the first half swing and dies away over the last one.
            float strength = Mathf.Clamp01(elapsed / (swingSeconds * 0.5f)) * Mathf.Clamp01((ringSeconds - elapsed) / swingSeconds);
            float swing = Mathf.Sin(elapsed / swingSeconds * 2f * Mathf.PI) * strength;
            bell.localRotation = bellRest * Quaternion.Euler(swing * swingAngle, 0f, 0f);
            rope.localPosition = ropeRest + Vector3.down * (RopeDrop(elapsed, yankSeconds, swingSeconds, ringSeconds) * ropePull);

            // The ends of the swing fall a quarter of the way through it, then every half after that.
            if (elapsed >= swingSeconds * (0.25f + 0.5f * tolls))
            {
                tolls++;
                voice.PlayOneShot(toll);
            }
        }
    }
}
