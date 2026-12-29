using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Kaalvan.Editor
{
    public static class AndroidBuilder
    {
        public const string Output = "Builds/KAALVAN-prototype.apk";

        [MenuItem("KAALVAN/2. Build Android APK (development)")]
        public static void BuildDevelopment()
        {
            if (!File.Exists(ProjectSetup.ScenePath)) ProjectSetup.Run();
            Directory.CreateDirectory("Builds");
            EditorUserBuildSettings.buildAppBundle = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = Output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build failed with {report.summary.totalErrors} errors.");
            Debug.Log($"APK ready: {Path.GetFullPath(Output)} ({report.summary.totalTime.TotalMinutes:0.0} min)");
        }
    }
}
