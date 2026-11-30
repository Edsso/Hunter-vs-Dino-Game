using System.Collections.Generic;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>Experience left behind by a dead dino. Merged gems grow a little to show they're worth more.</summary>
    public class XPGem : Pickup
    {
        private static readonly List<XPGem> gems = new();

        [SerializeField] private SpriteRenderer spriteRenderer;

        private Vector3 baseScale;
        private bool scaleRead;

        public int Value { get; private set; }

        public static int ActiveCount => gems.Count;

        public void Init(int value, Vector2 position)
        {
            if (!scaleRead) { baseScale = transform.localScale; scaleRead = true; }
            Value = value;
            transform.localScale = baseScale;
            ResetPickup(position);
        }

        /// <summary>Absorb XP from a gem that wasn't spawned (too many on the ground).</summary>
        public void AddValue(int amount)
        {
            Value += amount;
            float grow = Mathf.Min(1.8f, 1f + Mathf.Log10(Value) * 0.4f);
            transform.localScale = baseScale * grow;
        }

        /// <summary>The closest gem nobody is pulling in yet (null if none).</summary>
        public static XPGem NearestIdle(Vector2 pos)
        {
            XPGem best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < gems.Count; i++)
            {
                if (gems[i].IsAttracted) continue;
                float d = ((Vector2)gems[i].transform.position - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = gems[i]; }
            }
            return best;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            gems.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            gems.Remove(this);
        }

        protected override void OnCollected(PlayerPickupCollector collector)
        {
            collector.Experience.AddXP(Value);
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.PickupXP, 0.45f);
            HunterVsDino.FX.ParticleFX.Sparkle(collector.transform.position, HunterVsDino.Core.Palette.AccentXP, 2);
            // XP comes in streams: a tiny pop only, no text (that would flood the screen).
            if (collector.Owner != null && collector.Owner.Motor.Animator != null) collector.Owner.Motor.Animator.Pop(0.05f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGems() => gems.Clear();
    }
}
