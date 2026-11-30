using System.Collections.Generic;
using UnityEngine;

namespace HunterVsDino.FX
{
    /// <summary>
    /// Endless jungle floor: one tiled sprite that follows the camera (snapped to whole tiles so the
    /// pattern never slides), plus decorations scattered per world chunk. Each chunk's decorations come
    /// from a seed made of its coordinates, so walking away and back shows the same ferns and rocks.
    /// Purely visual: no colliders.
    /// </summary>
    public class JungleGround : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer floor;
        [SerializeField] private Vector2 floorSize = new(48f, 32f);

        [Header("Decorations")]
        [SerializeField] private Sprite[] decorations;
        [SerializeField] private float chunkSize = 6f;
        [SerializeField] private Vector2Int decorPerChunk = new(2, 5);
        [SerializeField] private Vector2 decorScale = new(0.6f, 1f);
        [Tooltip("Chunks kept around the camera in each direction.")]
        [SerializeField] private int chunkRadius = 3;
        [SerializeField] private int sortingOrder = -15;

        private readonly Dictionary<Vector2Int, List<SpriteRenderer>> live = new();
        private readonly Stack<SpriteRenderer> pool = new();
        private readonly List<Vector2Int> toRemove = new();
        private Camera cam;

        private void Awake()
        {
            cam = Camera.main;
            if (floor != null)
            {
                floor.drawMode = SpriteDrawMode.Tiled;
                floor.size = floorSize;
            }
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            Vector3 c = cam.transform.position;

            if (floor != null) floor.transform.position = new Vector3(Mathf.Round(c.x), Mathf.Round(c.y), 0f);

            var center = new Vector2Int(Mathf.FloorToInt(c.x / chunkSize), Mathf.FloorToInt(c.y / chunkSize));

            // Remove chunks that drifted out of range.
            toRemove.Clear();
            foreach (var key in live.Keys)
                if (Mathf.Abs(key.x - center.x) > chunkRadius || Mathf.Abs(key.y - center.y) > chunkRadius) toRemove.Add(key);
            foreach (var key in toRemove)
            {
                foreach (var sr in live[key]) { sr.gameObject.SetActive(false); pool.Push(sr); }
                live.Remove(key);
            }

            // Fill new chunks.
            for (int x = -chunkRadius; x <= chunkRadius; x++)
                for (int y = -chunkRadius; y <= chunkRadius; y++)
                {
                    var key = new Vector2Int(center.x + x, center.y + y);
                    if (!live.ContainsKey(key)) live[key] = BuildChunk(key);
                }
        }

        private List<SpriteRenderer> BuildChunk(Vector2Int key)
        {
            var list = new List<SpriteRenderer>();
            if (decorations == null || decorations.Length == 0) return list;

            var rnd = new System.Random(key.x * 73856093 ^ key.y * 19349663);
            int count = rnd.Next(decorPerChunk.x, decorPerChunk.y + 1);
            for (int i = 0; i < count; i++)
            {
                var sr = pool.Count > 0 ? pool.Pop() : CreateRenderer();
                sr.gameObject.SetActive(true);
                sr.sprite = decorations[rnd.Next(decorations.Length)];
                float px = (key.x + (float)rnd.NextDouble()) * chunkSize;
                float py = (key.y + (float)rnd.NextDouble()) * chunkSize;
                sr.transform.position = new Vector3(px, py, 0f);
                float s = Mathf.Lerp(decorScale.x, decorScale.y, (float)rnd.NextDouble());
                sr.transform.localScale = new Vector3(s, s, 1f);
                sr.flipX = rnd.Next(2) == 0;
                list.Add(sr);
            }
            return list;
        }

        private SpriteRenderer CreateRenderer()
        {
            var go = new GameObject("Decor");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            return sr;
        }
    }
}
