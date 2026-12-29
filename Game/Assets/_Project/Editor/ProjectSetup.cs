using System.IO;
using Kaalvan.App;
using Kaalvan.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kaalvan.Editor
{
    /// <summary>Creates render settings, materials, data assets and the scene. Safe to run again.</summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/_Project/";
        public const string ScenePath = Root + "Scenes/Prototype.unity";
        private static readonly Color Mist = new Color(0.66f, 0.72f, 0.74f);

        [MenuItem("KAALVAN/1. Set up project")]
        public static void Run()
        {
            foreach (string folder in new[] { "Settings", "Art/Materials", "ScriptableObjects", "Scenes" })
                Directory.CreateDirectory(Root + folder);
            AssetDatabase.Refresh();

            SetUpRendering();
            SetUpPlayer();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("KAALVAN setup finished.");
        }

        private static void SetUpRendering()
        {
            string path = Root + "Settings/URP_Prototype.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Root + "Settings/URP_Renderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, path);
            }
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 2;
            pipeline.renderScale = 0.85f;
            pipeline.shadowDistance = 45f;
            pipeline.shadowCascadeCount = 2;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.vSyncCount = 0;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        private static void SetUpPlayer()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Kaalvan";
            PlayerSettings.productName = "KAALVAN Prototype";
            PlayerSettings.SetApplicationIdentifier(android, "com.kaalvan.prototype");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.bundleVersion = "0.0.1";
            PlayerSettings.Android.bundleVersionCode = 1;
            EditorSettings.serializationMode = SerializationMode.ForceText;

            // There is no public API for "Active Input Handling". 1 = Input System package.
            Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings.Length == 0) return;
            var serialized = new SerializedObject(settings[0]);
            SerializedProperty input = serialized.FindProperty("activeInputHandler");
            if (input == null)
            {
                Debug.LogWarning("Set Player Settings > Active Input Handling to 'Input System Package' by hand.");
                return;
            }
            input.intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Fog must be on when the scene is built, or Unity removes the fog shaders.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.fogColor = Mist;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.56f, 0.60f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.42f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.18f, 0.15f);
            RenderSettings.skybox = null;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.87f, 0.68f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(28f, -50f, 0f);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Mist;
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 190f;
            cameraObject.AddComponent<AudioListener>();

            var bootstrap = new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
            bootstrap.Configure(CreatePalette(), Data<PlayerMovementConfig>("PlayerMovement"),
                Data<DeerConfig>("Chital"), Data<MissionConfig>("HerdMission"), camera);
            EditorUtility.SetDirty(bootstrap);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static ForestPalette CreatePalette()
        {
            var p = Data<ForestPalette>("ForestPalette");
            p.ground = Material("Ground", Color.white);
            p.bark = Material("Bark", new Color(0.29f, 0.23f, 0.18f));
            p.leafDark = Material("LeafDark", new Color(0.17f, 0.27f, 0.18f));
            p.leafOlive = Material("LeafOlive", new Color(0.36f, 0.42f, 0.22f));
            p.rock = Material("Rock", new Color(0.46f, 0.44f, 0.41f));
            p.grass = Material("Grass", new Color(0.62f, 0.55f, 0.34f), true);
            p.print = Material("Print", new Color(0.10f, 0.07f, 0.05f));
            p.deerCoat = Material("DeerCoat", new Color(0.62f, 0.38f, 0.20f));
            p.deerPale = Material("DeerPale", new Color(0.88f, 0.82f, 0.72f));
            p.dark = Material("Dark", new Color(0.09f, 0.08f, 0.08f));
            p.jacket = Material("Jacket", new Color(0.37f, 0.39f, 0.26f));
            p.trousers = Material("Trousers", new Color(0.30f, 0.25f, 0.19f));
            p.skin = Material("Skin", new Color(0.58f, 0.40f, 0.28f));
            EditorUtility.SetDirty(p);
            return p;
        }

        private static Material Material(string name, Color colour, bool twoSided = false)
        {
            string path = Root + "Art/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
                if (shader == null) throw new BuildFailedException("URP Simple Lit shader was not found.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Cull", twoSided ? 0f : 2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Existing data assets are kept, so tuned values are never overwritten.</summary>
        private static T Data<T>(string name) where T : ScriptableObject
        {
            string path = Root + "ScriptableObjects/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
