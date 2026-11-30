using HunterVsDino.Enemies;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>Scene system: any dino has a small chance to drop meat (the run's only steady healing).</summary>
    public class MeatDropper : MonoBehaviour
    {
        [SerializeField] private MeatPickup meatPrefab;
        [SerializeField, Range(0f, 1f)] private float dropChance = 0.01f;
        [Tooltip("Big dinos (size >= this) drop meat 5x more often.")]
        [SerializeField] private float bigDinoSize = 1.5f;

        private void OnEnable() => EnemyRegistry.EnemyDied += OnEnemyDied;
        private void OnDisable() => EnemyRegistry.EnemyDied -= OnEnemyDied;

        private void OnEnemyDied(EnemyController enemy)
        {
            if (meatPrefab == null || enemy.Data == null) return;
            float chance = enemy.Data.size >= bigDinoSize ? dropChance * 5f : dropChance;
            if (Random.value > chance) return;
            var meat = HunterVsDino.Core.Pooling.Spawn(meatPrefab, enemy.transform.position, Quaternion.identity, transform);
            meat.Init((Vector2)enemy.transform.position + Random.insideUnitCircle * 0.3f);
        }
    }
}
