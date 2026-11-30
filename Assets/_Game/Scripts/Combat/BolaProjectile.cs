using HunterVsDino.Enemies;
using UnityEngine;

namespace HunterVsDino.Combat
{
    /// <summary>
    /// A spinning bola that homes in on its target and reports the hit to the <see cref="BolaWeapon"/>.
    /// If the target dies or is tamed on the way, it keeps flying straight and fades out.
    /// </summary>
    public class BolaProjectile : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float maxLifetime = 2f;

        private BolaWeapon weapon;
        private EnemyController target;
        private float speed, expireTime;
        private Vector2 direction;

        public void Launch(BolaWeapon owner, EnemyController enemy, float flySpeed, WeaponData data)
        {
            weapon = owner;
            target = enemy;
            speed = flySpeed;
            expireTime = Time.time + maxLifetime;
            direction = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;

            transform.localScale = Vector3.one * data.projectileSize;
            if (spriteRenderer != null)
            {
                if (data.projectileSprite != null) spriteRenderer.sprite = data.projectileSprite;
                spriteRenderer.color = data.projectileColor;
            }
        }

        private void Update()
        {
            if (Time.time >= expireTime) { Destroy(gameObject); return; }
            transform.Rotate(0f, 0f, 900f * Time.deltaTime);

            bool targetValid = target != null && !target.Health.IsDead && !target.IsAlly;
            if (targetValid)
            {
                Vector2 to = (Vector2)target.transform.position - (Vector2)transform.position;
                float hitDistance = 0.3f + target.Data.size * 0.4f;
                if (to.magnitude <= hitDistance)
                {
                    if (weapon != null) weapon.OnBolaHit(target);
                    // Etapa 4 (performance): return to a pool instead of destroying.
                    Destroy(gameObject);
                    return;
                }
                direction = to.normalized;
            }

            transform.position += (Vector3)(direction * speed * Time.deltaTime);
        }
    }
}
