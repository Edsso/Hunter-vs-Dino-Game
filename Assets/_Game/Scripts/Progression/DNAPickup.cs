using System;
using HunterVsDino.Enemies;
using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>
    /// A DNA sample of one species. It is the currency kept between runs (meta-progression, Etapa 3).
    /// Collecting it raises <see cref="Collected"/>; the run's <c>RunStats</c> keeps the count.
    /// </summary>
    public class DNAPickup : Pickup
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        /// <summary>(species, amount, hunter who picked it up).</summary>
        public static event Action<EnemyData, int, Player> Collected;

        public EnemyData Species { get; private set; }
        public int Amount { get; private set; }

        public void Init(EnemyData species, int amount, Vector2 position)
        {
            Species = species;
            Amount = amount;
            ResetPickup(position);
        }

        protected override void OnCollected(PlayerPickupCollector collector)
        {
            Collected?.Invoke(Species, Amount, collector.Owner);
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.PickupDNA);
            HunterVsDino.FX.ParticleFX.Sparkle(collector.transform.position, HunterVsDino.Core.Palette.DNA, 8);
            HunterVsDino.FX.FloatingTextSystem.Show(collector.transform.position + Vector3.up * 0.8f,
                $"+{Amount} DNA", HunterVsDino.Core.Palette.DNA, 1.1f);
            if (collector.Owner != null && collector.Owner.Motor.Animator != null) collector.Owner.Motor.Animator.Pop(0.15f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvent() => Collected = null;
    }
}
