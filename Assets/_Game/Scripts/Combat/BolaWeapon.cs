using System.Collections.Generic;
using HunterVsDino.Enemies;
using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.Combat
{
    /// <summary>
    /// Boleadeira: throws bolas that wrap a dino's legs. A weakened dino (health at or below
    /// <see cref="tameHealthThreshold"/>) is tamed and fights for the hunter for EffectDuration seconds,
    /// up to the hunter's ally cap. Otherwise the bola hurts it and holds it in place for a moment.
    /// Prefers tameable targets, so it acts as a "finisher" alongside damage weapons.
    /// </summary>
    public class BolaWeapon : Weapon
    {
        [SerializeField] private BolaProjectile bolaPrefab;
        [SerializeField, Range(0.05f, 1f)] private float tameHealthThreshold = 0.3f;
        [Tooltip("Root on dinos that couldn't be tamed.")]
        [SerializeField] private float rootOnHit = 1.2f;

        private readonly List<EnemyController> picked = new();
        private Player owner;
        private float nextThrowTime;

        protected override void OnInit()
        {
            owner = GetComponentInParent<Player>();
            nextThrowTime = 0f;
        }

        private int MaxAllies => ownerStats != null ? ownerStats.MaxAllies : 3;
        private bool HasAllySlot => owner != null && AllyRegistry.CountFor(owner) < MaxAllies;

        public bool IsTameable(EnemyController e) =>
            e.CanBeTamed && e.Health.Normalized <= tameHealthThreshold;

        private void Update()
        {
            if (data == null || bolaPrefab == null || Time.time < nextThrowTime) return;

            picked.Clear();
            int count = ProjectileCount;
            Vector2 origin = Origin;
            for (int i = 0; i < count; i++)
            {
                var target = PickTarget(origin);
                if (target == null) break;
                picked.Add(target);
            }
            if (picked.Count == 0) return;

            foreach (var t in picked)
            {
                var bola = HunterVsDino.Core.Pooling.Spawn(bolaPrefab, origin, Quaternion.identity);
                bola.Launch(this, t, ProjectileSpeed, data);
            }
            PlayFireSound();
            nextThrowTime = Time.time + Cooldown;
        }

        /// <summary>Nearest tameable dino in range if we have room for an ally, else the nearest dino.</summary>
        private EnemyController PickTarget(Vector2 origin)
        {
            EnemyController bestTame = null, bestAny = null;
            float tameD = data.range * data.range, anyD = tameD;
            bool slot = HasAllySlot;
            var all = EnemyRegistry.All;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (picked.Contains(e)) continue;
                float d = ((Vector2)e.transform.position - origin).sqrMagnitude;
                if (d < anyD) { anyD = d; bestAny = e; }
                if (slot && d < tameD && IsTameable(e)) { tameD = d; bestTame = e; }
            }
            return bestTame != null ? bestTame : bestAny;
        }

        /// <summary>Called by a bola when it reaches its target.</summary>
        public void OnBolaHit(EnemyController e)
        {
            if (e == null || e.IsAlly || e.Health.IsDead) return;

            if (IsTameable(e) && HasAllySlot)
            {
                e.BecomeAlly(owner, EffectDuration);
                return;
            }

            e.Health.TakeDamage(Damage);
            if (!e.Health.IsDead) e.Root(rootOnHit);
        }
    }
}
