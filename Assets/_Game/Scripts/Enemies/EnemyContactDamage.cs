using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.Enemies
{
    /// <summary>
    /// Contact damage, at most once per <see cref="hitInterval"/> per dino (being surrounded hurts more).
    /// Wild dinos hurt hunters and tamed allies; a tamed ally hurts wild dinos instead.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyContactDamage : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float hitInterval = 0.75f;
        [Tooltip("Allies hit harder than they did as enemies, so they stay useful as dino health scales up.")]
        [SerializeField, Min(0f)] private float allyDamageMultiplier = 3f;

        private EnemyController enemy;
        private float nextHitTime;

        private void Awake()
        {
            enemy = GetComponent<EnemyController>();
        }

        private void OnEnable()
        {
            nextHitTime = 0f;
        }

        private void OnCollisionEnter2D(Collision2D collision) => TryHit(collision);
        private void OnCollisionStay2D(Collision2D collision) => TryHit(collision);

        private void TryHit(Collision2D collision)
        {
            if (Time.time < nextHitTime || enemy.Data == null || enemy.Health.IsDead) return;

            var other = collision.collider;
            if (enemy.IsAlly)
            {
                if (!other.TryGetComponent(out EnemyController wild) || wild.IsAlly || wild.Health.IsDead) return;
                wild.Health.TakeDamage(enemy.ContactDamage * allyDamageMultiplier);
            }
            else if (other.TryGetComponent(out Player player))
            {
                if (player.IsDead) return;
                player.Health.TakeDamage(enemy.ContactDamage);
            }
            else if (other.TryGetComponent(out EnemyController ally) && ally.IsAlly && !ally.Health.IsDead)
            {
                ally.Health.TakeDamage(enemy.ContactDamage);
            }
            else return;

            nextHitTime = Time.time + hitInterval;
        }
    }
}
