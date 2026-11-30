using System;
using HunterVsDino.Combat;
using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.Enemies
{
    /// <summary>
    /// Generic dinosaur: takes its look and stats from an <see cref="EnemyData"/> and walks toward the
    /// nearest hunter. Special behaviours (charge, roar...) are extra components on a prefab variant;
    /// they take over movement with <see cref="SetVelocityOverride"/> and use the action lock so two
    /// behaviours never act at the same time.
    /// A tamed dino (<see cref="BecomeAlly"/>) switches sides for a while: it leaves the enemy registry,
    /// moves to the Ally layer and hunts the nearest enemy instead of the hunter.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public class EnemyController : MonoBehaviour
    {
        [SerializeField] private EnemyData data;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("As an ally")]
        [SerializeField] private Color allyTint = new(0.35f, 1f, 0.45f);
        [SerializeField, Range(0f, 1f)] private float allyTintAmount = 0.6f;
        [SerializeField] private float allySpeedMultiplier = 1.2f;
        [Tooltip("Allies stop following when this close to their hunter (no enemy around).")]
        [SerializeField] private float allyFollowDistance = 2f;
        [Tooltip("Allies look for enemies within this distance.")]
        [SerializeField] private float allySearchRadius = 12f;

        [Header("Feel")]
        [Tooltip("Push away from the hunter on each hit, divided by sqrt(mass): raptors fly, bosses barely move.")]
        [SerializeField] private float knockbackStrength = 2.5f;
        [SerializeField] private float knockbackDecay = 18f;
        [SerializeField] private float maxKnockback = 6f;
        [SerializeField] private HunterVsDino.FX.SpriteAnimator animator;

        private Vector2 knockback;

        private Rigidbody2D body;
        private float rootedUntil;
        private bool hasVelocityOverride;
        private Vector2 velocityOverride;
        private object actionOwner;
        private int originalLayer;
        private float allyUntil;

        public EnemyData Data => data;
        public Health Health { get; private set; }
        public SpriteRenderer SpriteRenderer => spriteRenderer;
        public Rigidbody2D Body => body;

        /// <summary>Contact damage after the difficulty multiplier of when it spawned.</summary>
        public float ContactDamage { get; private set; }

        /// <summary>Held in place (trap, bola). It can still be hit and still hurts on contact.</summary>
        public bool IsRooted => Time.time < rootedUntil;

        public bool IsAlly { get; private set; }
        public Player AllyOwner { get; private set; }
        public float AllyTimeLeft => IsAlly ? Mathf.Max(0f, allyUntil - Time.time) : 0f;

        /// <summary>Raised when this dino dies (XP drops and kill counters hook in here).</summary>
        public event Action<EnemyController> Died;
        /// <summary>Raised after <see cref="Init"/>: behaviours reset their state here (works with pooling).</summary>
        public event Action<EnemyController> Initialized;
        /// <summary>Raised when the dino is tamed.</summary>
        public event Action<EnemyController> Tamed;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            Health = GetComponent<Health>();
            Health.Died += OnDied;
            Health.Damaged += OnDamaged;
            originalLayer = gameObject.layer;
            if (data != null) ApplyData();
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.Died -= OnDied;
                Health.Damaged -= OnDamaged;
            }
        }

        private void OnDamaged(float amount)
        {
            if (!IsAlly) EnemyRegistry.RaiseDamaged(this, amount);

            // Knockback away from the nearest hunter (allies get pushed away from... nobody: skip).
            if (IsAlly || knockbackStrength <= 0f) return;
            Player p = PlayerRegistry.GetNearest(body.position);
            if (p == null) return;
            Vector2 away = body.position - (Vector2)p.transform.position;
            if (away.sqrMagnitude < 0.0001f) return;
            knockback += away.normalized * (knockbackStrength / Mathf.Sqrt(Mathf.Max(0.1f, body.mass)));
            knockback = Vector2.ClampMagnitude(knockback, maxKnockback);
        }

        private void OnDied()
        {
            Died?.Invoke(this);
            // Allies that fall don't give XP/DNA: they were already "won".
            if (!IsAlly) EnemyRegistry.RaiseDied(this);
            // Etapa 4 (performance): return to a pool instead of destroying.
            Destroy(gameObject);
        }

        /// <summary>
        /// Sets up this enemy for a new life. Called by the spawner right after creating it
        /// (and later, when pooling, every time it is reused).
        /// </summary>
        public void Init(EnemyData enemyData, Vector2 position, float healthMultiplier = 1f, float damageMultiplier = 1f)
        {
            if (IsAlly) LeaveAllySide();
            data = enemyData;
            rootedUntil = 0f;
            hasVelocityOverride = false;
            actionOwner = null;
            knockback = Vector2.zero;
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;
            ApplyData(healthMultiplier, damageMultiplier);
            Initialized?.Invoke(this);
        }

        private void ApplyData(float healthMultiplier = 1f, float damageMultiplier = 1f)
        {
            name = data.displayName;
            transform.localScale = Vector3.one * data.size;
            body.mass = data.mass;
            Health.ResetHealth(data.maxHealth * healthMultiplier);
            ContactDamage = data.contactDamage * damageMultiplier;
            if (spriteRenderer != null)
            {
                if (data.sprite != null) spriteRenderer.sprite = data.sprite;
                spriteRenderer.color = data.color;
            }
            if (animator != null)
            {
                bool hasCycle = data.walkFrames != null && data.walkFrames.Length > 1;
                animator.SetFrames(hasCycle ? data.walkFrames : null);
                // Flyers flap all the time.
                animator.SetAlwaysAnimate(gameObject.layer == LayerMask.NameToLayer("EnemyFlying"));
            }
        }

        // ---------- Taming ----------

        public bool CanBeTamed => !IsAlly && data != null && !data.isBoss && !Health.IsDead;

        /// <summary>Switch sides for <paramref name="duration"/> seconds, fighting for <paramref name="owner"/>.</summary>
        public void BecomeAlly(Player owner, float duration)
        {
            if (!CanBeTamed) return;

            IsAlly = true;
            AllyOwner = owner;
            allyUntil = Time.time + duration;

            EnemyRegistry.Unregister(this);
            AllyRegistry.Register(this);
            SetLayerRecursive(LayerMask.NameToLayer("Ally"));

            rootedUntil = 0f;
            EndAction(actionOwner);
            Health.ResetHealth(Health.Max); // back to full: a fresh companion
            if (spriteRenderer != null) spriteRenderer.color = Color.Lerp(data.color, allyTint, allyTintAmount);

            Tamed?.Invoke(this);
            AllyRegistry.RaiseTamed(this);
        }

        private void LeaveAllySide()
        {
            AllyRegistry.Unregister(this);
            IsAlly = false;
            AllyOwner = null;
            SetLayerRecursive(originalLayer);
            if (isActiveAndEnabled) EnemyRegistry.Register(this);
        }

        private void SetLayerRecursive(int layer)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Ally time is over: the dino runs back to the wild.</summary>
        private void Dismiss()
        {
            AllyRegistry.Unregister(this);
            // Etapa 4 (performance): return to a pool instead of destroying.
            Destroy(gameObject);
        }

        // ---------- Hooks for behaviours ----------

        /// <summary>Stops the dino for <paramref name="seconds"/>. Bosses shake it off 4x faster.</summary>
        public void Root(float seconds)
        {
            if (data != null && data.isBoss) seconds *= 0.25f;
            rootedUntil = Mathf.Max(rootedUntil, Time.time + seconds);
        }

        /// <summary>Move with this velocity instead of chasing (a charge, a windup that stands still...).</summary>
        public void SetVelocityOverride(Vector2 velocity)
        {
            hasVelocityOverride = true;
            velocityOverride = velocity;
        }

        public void ClearVelocityOverride() => hasVelocityOverride = false;

        /// <summary>True while some behaviour is in the middle of an action.</summary>
        public bool IsBusy => actionOwner != null;

        /// <summary>Claim the dino for an action. Fails if another behaviour is acting.</summary>
        public bool TryBeginAction(object owner)
        {
            if (actionOwner != null && actionOwner != owner) return false;
            actionOwner = owner;
            return true;
        }

        public void EndAction(object owner)
        {
            if (owner == null || actionOwner != owner) return;
            actionOwner = null;
            hasVelocityOverride = false;
        }

        /// <summary>
        /// Unit vector toward what this dino is after: the nearest hunter, or for an ally the nearest
        /// enemy (zero and distance = MaxValue if there is nothing to chase).
        /// </summary>
        public Vector2 DirectionToTarget(out float distance)
        {
            Vector2 targetPos;
            if (IsAlly)
            {
                var enemy = EnemyRegistry.GetNearest(body.position, allySearchRadius);
                if (enemy == null) { distance = float.MaxValue; return Vector2.zero; }
                targetPos = enemy.transform.position;
            }
            else
            {
                Player target = PlayerRegistry.GetNearest(body.position);
                if (target == null) { distance = float.MaxValue; return Vector2.zero; }
                targetPos = target.transform.position;
            }

            Vector2 to = targetPos - body.position;
            distance = to.magnitude;
            return distance > 0.0001f ? to / distance : Vector2.zero;
        }

        private void OnEnable()
        {
            if (IsAlly) AllyRegistry.Register(this);
            else EnemyRegistry.Register(this);
        }

        private void OnDisable()
        {
            EnemyRegistry.Unregister(this);
            AllyRegistry.Unregister(this);
        }

        private void Update()
        {
            if (IsAlly && Time.time >= allyUntil) Dismiss();
        }

        private void FixedUpdate()
        {
            knockback = Vector2.MoveTowards(knockback, Vector2.zero, knockbackDecay * Time.fixedDeltaTime);

            if (IsRooted || data == null)
            {
                body.linearVelocity = Vector2.zero;
                if (animator != null) animator.Speed = 0f;
                return;
            }

            if (hasVelocityOverride)
            {
                body.linearVelocity = velocityOverride + knockback;
                if (animator != null) animator.Speed = velocityOverride.magnitude;
                return;
            }

            Vector2 dir = DirectionToTarget(out _);
            float speed = data.moveSpeed;

            if (IsAlly)
            {
                speed *= allySpeedMultiplier;
                if (dir == Vector2.zero && AllyOwner != null)
                {
                    // Nothing to hunt: stay close to the hunter.
                    Vector2 toOwner = (Vector2)AllyOwner.transform.position - body.position;
                    dir = toOwner.magnitude > allyFollowDistance ? toOwner.normalized : Vector2.zero;
                }
            }

            body.linearVelocity = dir * speed + knockback;
            if (animator != null) animator.Speed = dir == Vector2.zero ? 0f : speed;

            // Placeholder sprites flip to face where they go (works for any sprite, including final art).
            if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.01f)
                spriteRenderer.flipX = dir.x < 0f;
        }
    }
}
