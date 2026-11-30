using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace HunterVsDino.Core
{
    /// <summary>
    /// Object pools keyed by prefab, so the hot paths (enemies, projectiles, pickups, effects) never
    /// Instantiate/Destroy during play. Uses Unity's built-in ObjectPool. One pool root per scene:
    /// it is created on demand and disappears with the scene, so a restart always starts clean.
    /// Objects come back through <see cref="Despawn"/>; anything not from a pool is simply destroyed.
    /// Pooled scripts reset their state in their Init/Launch method (and OnEnable/OnDisable), not Awake.
    /// </summary>
    public class Pooling : MonoBehaviour
    {
        private static Pooling instance;
        private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new();

        private static Pooling Instance
        {
            get
            {
                if (instance == null) instance = new GameObject("[Pools]").AddComponent<Pooling>();
                return instance;
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Take an instance of <paramref name="prefab"/> from its pool (creates one if empty).</summary>
        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
        {
            var p = Instance;
            var key = prefab.gameObject;
            if (!p.pools.TryGetValue(key, out var pool))
            {
                var src = prefab.gameObject;
                pool = new ObjectPool<GameObject>(
                    createFunc: () =>
                    {
                        var go = Instantiate(src, p.transform);
                        go.name = src.name;
                        go.AddComponent<PooledObject>().Source = key;
                        go.SetActive(false);
                        return go;
                    },
                    actionOnRelease: go => { go.SetActive(false); go.transform.SetParent(p.transform, false); },
                    actionOnDestroy: Destroy,
                    collectionCheck: false, defaultCapacity: 32, maxSize: 2000);
                p.pools[key] = pool;
            }

            var obj = pool.Get();
            obj.GetComponent<PooledObject>().InPool = false;
            obj.transform.SetParent(parent, false);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj.GetComponent<T>();
        }

        /// <summary>Return an object to its pool (or destroy it if it never came from one).</summary>
        public static void Despawn(Component c)
        {
            if (c == null) return;
            var go = c.gameObject;
            var po = go.GetComponent<PooledObject>();
            if (po == null || instance == null || po.Source == null || !instance.pools.TryGetValue(po.Source, out var pool))
            {
                Destroy(go);
                return;
            }
            if (po.InPool) return; // already released this frame (double hit, etc.)
            po.InPool = true;
            pool.Release(go);
        }

        /// <summary>How many objects of each prefab exist (active + pooled). For the perf probe.</summary>
        public static int TotalPooled
        {
            get
            {
                if (instance == null) return 0;
                int n = 0;
                foreach (var p in instance.pools.Values) n += p.CountAll;
                return n;
            }
        }
    }
}
