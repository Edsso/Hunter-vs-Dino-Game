using System.Text;
using HunterVsDino.Combat;
using HunterVsDino.Enemies;
using HunterVsDino.Players;
using HunterVsDino.Progression;
using HunterVsDino.UI;
using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>
    /// Dev-only bot for balancing: kites away from the horde (circling, like a real player), grabs
    /// nearby pickups, picks level-up cards on its own, and logs a telemetry line every minute.
    /// Toggle with F4 (DebugTools). Combine with F1 (x10 speed) to simulate a 15-minute run quickly.
    /// </summary>
    public class DebugAutoPilot : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private LevelUpPanel levelUpPanel;
        [SerializeField] private RunStats runStats;
        [SerializeField] private float threatRadius = 6f;
        [SerializeField] private float pickupRadius = 8f;
        [Tooltip("Sideways push while fleeing, so the bot circles the horde instead of running in a line.")]
        [SerializeField] private float strafe = 0.6f;
        [SerializeField] private float logInterval = 60f;

        private Player player;
        private PlayerInputHandler input;
        private float nextLog;
        private bool loggedEnd;

        public bool Active { get; private set; }

        private void Awake()
        {
            if (!Debug.isDebugBuild) enabled = false;
        }

        public void Toggle()
        {
            Active = !Active;
            if (input != null) input.enabled = !Active;
            if (!Active && player != null) player.Motor.MoveIntent = Vector2.zero;
            nextLog = gameManager.Timer.Elapsed;
            Debug.Log($"[AutoPilot] {(Active ? "ON" : "OFF")}");
        }

        private void Update()
        {
            if (!Active) return;

            if (player == null)
            {
                if (PlayerRegistry.All.Count == 0) return;
                player = PlayerRegistry.All[0];
                input = player.GetComponent<PlayerInputHandler>();
                if (input != null) input.enabled = false;
            }

            if (gameManager.State == RunState.LevelUp) levelUpPanel.PickIndex(ChooseCard());
            if (gameManager.State == RunState.GameOver || gameManager.State == RunState.Victory)
            {
                if (!loggedEnd) { Log(gameManager.State.ToString().ToUpperInvariant()); loggedEnd = true; }
                return;
            }

            if (!player.IsDead) player.Motor.MoveIntent = Steer();

            if (gameManager.Timer.Elapsed >= nextLog)
            {
                Log("t");
                nextLog += logInterval;
            }
        }

        /// <summary>
        /// Plays like a sensible human: evolution &gt; level a weapon &gt; new weapon (up to 4)
        /// &gt; a passive that unlocks an evolution &gt; any passive.
        /// </summary>
        private int ChooseCard()
        {
            var cards = levelUpPanel.CurrentChoices;
            if (cards.Count == 0) return 0;
            int weaponCount = player.GetComponent<PlayerWeapons>().Weapons.Count;
            int best = 0, bestScore = int.MinValue;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                int score = c.Kind switch
                {
                    UpgradeKind.Evolution => 100,
                    UpgradeKind.WeaponLevel => 60,
                    UpgradeKind.NewWeapon => weaponCount < 4 ? 70 : 10,
                    _ => IsEvolutionPassive(c.Passive) ? 50 : 30
                };
                if (score > bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        private bool IsEvolutionPassive(UpgradeData passive)
        {
            if (passive == null) return false;
            foreach (var w in player.GetComponent<PlayerWeapons>().Weapons)
                if (w.Data.evolutionPassive == passive) return true;
            return false;
        }

        private Vector2 Steer()
        {
            Vector2 pos = player.transform.position;
            Vector2 flee = Vector2.zero;
            float r2 = threatRadius * threatRadius;
            var enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                Vector2 away = pos - (Vector2)enemies[i].transform.position;
                float d2 = away.sqrMagnitude;
                if (d2 > r2 || d2 < 0.0001f) continue;
                float weight = enemies[i].Data.size / Mathf.Max(d2, 0.09f);
                flee += away.normalized * weight;
            }

            Vector2 seek = Vector2.zero;
            float best = pickupRadius * pickupRadius;
            var pickups = Pickup.Active;
            for (int i = 0; i < pickups.Count; i++)
            {
                if (pickups[i].IsAttracted) continue;
                Vector2 to = (Vector2)pickups[i].transform.position - pos;
                float d2 = to.sqrMagnitude;
                if (d2 < best) { best = d2; seek = to.normalized; }
            }

            if (flee.sqrMagnitude < 0.01f) return seek;
            Vector2 f = flee.normalized;
            Vector2 side = new(-f.y, f.x);
            return (f + side * strafe + seek * 0.35f).normalized;
        }

        private void Log(string tag)
        {
            var t = gameManager.Timer.Elapsed;
            var sb = new StringBuilder();
            sb.Append($"[AutoPilot] {tag} {Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}");
            if (player != null)
            {
                sb.Append($" | lvl {player.Experience.Level} hp {player.Health.Current:0}/{player.Health.Max:0}");
                var inv = player.GetComponent<PlayerWeapons>();
                sb.Append(" | weapons:");
                foreach (var w in inv.Weapons) sb.Append($" {w.Data.displayName}{(w.EvolvedFrom ? "*" : "")} {w.Level}");
            }
            sb.Append($" | alive {EnemyRegistry.Count} allies {AllyRegistry.All.Count}");
            if (runStats != null) sb.Append($" | kills {runStats.TotalKills} tames {runStats.TotalTames} dna {runStats.TotalDNA}");
            Debug.Log(sb.ToString());
        }
    }
}
