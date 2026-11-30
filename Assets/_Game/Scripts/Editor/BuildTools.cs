#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HunterVsDino.EditorTools
{
    /// <summary>Windows builds from the open Editor (Tools > Hunter vs Dino). Output goes to Builds/ (git-ignored).</summary>
    public static class BuildTools
    {
        [MenuItem("Tools/Hunter vs Dino/Build Windows (Development)")]
        public static string BuildDevelopment() => Build("Builds/Dev/HunterVsDino.exe", BuildOptions.Development);

        [MenuItem("Tools/Hunter vs Dino/Build Windows (Release)")]
        public static string BuildRelease() => Build("Builds/Release/HunterVsDino.exe", BuildOptions.None);

        private static string Build(string path, BuildOptions options)
        {
            var scenes = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = options
            });
            var sum = report.summary;
            string msg = $"{sum.result} | {path} | {sum.totalSize / (1024f * 1024f):0.0} MB | {sum.totalTime.TotalSeconds:0}s | errors {sum.totalErrors} warnings {sum.totalWarnings}";
            Debug.Log("[Build] " + msg);
            return msg;
        }
    }
}
#endif
