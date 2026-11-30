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
            if (collector.Owner == null) return;
            collector.Owner.Health.Heal(heal);
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.PickupMeat);
            HunterVsDino.FX.ParticleFX.Sparkle(collector.transform.position, HunterVsDino.Core.Palette.Ally, 8);
            HunterVsDino.FX.FloatingTextSystem.Show(collector.transform.position + Vector3.up * 0.8f,
                $"+{heal:0}", HunterVsDino.Core.Palette.Ally, 1.2f);
            if (collector.Owner.Motor.Animator != null) collector.Owner.Motor.Animator.Pop(0.2f);
        }
    }
}
