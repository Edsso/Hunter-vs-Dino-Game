using System.Collections.Generic;
using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.Enemies
{
    /// <summary>Every tamed dino fighting for the hunters, with who tamed it (for the per-hunter cap).</summary>
    public static class AllyRegistry
    {
        private static readonly List<EnemyController> allies = new();

        public static IReadOnlyList<EnemyController> All => allies;

        /// <summary>A dino was tamed (stats, DNA reward, effects listen here).</summary>
        public static event System.Action<EnemyController> AllyTamed;

        internal static void RaiseTamed(EnemyController ally) => AllyTamed?.Invoke(ally);

        public static void Register(EnemyController ally)
        {
            if (!allies.Contains(ally)) allies.Add(ally);
        }

        public static void Unregister(EnemyController ally) => allies.Remove(ally);

        public static int CountFor(Player owner)
        {
            int n = 0;
            for (int i = 0; i < allies.Count; i++) if (allies[i].AllyOwner == owner) n++;
            return n;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            allies.Clear();
            AllyTamed = null;
        }
    }
}
