using HunterVsDino.Core;
using HunterVsDino.Enemies;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>
    /// Scene system: whenever any dino dies, drops an XP gem worth its <see cref="EnemyData.xpValue"/>.
    /// Over <see cref="maxGems"/> gems on the ground, new XP merges into the nearest existing gem instead
    /// (no XP is lost and the object count stays bounded in long runs).
    /// </summary>
    public class XPDropper : MonoBehaviour
    {
        [SerializeField] private XPGem gemPrefab;
        [SerializeField, Min(10)] private int maxGems = 300;

        private void OnEnable() => EnemyRegistry.EnemyDied += OnEnemyDied;
        private void OnDisable() => EnemyRegistry.EnemyDied -= OnEnemyDied;

        private void OnEnemyDied(EnemyController enemy)
        {
            if (gemPrefab == null || enemy.Data == null || enemy.Data.xpValue <= 0) return;
            Vector2 pos = enemy.transform.position;

            if (XPGem.ActiveCount >= maxGems)
            {
                var target = XPGem.NearestIdle(pos);
                if (target != null) { target.AddValue(enemy.Data.xpValue); return; }
            }

            var gem = Pooling.Spawn(gemPrefab, pos, Quaternion.identity, transform);
            gem.Init(enemy.Data.xpValue, pos);
        }
    }
}
