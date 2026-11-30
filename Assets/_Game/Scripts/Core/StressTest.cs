using System.Collections;
using HunterVsDino.Combat;
using HunterVsDino.Enemies;
using HunterVsDino.Players;
using HunterVsDino.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HunterVsDino.Core
{
    /// <summary>
    /// Automated load test for Development Builds. Launch the player with <c>-stress</c>:
    /// it skips the menu, plays two scenarios with the autopilot (a 600-dino horde, then a late-game
    /// "carnage" build at 13 minutes), logs <see cref="PerfProbe.Report"/> to the player log every
    /// 2 seconds and quits. Does nothing in release builds or without the flag.
    /// </summary>
    public class StressTest : MonoBehaviour
    {
        private const string Flag = "-stress";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!Debug.isDebugBuild || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), Flag) < 0) return;
            var go = new GameObject("[StressTest]");
            DontDestroyOnLoad(go);
            go.AddComponent<StressTest>();
        }

        private IEnumerator Start()
        {
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0; // measure the real cost, not the monitor's refresh rate
            SceneManager.LoadScene(SceneFader.GameScene);
            yield return new WaitForSeconds(1f);

            // ---- Scenario 1: horde of 600 tanky dinos, rifle only.
            var pl = PlayerRegistry.All[0];
            pl.Health.ResetHealth(9999999f);
            pl.GetComponent<PlayerPickupCollector>().MagnetRadius = 0.1f; // no level-up pauses
            var spawner = FindAnyObjectByType<EnemySpawner>();
            spawner.WavesEnabled = false;
            string[] kinds = { "Raptor", "Raptor", "Compsognathus", "Pterodactilo", "Triceratops", "Anquilossauro" };
            for (int i = 0; i < 600; i++)
            {
                var data = FindEnemy(spawner.Waves, kinds[i % kinds.Length]);
                if (data == null) continue;
                spawner.Spawn(data, (Vector2)pl.transform.position + Random.insideUnitCircle.normalized * Random.Range(6f, 18f), 2000f);
            }
            FindAnyObjectByType<DebugAutoPilot>()?.Toggle();
            yield return Measure("HORDE 600", 12f);

            // ---- Scenario 2: late-game build, waves on at 13:00 (constant deaths/spawns).
            foreach (var e in new System.Collections.Generic.List<EnemyController>(EnemyRegistry.All)) e.Health.TakeDamage(1e9f);
            var inv = pl.GetComponent<PlayerWeapons>();
            var ups = pl.GetComponent<PlayerUpgrades>();
            foreach (var w in FindAllWeapons())
            {
                inv.Add(w);
                for (int i = 0; i < 4; i++) inv.LevelUp(w);
            }
            foreach (var c in ups.GetEvolutions()) ups.Apply(c);
            spawner.WavesEnabled = true;
            FindAnyObjectByType<RunTimer>().SetElapsed(780f);
            yield return Measure("CARNAGE 13min", 16f);

            Debug.Log("[Stress] done");
            Application.Quit();
        }

        private IEnumerator Measure(string label, float seconds)
        {
            yield return new WaitForSeconds(3f); // settle
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return new WaitForSeconds(2f);
                Debug.Log($"[Stress] {label} | {PerfProbe.Report}");
            }
        }

        private static EnemyData FindEnemy(WaveData waves, string id)
        {
            foreach (var e in waves.entries) if (e.enemy != null && e.enemy.speciesId == id) return e.enemy;
            return null;
        }

        private static System.Collections.Generic.IEnumerable<WeaponData> FindAllWeapons()
        {
            var panel = FindAnyObjectByType<HunterVsDino.UI.LevelUpPanel>(FindObjectsInactive.Include);
            var poolField = typeof(HunterVsDino.UI.LevelUpPanel).GetField("pool", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var upgradePool = poolField?.GetValue(panel) as UpgradePool;
            if (upgradePool == null) yield break;
            int n = 0;
            foreach (var w in upgradePool.weapons) { if (n++ >= 6) yield break; yield return w; }
        }
    }
}
