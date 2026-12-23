using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Makes a program that also runs on a computer without Unity.</summary>
    public static class GameBuilder
    {
        // Git ignores this folder: a build is big, and you can always make it again.
        const string Program = "Builds/Windows/Overclock Mall.exe";

        [MenuItem("Overclock Mall/Build for Windows")]
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), // the start menu first, then the mall
                locationPathName = Program,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone
            });

            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
                Debug.Log($"Built {Program}: {summary.totalSize / 1048576f:0} MB in {summary.totalTime.TotalSeconds:0} s.");
            else
                Debug.LogError("The build failed: " + string.Join("\n", report.steps.SelectMany(s => s.messages)
                    .Where(m => m.type is LogType.Error or LogType.Exception).Select(m => m.content)));
        }
    }
}
