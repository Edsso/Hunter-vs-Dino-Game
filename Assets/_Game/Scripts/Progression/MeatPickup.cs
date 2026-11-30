using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>A piece of meat on the ground: heals the hunter who picks it up.</summary>
    public class MeatPickup : Pickup
    {
        [SerializeField] private float heal = 25f;

        public void Init(Vector2 position) => ResetPickup(position);

        protected override void OnCollected(PlayerPickupCollector collector)
        {
            if (collector.Owner != null) collector.Owner.Health.Heal(heal);
        }
    }
}
