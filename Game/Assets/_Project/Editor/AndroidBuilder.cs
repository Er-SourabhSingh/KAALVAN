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
        public const string GorgeOutput = "Builds/KAALVAN-gorge.apk";
        public const string EmulatorOutput = "Builds/KAALVAN-emulator.apk";

        [MenuItem("KAALVAN/2. Build Android APK (development)")]
        public static void BuildDevelopment() => Build(Output, BuildOptions.Development);

        /// <summary>The development build's profiler thread crashes in the PC emulator, so this one leaves it out.</summary>
        [MenuItem("KAALVAN/3. Build Android APK (for the emulator)")]
        public static void BuildEmulator() => Build(EmulatorOutput, BuildOptions.None);

        /// <summary>The stage 1 gorge as its own app, so it can stand beside the prototype on a phone.</summary>
        [MenuItem("KAALVAN/5. Build Android APK (gorge)")]
        public static void BuildGorge()
        {
            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), name = PlayerSettings.productName;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.kaalvan.gorge");
                PlayerSettings.productName = "KAALVAN";
                PlayerSettings.bundleVersion = "0.2.0";
                PlayerSettings.Android.bundleVersionCode = Mathf.Max(PlayerSettings.Android.bundleVersionCode, 1) + 1; // so that a new file installs over the old one
                SetIcon();
                Build(GorgeOutput, BuildOptions.None, GorgeSetup.ScenePath);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id);
                PlayerSettings.productName = name;
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>Our own picture in every size: two layers for new phones, one square for old ones (app_icon.py).</summary>
        private static void SetIcon()
        {
            const string folder = "Assets/_Project/Art/Icon/";
            Texture2D Load(string name)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(folder + name + ".png");
                if (importer == null) throw new BuildFailedException("Missing icon: " + name);
                if (importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(folder + name + ".png");
            }
            Texture2D whole = Load("icon"), front = Load("icon_front"), back = Load("icon_back"), oneColour = Load("icon_mono"); // the last one is for phones that colour all icons alike
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (PlatformIcon icon in icons)
                {
                    if (icon.minLayerCount >= 3) icon.SetTextures(back, front, oneColour);
                    else if (icon.minLayerCount == 2) icon.SetTextures(back, front);
                    else icon.SetTexture(whole);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }

        private static void Build(string output, BuildOptions options, string scene = ProjectSetup.ScenePath)
        {
            if (!File.Exists(ProjectSetup.ScenePath)) ProjectSetup.Run();
            Directory.CreateDirectory("Builds");
            EditorUserBuildSettings.buildAppBundle = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build failed with {report.summary.totalErrors} errors.");
            Debug.Log($"APK ready: {Path.GetFullPath(output)} ({report.summary.totalTime.TotalMinutes:0.0} min)");
        }
    }
}
