using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>
    /// Applies the DNA-shop upgrades to the local hunter when a run starts (stats, XP gain, extra lives)
    /// and owns the run's card rerolls. Upgrades only change starting values; in-run upgrades stack on top.
    /// </summary>
    public class MetaProgression : MonoBehaviour
    {
        [SerializeField] private MetaShop shop;

        public int RerollsLeft { get; private set; }
        private bool applied;

        private void Update()
        {
            // Wait for the hunter to exist (first frame), then apply once.
            if (applied || shop == null || PlayerRegistry.All.Count == 0) return;
            applied = true;
            Apply(PlayerRegistry.All[0]);
        }

        private void Apply(Player player)
        {
            var stats = player.GetComponent<PlayerStats>();
            void Mod(StatType t, float v) { if (v != 0f) stats.Apply(new StatModifier { stat = t, value = v }); }

            Mod(StatType.MaxHealthFlat, shop.Total(MetaStat.MaxHealthFlat));
            Mod(StatType.DamagePercent, shop.Total(MetaStat.DamagePercent));
            Mod(StatType.MoveSpeedPercent, shop.Total(MetaStat.MoveSpeedPercent));
            Mod(StatType.MagnetRadiusPercent, shop.Total(MetaStat.MagnetPercent));
            player.Experience.XPMultiplier = 1f + shop.Total(MetaStat.XPPercent);
            player.RevivesLeft = Mathf.RoundToInt(shop.Total(MetaStat.Revives));
            RerollsLeft = Mathf.RoundToInt(shop.Total(MetaStat.Rerolls));
        }

        public bool UseReroll()
        {
            if (RerollsLeft <= 0) return false;
            RerollsLeft--;
            return true;
        }
    }
}
