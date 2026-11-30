using System.Collections.Generic;
using HunterVsDino.Core;
using HunterVsDino.Enemies;
using UnityEngine;

namespace HunterVsDino.FX
{
    /// <summary>
    /// Damage numbers and pickup texts ("+DNA", "+25") in world space. Uses a small pool and a hard
    /// cap so a screen full of hits never floods the frame: when full, the oldest text is reused.
    /// Texts rise and fade on scaled time (they freeze with the game during level up / hit-stop).
    /// </summary>
    public class FloatingTextSystem : MonoBehaviour
    {
        [SerializeField] private TMPro.TextMeshPro textPrefab;
        [SerializeField, Min(1)] private int maxActive = 60;
        [SerializeField] private float lifetime = 0.55f;
        [SerializeField] private float rise = 0.8f;
        [Tooltip("Hits at or above this show bigger and gold.")]
        [SerializeField] private float bigHit = 25f;

        private class Entry
        {
            public TMPro.TextMeshPro text;
            public Vector3 start;
            public float age;
            public float scale;
            public Color color;
        }

        private static FloatingTextSystem instance;

        // Damage numbers repeat a lot: cache their strings instead of allocating one per hit.
        private static readonly string[] numberCache = new string[1000];
        private static string NumberText(int n)
        {
            if (n < 0 || n >= numberCache.Length) return n.ToString();
            return numberCache[n] ??= n.ToString();
        }
        private readonly List<Entry> active = new();
        private readonly Stack<TMPro.TextMeshPro> pool = new();

        private void OnEnable()
        {
            instance = this;
            EnemyRegistry.EnemyDamaged += OnEnemyDamaged;
        }

        private void OnDisable()
        {
            if (instance == this) instance = null;
            EnemyRegistry.EnemyDamaged -= OnEnemyDamaged;
        }

        private void OnEnemyDamaged(EnemyController enemy, float amount)
        {
            if (!GameSettings.DamageNumbers) return;
            bool big = amount >= bigHit;
            Vector3 pos = enemy.transform.position + new Vector3(Random.Range(-0.2f, 0.2f), 0.3f + enemy.Data.size * 0.3f, 0f);
            Spawn(pos, NumberText(Mathf.CeilToInt(amount)), big ? Palette.Gold : Palette.Text, big ? 1.4f : 1f);
        }

        /// <summary>Show a floating text in the world (no-op if the system isn't in the scene).</summary>
        public static void Show(Vector3 position, string text, Color color, float scale = 1f)
        {
            if (instance != null) instance.Spawn(position, text, color, scale);
        }

        private void Spawn(Vector3 position, string text, Color color, float scale)
        {
            if (textPrefab == null) return;

            Entry e;
            if (active.Count >= maxActive)
            {
                e = active[0];
                active.RemoveAt(0);
            }
            else
            {
                var t = pool.Count > 0 ? pool.Pop() : Instantiate(textPrefab, transform);
                t.gameObject.SetActive(true);
                e = new Entry { text = t };
            }

            e.start = position;
            e.age = 0f;
            e.scale = scale;
            e.color = color;
            e.text.text = text;
            e.text.color = color;
            e.text.transform.position = position;
            e.text.transform.localScale = Vector3.one * scale;
            active.Add(e);
        }

        private void Update()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var e = active[i];
                e.age += Time.deltaTime;
                float t = e.age / lifetime;
                if (t >= 1f)
                {
                    e.text.gameObject.SetActive(false);
                    pool.Push(e.text);
                    active.RemoveAt(i);
                    continue;
                }

                e.text.transform.position = e.start + Vector3.up * (rise * Ease.OutCubic(t));
                // Pop in, then shrink a bit while fading.
                float pop = t < 0.15f ? Ease.OutBack(t / 0.15f) : 1f - 0.2f * (t - 0.15f);
                e.text.transform.localScale = Vector3.one * e.scale * pop;
                e.text.color = e.color.WithAlpha(t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f);
            }
        }
    }
}
