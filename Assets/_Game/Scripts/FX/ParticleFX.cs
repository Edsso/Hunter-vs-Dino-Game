using HunterVsDino.Core;
using HunterVsDino.Enemies;
using UnityEngine;

namespace HunterVsDino.FX
{
    /// <summary>
    /// All particle effects through a handful of shared ParticleSystems built in code and fired with
    /// Emit() (never Instantiate per event, so a 300-dino fight costs nothing extra).
    /// Colors come from the Palette. Square pixel particles to match the pixel art.
    /// </summary>
    public class ParticleFX : MonoBehaviour
    {
        [Tooltip("Unlit sprite material (vertex color + alpha).")]
        [SerializeField] private Material material;
        [SerializeField] private int sortingOrder = 30;

        private static ParticleFX instance;
        private ParticleSystem dust, sparks, confetti;

        private void Awake()
        {
            dust = Build("Dust", 0.5f, 600, unscaled: false);
            sparks = Build("Sparks", 0.35f, 600, unscaled: false);
            confetti = Build("Confetti", 1.2f, 200, unscaled: true, gravity: 1.2f);
        }

        private void OnEnable()
        {
            instance = this;
            EnemyRegistry.EnemyDied += OnEnemyDied;
        }

        private void OnDisable()
        {
            if (instance == this) instance = null;
            EnemyRegistry.EnemyDied -= OnEnemyDied;
        }

        private ParticleSystem Build(string name, float lifetime, int max, bool unscaled, float gravity = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = 0.12f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = unscaled;
            main.gravityModifier = gravity;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f)); // shrink to nothing

            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 3f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = sortingOrder;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private static void Burst(ParticleSystem ps, Vector2 pos, int count, Color a, Color b, Vector2 speed, Vector2 size, Vector2 bias = default)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                p.position = pos + dir * 0.1f;
                p.velocity = dir * Random.Range(speed.x, speed.y) + bias;
                p.startColor = Color.Lerp(a, b, Random.value);
                p.startSize = Random.Range(size.x, size.y);
                ps.Emit(p, 1);
            }
        }

        // ---------------------------------------------------------------- Effects

        private void OnEnemyDied(EnemyController e)
        {
            if (e.Data == null) return;
            float s = Mathf.Clamp(e.Data.size, 0.5f, 3f);
            // Dust puff in the ground colors + a few chunks in the dino's threat color.
            Burst(dust, e.transform.position, Mathf.RoundToInt(6 * s), Palette.CharacterSecondary, Palette.GroundDetail,
                new Vector2(1f, 2.5f) * s, new Vector2(0.12f, 0.22f) * s);
            Burst(sparks, e.transform.position, Mathf.RoundToInt(3 * s), Palette.Threat, Palette.Damage,
                new Vector2(2f, 4f), new Vector2(0.08f, 0.14f));
        }

        public static void Explosion(Vector2 pos, float radius)
        {
            if (instance == null) return;
            int n = Mathf.RoundToInt(10 + radius * 6);
            Burst(instance.sparks, pos, n, Palette.Gold, Palette.Threat, new Vector2(3f, 6f) * radius, new Vector2(0.1f, 0.2f));
            Burst(instance.dust, pos, n / 2, Palette.Shadow.WithAlpha(0.8f), Palette.GroundDetail, new Vector2(1f, 2f) * radius, new Vector2(0.25f, 0.4f));
        }

        public static void Muzzle(Vector2 pos, Vector2 dir)
        {
            if (instance == null) return;
            Burst(instance.sparks, pos + dir * 0.35f, 3, Palette.Gold, Palette.Text, new Vector2(1f, 2f), new Vector2(0.06f, 0.1f), dir * 3f);
        }

        public static void Sparkle(Vector2 pos, Color color, int count = 5)
        {
            if (instance == null) return;
            Burst(instance.sparks, pos, count, color, Palette.Text, new Vector2(1.5f, 3f), new Vector2(0.06f, 0.12f));
        }

        public static void Confetti(Vector2 pos)
        {
            if (instance == null) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            Color[] colors = { Palette.AccentXP, Palette.Gold, Palette.Ally };
            for (int i = 0; i < 40; i++)
            {
                float angle = Random.Range(60f, 120f) * Mathf.Deg2Rad; // cone up
                p.position = pos;
                p.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(4f, 8f);
                p.startColor = colors[Random.Range(0, colors.Length)];
                p.startSize = Random.Range(0.1f, 0.18f);
                instance.confetti.Emit(p, 1);
            }
        }

        public static void Shockwave(Vector2 pos, float radius, Color color)
        {
            if (instance == null) return;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            int n = 24;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                p.position = pos + dir * 0.3f;
                p.velocity = dir * radius * 3f;
                p.startColor = color;
                p.startSize = 0.18f;
                instance.dust.Emit(p, 1);
            }
        }
    }
}
