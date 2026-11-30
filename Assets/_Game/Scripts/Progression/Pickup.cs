using System.Collections.Generic;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>
    /// Something on the ground a hunter collects by walking near it (XP gem, DNA...).
    /// Collectors attract pickups inside their magnet radius; once attracted, a pickup flies to that
    /// hunter, speeding up, and is collected on arrival. No physics: a plain list is cheaper than
    /// hundreds of trigger colliders.
    /// </summary>
    public abstract class Pickup : MonoBehaviour
    {
        private static readonly List<Pickup> active = new();
        public static IReadOnlyList<Pickup> Active => active;

        [SerializeField] private float startSpeed = 4f;
        [SerializeField] private float acceleration = 30f;
        [SerializeField] private float collectDistance = 0.35f;

        private PlayerPickupCollector target;
        private float speed;

        public bool IsAttracted => target != null;

        protected void ResetPickup(Vector2 position)
        {
            transform.position = position;
            target = null;
        }

        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);

        public void Attract(PlayerPickupCollector collector)
        {
            if (target != null) return;
            target = collector;
            speed = startSpeed;
        }

        private void Update()
        {
            if (target == null) return;
            if (!target.isActiveAndEnabled)
            {
                target = null; // hunter died: the pickup stays for someone else
                return;
            }

            speed += acceleration * Time.deltaTime;
            Vector3 to = target.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, to, speed * Time.deltaTime);

            if ((transform.position - to).sqrMagnitude <= collectDistance * collectDistance)
            {
                OnCollected(target);
                // Etapa 4 (performance): return to a pool instead of destroying.
                Destroy(gameObject);
            }
        }

        /// <summary>Give the reward to the hunter who picked it up.</summary>
        protected abstract void OnCollected(PlayerPickupCollector collector);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => active.Clear();
    }
}
