using System;
using HunterVsDino.Combat;
using HunterVsDino.Progression;
using UnityEngine;

namespace HunterVsDino.Players
{
    /// <summary>
    /// Identity of a hunter in the run. Registers itself in <see cref="PlayerRegistry"/>
    /// so enemies, camera and pickups find players without a singleton.
    /// A dead hunter leaves the registry: enemies stop chasing it and, in co-op, go after the others.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    public class Player : MonoBehaviour
    {
        [Tooltip("0 for the first player. In co-op each hunter gets its own index.")]
        [SerializeField] private int playerIndex;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Color deadColor = new(0.35f, 0.35f, 0.35f);

        public int PlayerIndex => playerIndex;
        public PlayerMotor Motor { get; private set; }
        public Health Health { get; private set; }
        public PlayerExperience Experience { get; private set; }
        public bool IsDead => Health.IsDead;

        /// <summary>Raised once when this hunter dies.</summary>
        public event Action<Player> Died;

        private void Awake()
        {
            Motor = GetComponent<PlayerMotor>();
            Health = GetComponent<Health>();
            Experience = GetComponent<PlayerExperience>();
            Health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (Health != null) Health.Died -= OnDied;
        }

        private void OnEnable()
        {
            if (!IsDead) PlayerRegistry.Register(this);
        }

        private void OnDisable() => PlayerRegistry.Unregister(this);

        /// <summary>Extra lives for this run (DNA shop "Segunda Chance").</summary>
        public int RevivesLeft { get; set; }

        [Header("Revive")]
        [SerializeField, Range(0.1f, 1f)] private float reviveHealth = 0.5f;
        [SerializeField] private float reviveBlastRadius = 5f;
        [SerializeField] private float reviveBlastDamage = 60f;
        [SerializeField] private float reviveGrace = 2f;

        private readonly System.Collections.Generic.List<HunterVsDino.Enemies.EnemyController> blastBuffer = new();

        private void OnDied()
        {
            if (RevivesLeft > 0)
            {
                Revive();
                return;
            }

            PlayerRegistry.Unregister(this);

            // Stop controlling the body.
            if (TryGetComponent(out PlayerInputHandler input)) input.enabled = false;
            Motor.MoveIntent = Vector2.zero;
            Motor.enabled = false;
            if (TryGetComponent(out Rigidbody2D body)) body.linearVelocity = Vector2.zero;
            if (TryGetComponent(out Collider2D col)) col.enabled = false;
            if (TryGetComponent(out PlayerPickupCollector collector)) collector.enabled = false;

            if (visual != null) visual.color = deadColor;

            Died?.Invoke(this);
        }

        /// <summary>Second chance: back on your feet, a shockwave clears room, a short grace period.</summary>
        private void Revive()
        {
            RevivesLeft--;
            Health.Revive(reviveHealth);
            Vector2 pos = transform.position;
            HunterVsDino.Combat.CombatQuery.DamageCircle(pos, reviveBlastRadius, reviveBlastDamage, blastBuffer);
            HunterVsDino.FX.ParticleFX.Shockwave(pos, reviveBlastRadius * 0.6f, HunterVsDino.Core.Palette.Ally);
            HunterVsDino.FX.FloatingTextSystem.Show(pos + Vector2.up, "SEGUNDA CHANCE!", HunterVsDino.Core.Palette.Ally, 1.6f);
            HunterVsDino.Core.Feel.Shake(0.7f);
            HunterVsDino.Audio.AudioManager.Play(HunterVsDino.Audio.SfxId.Evolution);
            StartCoroutine(Grace());
        }

        private System.Collections.IEnumerator Grace()
        {
            Health.Invulnerable = true;
            float end = Time.time + reviveGrace;
            while (Time.time < end)
            {
                // Blink so the player sees the grace period.
                if (visual != null) visual.enabled = Mathf.FloorToInt(Time.time * 12f) % 2 == 0;
                yield return null;
            }
            if (visual != null) visual.enabled = true;
            Health.Invulnerable = false;
        }
    }
}
