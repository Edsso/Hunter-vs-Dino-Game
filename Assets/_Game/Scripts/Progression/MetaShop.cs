using System.Collections.Generic;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>The list of upgrades the DNA shop sells.</summary>
    [CreateAssetMenu(fileName = "MetaShop", menuName = "Hunter vs Dino/Meta Shop")]
    public class MetaShop : ScriptableObject
    {
        public List<MetaUpgradeData> upgrades = new();

        public float Total(MetaStat stat)
        {
            float sum = 0f;
            foreach (var u in upgrades) if (u != null && u.stat == stat) sum += u.TotalValue;
            return sum;
        }
    }
}
