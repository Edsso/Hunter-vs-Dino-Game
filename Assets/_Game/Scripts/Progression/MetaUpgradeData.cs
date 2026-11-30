using System.Collections.Generic;
using HunterVsDino.Core;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>What a permanent (DNA shop) upgrade improves. Append new values at the end only.</summary>
    public enum MetaStat
    {
        MaxHealthFlat,
        DamagePercent,
        MoveSpeedPercent,
        MagnetPercent,
        XPPercent,
        Rerolls,
        Revives
    }

    /// <summary>
    /// One permanent upgrade bought with DNA between runs. Each tier adds <see cref="valuePerTier"/>;
    /// tier N costs baseCost + costStep × N. Create via Assets > Create > Hunter vs Dino > Meta Upgrade.
    /// </summary>
    [CreateAssetMenu(fileName = "MetaUpgrade", menuName = "Hunter vs Dino/Meta Upgrade")]
    public class MetaUpgradeData : ScriptableObject
    {
        [Tooltip("Stable id used in the save file. Don't change it after release.")]
        public string id;
        public string displayName = "Upgrade";
        [Tooltip("{0} is replaced by the value per tier (e.g. '+{0} de vida máxima').")]
        public string description = "+{0}";
        public Color accentColor = Color.white;
        public MetaStat stat;
        public float valuePerTier = 1f;
        [Tooltip("Show the value as a percentage (0.05 → 5%).")]
        public bool percent;
        [Min(1)] public int maxTier = 5;
        [Min(0)] public int baseCost = 25;
        [Min(0)] public int costStep = 25;

        public int Tier => SaveData.Get(SaveSystem.Data.metaUpgrades, id);
        public bool IsMaxed => Tier >= maxTier;
        public int NextCost => baseCost + costStep * Tier;
        public bool CanAfford => !IsMaxed && SaveSystem.Data.dnaTotal >= NextCost;
        public float TotalValue => valuePerTier * Tier;

        public string ValueText(float v) => percent ? $"{v * 100f:0}%" : $"{v:0}";
        public string Description => string.Format(description, ValueText(valuePerTier));

        /// <summary>Spend DNA on the next tier. Saves immediately.</summary>
        public bool TryBuy()
        {
            if (!CanAfford) return false;
            var save = SaveSystem.Data;
            save.dnaTotal -= NextCost;
            SaveData.Add(save.metaUpgrades, id, 1);
            SaveSystem.Save();
            return true;
        }
    }
}
