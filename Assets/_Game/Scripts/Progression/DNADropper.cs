using HunterVsDino.Enemies;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>
    /// Scene system: when a dino dies, rolls its <see cref="EnemyData.dnaChance"/> and drops a DNA
    /// sample of its species. (Taming gives DNA directly, see RunStats.)
    /// </summary>
    public class DNADropper : MonoBehaviour
    {
        [SerializeField] private DNAPickup dnaPrefab;

        private void OnEnable() => EnemyRegistry.EnemyDied += OnEnemyDied;
        private void OnDisable() => EnemyRegistry.EnemyDied -= OnEnemyDied;

        private void OnEnemyDied(EnemyController enemy)
        {
            var data = enemy.Data;
            if (dnaPrefab == null || data == null || data.dnaAmount <= 0) return;
            if (Random.value > data.dnaChance) return;

            var dna = HunterVsDino.Core.Pooling.Spawn(dnaPrefab, enemy.transform.position, Quaternion.identity, transform);
            // Slight offset so it doesn't sit exactly under the XP gem.
            dna.Init(data, data.dnaAmount, (Vector2)enemy.transform.position + Random.insideUnitCircle * 0.3f);
        }
    }
}
