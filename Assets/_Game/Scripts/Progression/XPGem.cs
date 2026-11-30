using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>Experience left behind by a dead dino.</summary>
    public class XPGem : Pickup
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        public int Value { get; private set; }

        public void Init(int value, Vector2 position)
        {
            Value = value;
            ResetPickup(position);
        }

        protected override void OnCollected(PlayerPickupCollector collector)
        {
            collector.Experience.AddXP(Value);
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.PickupXP, 0.45f);
            HunterVsDino.FX.ParticleFX.Sparkle(collector.transform.position, HunterVsDino.Core.Palette.AccentXP, 2);
            // XP comes in streams: a tiny pop only, no text (that would flood the screen).
            if (collector.Owner != null && collector.Owner.Motor.Animator != null) collector.Owner.Motor.Animator.Pop(0.05f);
        }
    }
}
