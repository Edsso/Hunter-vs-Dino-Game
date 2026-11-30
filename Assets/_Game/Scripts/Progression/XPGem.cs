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
        }
    }
}
