using Unity.Profiling;
using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>
    /// Dev-only performance probe (Editor and Development Builds). Averages main-thread CPU time and
    /// GC allocations per frame over a window, together with how many enemies/projectiles exist.
    /// F5 toggles an on-screen readout; <see cref="Report"/> is readable from tools (CLI / tests).
    /// </summary>
    public class PerfProbe : MonoBehaviour
    {
        [SerializeField] private float window = 2f;
        [SerializeField] private bool showOnScreen;

        private ProfilerRecorder mainThread, gcAlloc, gcCount;
        private double sumMs, maxMs, sumAlloc;
        private int frames;
        private float windowStart;

        public static string Report { get; private set; } = "(no data yet)";
        public static float AvgFrameMs { get; private set; }
        public static float MaxFrameMs { get; private set; }
        public static float AvgAllocKB { get; private set; }

        private void Awake()
        {
            if (!Debug.isDebugBuild) { enabled = false; return; }
        }

        private void OnEnable()
        {
            mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
            windowStart = Time.unscaledTime;
        }

        private void OnDisable()
        {
            mainThread.Dispose();
            gcAlloc.Dispose();
            gcCount.Dispose();
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f5Key.wasPressedThisFrame) showOnScreen = !showOnScreen;

            double ms = mainThread.Valid ? mainThread.LastValue * 1e-6 : Time.unscaledDeltaTime * 1000.0;
            sumMs += ms;
            if (ms > maxMs) maxMs = ms;
            sumAlloc += gcAlloc.Valid ? gcAlloc.LastValue : 0;
            frames++;

            if (Time.unscaledTime - windowStart < window || frames == 0) return;

            AvgFrameMs = (float)(sumMs / frames);
            MaxFrameMs = (float)maxMs;
            AvgAllocKB = (float)(sumAlloc / frames / 1024.0);
            int projectiles = FindObjectsByType<Combat.Projectile>(FindObjectsSortMode.None).Length;
            int pickups = Progression.Pickup.Active.Count;
            Report = $"cpu {AvgFrameMs:0.00} ms (max {MaxFrameMs:0.0}) | GC {AvgAllocKB:0.0} KB/frame | " +
                     $"enemies {Enemies.EnemyRegistry.Count} allies {Enemies.AllyRegistry.All.Count} projectiles {projectiles} pickups {pickups} pooledObjects {Pooling.TotalPooled}";

            sumMs = maxMs = sumAlloc = 0;
            frames = 0;
            windowStart = Time.unscaledTime;
        }

        private void OnGUI()
        {
            if (!showOnScreen) return;
            GUI.color = Color.black;
            GUI.Label(new Rect(11, 101, 900, 24), Report);
            GUI.color = Palette.Gold;
            GUI.Label(new Rect(10, 100, 900, 24), Report);
        }
    }
}
