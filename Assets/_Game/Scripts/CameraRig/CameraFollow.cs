using HunterVsDino.Core;
using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.CameraRig
{
    /// <summary>
    /// Smoothly follows a target and adds screen shake on top. With no target set it follows the local
    /// player (index 0 for now; in online co-op each client sets its own hunter).
    /// Shake uses the "trauma" model: impacts add trauma (0..1), offset = trauma² × noise, trauma decays.
    /// It runs on unscaled time so a hit-stop doesn't freeze the shake.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("Time to catch up with the target. 0 = locked to the target.")]
        [SerializeField] private float smoothTime = 0.15f;

        [Header("Shake")]
        [SerializeField] private float maxShakeOffset = 0.45f;
        [SerializeField] private float maxShakeAngle = 1.5f;
        [SerializeField] private float shakeFrequency = 22f;
        [SerializeField] private float traumaDecay = 1.6f;

        private Vector3 velocity;
        private Vector3 followPosition;
        private float trauma;
        private float seed;

        public Transform Target
        {
            get => target;
            set => target = value;
        }

        private void Awake()
        {
            followPosition = transform.position;
            seed = Random.value * 100f;
        }

        private void OnEnable() => Feel.ShakeRequested += AddTrauma;
        private void OnDisable() => Feel.ShakeRequested -= AddTrauma;

        public void AddTrauma(float amount)
        {
            if (!GameSettings.ScreenShake) return; // accessibility option
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                if (PlayerRegistry.All.Count > 0)
                {
                    target = PlayerRegistry.All[0].transform;
                    SnapToTarget();
                }
            }

            if (target != null)
            {
                Vector3 goal = new(target.position.x, target.position.y, followPosition.z);
                followPosition = smoothTime > 0f
                    ? Vector3.SmoothDamp(followPosition, goal, ref velocity, smoothTime)
                    : goal;
            }

            // Shake on top of the follow position (never fed back into it).
            float s = trauma * trauma;
            float t = Time.unscaledTime * shakeFrequency;
            Vector3 offset = new(
                (Mathf.PerlinNoise(seed, t) * 2f - 1f) * maxShakeOffset * s,
                (Mathf.PerlinNoise(seed + 10f, t) * 2f - 1f) * maxShakeOffset * s, 0f);
            float angle = (Mathf.PerlinNoise(seed + 20f, t) * 2f - 1f) * maxShakeAngle * s;

            transform.SetPositionAndRotation(followPosition + offset, Quaternion.Euler(0f, 0f, angle));
            trauma = Mathf.Max(0f, trauma - traumaDecay * Time.unscaledDeltaTime);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            followPosition = new Vector3(target.position.x, target.position.y, transform.position.z);
            transform.position = followPosition;
            velocity = Vector3.zero;
        }
    }
}
