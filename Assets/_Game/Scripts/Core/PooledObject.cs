using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>Marks an instance as owned by a pool (added by <see cref="Pooling"/>).</summary>
    public class PooledObject : MonoBehaviour
    {
        /// <summary>The prefab this instance was made from (the pool key).</summary>
        public GameObject Source;
        public bool InPool;
    }
}
