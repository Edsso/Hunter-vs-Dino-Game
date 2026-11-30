using HunterVsDino.Players;
using UnityEngine;

namespace HunterVsDino.Progression
{
    /// <summary>
    /// Pulls pickups (XP gems, DNA) inside <see cref="MagnetRadius"/> toward the hunter and hands them
    /// their reward on arrival. The radius is a stat upgrades can raise.
    /// </summary>
    [RequireComponent(typeof(PlayerExperience))]
    public class PlayerPickupCollector : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float magnetRadius = 2f;

        public PlayerExperience Experience { get; private set; }
        public Player Owner { get; private set; }

        public float MagnetRadius
        {
            get => magnetRadius;
            set => magnetRadius = Mathf.Max(0.1f, value);
        }

        private void Awake()
        {
            Experience = GetComponent<PlayerExperience>();
            Owner = GetComponent<Player>();
        }

        private void Update()
        {
            Vector2 pos = transform.position;
            float r2 = magnetRadius * magnetRadius;
            var pickups = Pickup.Active;
            for (int i = 0; i < pickups.Count; i++)
            {
                var p = pickups[i];
                if (p.IsAttracted) continue;
                if (((Vector2)p.transform.position - pos).sqrMagnitude <= r2) p.Attract(this);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.85f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, magnetRadius);
        }
    }
}
