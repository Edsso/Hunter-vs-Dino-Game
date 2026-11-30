using System.Collections.Generic;
using HunterVsDino.Enemies;
using UnityEngine;

namespace HunterVsDino.FX
{
    /// <summary>
    /// Live title backdrop: the camera pans slowly across the jungle while a few dinos wander around.
    /// Uses the real enemy prefabs and data so the menu always matches the game's look.
    /// </summary>
    public class MenuBackdrop : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Vector2 panVelocity = new(0.5f, 0.12f);
        [SerializeField] private EnemyController defaultPrefab;
        [SerializeField] private EnemyData[] species;
        [SerializeField, Min(0)] private int count = 14;
        [SerializeField] private Vector2 area = new(18f, 10f);

        private readonly List<EnemyController> dinos = new();
        private readonly List<float> nextTurn = new();

        private void Start()
        {
            for (int i = 0; i < count && species.Length > 0; i++)
            {
                var data = species[i % species.Length];
                var prefab = data.prefabOverride != null ? data.prefabOverride : defaultPrefab;
                Vector2 pos = (Vector2)cameraTransform.position + new Vector2(Random.Range(-area.x, area.x), Random.Range(-area.y, area.y));
                var e = Instantiate(prefab, pos, Quaternion.identity, transform);
                e.Init(data, pos);
                // The backdrop is decoration: no hits, no AI behaviours.
                foreach (var c in e.GetComponentsInChildren<Collider2D>()) c.enabled = false;
                foreach (var b in e.GetComponents<MonoBehaviour>())
                    if (b is ChargeBehaviour || b is RoarBehaviour || b is EnemyContactDamage) b.enabled = false;
                dinos.Add(e);
                nextTurn.Add(0f);
            }
        }

        private void Update()
        {
            cameraTransform.position += (Vector3)(panVelocity * Time.deltaTime);
            Vector2 center = cameraTransform.position;

            for (int i = 0; i < dinos.Count; i++)
            {
                var d = dinos[i];
                if (d == null) continue;
                if (Time.time >= nextTurn[i])
                {
                    nextTurn[i] = Time.time + Random.Range(2f, 5f);
                    Vector2 dir = Random.value < 0.25f ? Vector2.zero : Random.insideUnitCircle.normalized;
                    // Keep the herd around the camera as it pans.
                    Vector2 toCenter = center - (Vector2)d.transform.position;
                    if (toCenter.magnitude > area.x * 0.8f) dir = toCenter.normalized;
                    d.SetVelocityOverride(dir * d.Data.moveSpeed * 0.4f);
                    if (d.SpriteRenderer != null && Mathf.Abs(dir.x) > 0.1f) d.SpriteRenderer.flipX = dir.x < 0f;
                }
            }
        }
    }
}
