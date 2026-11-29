using UnityEngine;

namespace LastLamp
{
    /// <summary>
    /// The lever for a tower's big lamp. Throwing it lights the beam for a while, then it drops out again.
    /// The beam object holds the light and its safe zone, and is off until then.
    /// It sits where the player stands to throw it.
    /// </summary>
    public class LampLever : Usable
    {
        [Header("References")]
        [SerializeField] GameObject beam;
        [Tooltip("The pivot of the lever's handle. It tips about its X axis.")]
        [SerializeField] Transform handle;
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip clunk;

        [Header("Lamp")]
        [Tooltip("How long the lamp stays lit, in seconds. 0 leaves it on.")]
        [SerializeField] float litSeconds = 6f;
        [SerializeField] float thrownAngle = 70f;

        Quaternion handleRest;
        float timeLeft;

        public bool IsLit => beam.activeSelf;

        public override bool IsReady => !IsLit;
        public override string Prompt => "E  Light the lamp";

        void Awake()
        {
            handleRest = handle.localRotation;
            beam.SetActive(false);
        }

        public override void Use()
        {
            if (IsLit) return;

            timeLeft = litSeconds;
            Switch(true);
        }

        void Update()
        {
            if (!IsLit || litSeconds <= 0f) return;

            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) Switch(false);
        }

        void Switch(bool on)
        {
            beam.SetActive(on);
            handle.localRotation = on ? handleRest * Quaternion.Euler(thrownAngle, 0f, 0f) : handleRest;
            voice.PlayOneShot(clunk);
        }
    }
}
