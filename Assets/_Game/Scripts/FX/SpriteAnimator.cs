using HunterVsDino.Core;
using UnityEngine;

namespace HunterVsDino.FX
{
    /// <summary>
    /// Flip-book walk cycle for pixel art plus "nothing is statuary" life: the frames play faster the
    /// faster the character moves, and when standing still it shows frame 0 with a small breathing bob.
    /// Also offers a quick scale pop (pickups, hits).
    /// </summary>
    public class SpriteAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 6f;
        [Tooltip("Speed (units/s) at which the cycle plays at framesPerSecond.")]
        [SerializeField] private float referenceSpeed = 3.5f;
        [Tooltip("Keep animating even when still (flying creatures).")]
        [SerializeField] private bool alwaysAnimate;
        [SerializeField] private float idleBobHeight = 0.02f;

        private float clock;
        private float speed;
        private Vector3 baseLocalPos;
        private Vector3 baseScale;
        private float popTime = -1f;
        private float popAmount;

        /// <summary>Current movement speed, set by whoever moves the character.</summary>
        public float Speed { set => speed = value; }

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            baseLocalPos = transform.localPosition;
            baseScale = transform.localScale;
        }

        public void SetFrames(Sprite[] newFrames)
        {
            frames = newFrames;
            clock = Random.value * 2f; // so a herd doesn't walk in perfect sync
            if (frames != null && frames.Length > 0 && spriteRenderer != null) spriteRenderer.sprite = frames[0];
        }

        public void SetAlwaysAnimate(bool value) => alwaysAnimate = value;

        /// <summary>Quick scale pop: 1 → 1+amount → 1 over 0.15 s.</summary>
        public void Pop(float amount = 0.15f)
        {
            popTime = 0f;
            popAmount = amount;
        }

        private void Update()
        {
            bool moving = alwaysAnimate || speed > 0.1f;
            Vector3 pos = baseLocalPos;

            if (frames != null && frames.Length > 1 && spriteRenderer != null)
            {
                if (moving)
                {
                    float rate = alwaysAnimate ? 1f : Mathf.Clamp(speed / referenceSpeed, 0.5f, 1.8f);
                    clock += Time.deltaTime * framesPerSecond * rate;
                    spriteRenderer.sprite = frames[(int)clock % frames.Length];
                }
                else
                {
                    spriteRenderer.sprite = frames[0];
                }
            }

            if (!moving)
            {
                clock += Time.deltaTime;
                pos.y += Mathf.Sin(clock * Mathf.PI) * idleBobHeight; // ~2 s breathing cycle
            }
            transform.localPosition = pos;

            if (popTime >= 0f)
            {
                popTime += Time.deltaTime;
                float t = Mathf.Clamp01(popTime / 0.15f);
                float k = t < 0.4f ? Ease.OutCubic(t / 0.4f) : 1f - Ease.OutCubic((t - 0.4f) / 0.6f);
                transform.localScale = baseScale * (1f + popAmount * k);
                if (t >= 1f) { popTime = -1f; transform.localScale = baseScale; }
            }
        }
    }
}
