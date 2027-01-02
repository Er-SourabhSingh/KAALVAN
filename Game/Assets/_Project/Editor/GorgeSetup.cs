using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kaalvan.App;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Village;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kaalvan.Editor
{
    /// <summary>Imports the stage 1 art, creates its materials, quality levels and the Gorge scene. Safe to run again.</summary>
    public static class GorgeSetup
    {
        private const string Root = "Assets/_Project/";
        private const string Nature = Root + "Art/Nature/";
        private const string Cat = Root + "Art/Animals/Tigress/";
        private const string Animals = Root + "Art/Animals/";
        private const string Deer = Animals + "Kakar/";
        private const string People = Root + "Art/People/";
        private const string Homes = Root + "Art/Village/";
        private const string Corbett = People + "Corbett/";
        private const string Haven = "Assets/ThirdParty/PolyHaven/";
        private const string Materials = Root + "Art/Materials/Gorge/";
        public const string ScenePath = Root + "Scenes/Gorge.unity";
        private static readonly Color Haze = new Color(0.70f, 0.75f, 0.77f);

        [MenuItem("KAALVAN/4. Set up the gorge")]
        public static void Run()
        {
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            ImportPictures();
            ImportModels();
            ImportSounds();
            QualityProfile[] levels = CreateLevels();
            PlantSet plants = CreatePlants();
            CreateScene(levels, plants);
            AssetDatabase.SaveAssets();
            Debug.Log("KAALVAN gorge setup finished.");
        }

        // ---------------------------------------------------------------- import

        private static void ImportPictures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Art/Nature", Root + "Art/Village", Root + "Art/People", Root + "Art/Animals", "Assets/ThirdParty/PolyHaven" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                string name = Path.GetFileNameWithoutExtension(path);
                bool bumps = name.Contains("_nor_gl") || name.EndsWith("_normal");
                bool data = name.EndsWith("_fur") || name.Contains("_arm") || name.Contains("_rough");
                bool leaves = path.StartsWith(Nature) || path.StartsWith(Homes) || name.EndsWith("_cut");
                importer.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !bumps && !data;
                importer.mipmapEnabled = true;
                importer.ignoreMipmapLimit = false;
                importer.anisoLevel = leaves ? 1 : 4;
                importer.mipMapsPreserveCoverage = leaves;
                importer.alphaTestReferenceValue = 0.4f;
                importer.alphaIsTransparency = false;
                importer.wrapMode = leaves ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.maxTextureSize = 2048;
                var phone = importer.GetPlatformTextureSettings("Android");
                phone.overridden = true;
                phone.maxTextureSize = 2048;
                phone.format = path.StartsWith(Animals) || path.StartsWith(People) || bumps ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(phone);
                if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            }
        }

        private static void ImportSounds()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio" }))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(importer.assetPath);
                bool loop = clip.length > 15f;
                importer.loadInBackground = false;
                AudioImporterSampleSettings how = importer.defaultSampleSettings;
                how.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                how.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                how.quality = 0.55f;
                importer.defaultSampleSettings = how;
                if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            }
        }

        private static SoundSet CreateSounds()
        {
            AudioClip One(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/" + name + ".ogg") ?? throw new BuildFailedException("Missing sound: " + name);
            AudioClip[] Many(string name, int count) => Enumerable.Range(1, count).Select(i => One($"{name}_{i}")).ToArray();
            SoundSet s = Data<SoundSet>("Sounds");
            s.forestWind = One("forest_wind"); s.stream = One("stream"); s.cicadas = One("cicadas");
            s.breathCalm = One("breath_calm"); s.breathHard = One("breath_hard"); s.beatFar = One("beat_far");
            s.shotRifle = One("shot_rifle"); s.shotShotgun = One("shot_shotgun"); s.shotFar = One("shot_far"); s.gunLoad = One("gun_load"); s.gunEmpty = One("gun_empty");
            s.stepLeaves = Many("step_leaves", 8); s.stepSoil = Many("step_soil", 6); s.stepRock = Many("step_rock", 6); s.twig = Many("twig", 4);
            s.tigressGrowl = Many("tigress_growl", 4); s.tigressRoar = Many("tigress_roar", 2);
            EditorUtility.SetDirty(s);
            return s;
        }

        private static PeopleSet CreatePeople()
        {
            PeopleSet set = Data<PeopleSet>("People");
            set.kinds = new[] { "Tahsildar", "Ganga", "Bir", "Mohan", "Basanti", "Hira", "Kishan", "Parvati" }.Select(name =>
            {
                string file = $"{People}{name}/{name}.fbx";
                AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().ToArray();
                return new PersonKind
                {
                    name = name,
                    woman = name == "Basanti" || name == "Hira" || name == "Parvati",
                    model = AssetDatabase.LoadAssetAtPath<GameObject>(file) ?? throw new BuildFailedException("Missing person: " + name),
                    body = PersonMaterial(name, name, false),
                    hair = PersonMaterial(name + "Hair", name, true),
                    moves = Villager.Names.Select(m => clips.FirstOrDefault(c => c.name == m) ?? throw new BuildFailedException($"{name} has no movement {m}")).ToArray()
                };
            }).ToArray();
            set.drum = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Equipment/Drum.fbx");
            set.drumSkin = GunMaterial("Drum", Picture(Haven + "pine_bark/pine_bark_Diffuse.jpg"), new Color(0.30f, 0.16f, 0.08f), 0.3f);
            EditorUtility.SetDirty(set);
            return set;
        }

        private static void ImportModels()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "Art/Nature", Root + "Art/People", Root + "Art/Animals", Root + "Art/Equipment", Root + "Art/Village", "Assets/ThirdParty/PolyHaven" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool cat = path.StartsWith(Cat), animal = path.StartsWith(Animals) || path.StartsWith(People);
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importCameras = importer.importLights = importer.importBlendShapes = false;
                importer.importAnimation = animal;
                importer.animationType = animal ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                importer.isReadable = true; // the coat is rearranged, and rocks give colliders, while the game runs
                importer.meshCompression = ModelImporterMeshCompression.Off;
                if (animal)
                {
                    importer.optimizeGameObjects = false;
                    ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                    foreach (ModelImporterClipAnimation clip in clips)
                    {
                        clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                        clip.loopTime = clip.name != "Leap" && clip.name != "Dead" && clip.name != "Fall";
                    }
                    importer.clipAnimations = clips;
                }
                if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            }
        }

        // ---------------------------------------------------------------- quality

        private static QualityProfile[] CreateLevels()
        {
            var low = Level("Low", 0.72f, 1, 28f, 1, 1024, false);
            low.framesPerSecond = 30; low.grassDensity = 0.35f; low.grassDistance = 20f;
            low.treeNear = 6f; low.treeMiddle = 26f; low.treeFar = 180f;
            low.furLayers = 0; low.groundBumps = false; low.textureDrop = 1; low.groundDetail = 0.7f;

            var medium = Level("Medium", 0.85f, 2, 45f, 2, 2048, false);
            medium.framesPerSecond = 30; medium.grassDensity = 0.65f; medium.grassDistance = 32f;
            medium.treeNear = 14f; medium.treeMiddle = 45f; medium.treeFar = 230f;
            medium.furLayers = 5; medium.groundBumps = true; medium.textureDrop = 0; medium.groundDetail = 1.2f;

            var high = Level("High", 1f, 4, 70f, 3, 2048, true);
            high.framesPerSecond = 60; high.grassDensity = 1f; high.grassDistance = 48f;
            high.treeNear = 24f; high.treeMiddle = 75f; high.treeFar = 270f;
            high.furLayers = 10; high.groundBumps = true; high.textureDrop = 0; high.groundDetail = 2f;

            var levels = new[] { low, medium, high };
            foreach (QualityProfile level in levels) EditorUtility.SetDirty(level);

            // Unity packs only the shaders of pipelines it finds here.
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = levels[i < 2 ? 0 : i == 2 ? 1 : 2].pipeline;
                QualitySettings.vSyncCount = 0;
            }
            QualitySettings.SetQualityLevel(current, false);
            return levels;
        }

        private static QualityProfile Level(string name, float scale, int samples, float shadow, int cascades, int shadowSize, bool soft)
        {
            string path = Root + $"Settings/URP_{name}.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root + "Settings/URP_Renderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, path);
            }
            pipeline.supportsHDR = false;
            pipeline.renderScale = scale;
            pipeline.msaaSampleCount = samples;
            pipeline.shadowDistance = shadow;
            pipeline.shadowCascadeCount = cascades;
            pipeline.mainLightShadowmapResolution = shadowSize;
            pipeline.useSRPBatcher = true;
            var hidden = new SerializedObject(pipeline);
            hidden.FindProperty("m_SoftShadowsSupported").boolValue = soft;
            hidden.FindProperty("m_AdditionalLightsRenderingMode").intValue = 0;
            hidden.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            QualityProfile profile = Data<QualityProfile>(name);
            profile.pipeline = pipeline;
            return profile;
        }

        // ---------------------------------------------------------------- plants

        private static PlantSet CreatePlants()
        {
            Material oakBark = NatureMaterial("OakBark", Haven + "jolcham_oak_bark_01/jolcham_oak_bark_01_Diffuse.jpg", bumps: Haven + "jolcham_oak_bark_01/jolcham_oak_bark_01_nor_gl.jpg", wind: 0.12f);
            Material pineBark = NatureMaterial("PineBark", Haven + "pine_bark/pine_bark_Diffuse.jpg", bumps: Haven + "pine_bark/pine_bark_nor_gl.jpg", wind: 0.12f);
            Material oakLeaves = NatureMaterial("OakLeaves", Nature + "oak_leaves.png", clip: true, wind: 0.07f, through: 0.8f, tint: 1.45f);
            Material pineNeedles = NatureMaterial("PineNeedles", Nature + "pine_needles.png", clip: true, wind: 0.09f, through: 0.35f, tint: 1.15f, warm: 0.97f);
            Material oakFar = NatureMaterial("OakFar", Nature + "oak_far.png", clip: true, through: 0.4f, tint: 1.5f);
            Material pineFar = NatureMaterial("PineFar", Nature + "pine_far.png", clip: true, through: 0.2f, tint: 1.15f, warm: 0.97f);
            Material grass = NatureMaterial("GrassBlades", Nature + "grass_blades.png", clip: true, wind: 0.07f, through: 0.45f, tint: 1.05f, warm: 0.97f);
            Material fern = NatureMaterial("Fern", Haven + "fern_02/fern_02_cut.png", clip: true, wind: 0.03f, through: 0.6f, tint: 0.95f);

            var list = new List<PlantSet.Plant>();
            PlantSet.Plant Add(string name, PlantSet.Kind kind, string path, float per100, Vector4 likes, float small, float large, float lean, float sink, float solid, params Material[][] looks)
            {
                Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().OrderBy(m => m.name).ToArray();
                if (meshes.Length == 0) throw new BuildFailedException("No mesh in " + path);
                var plant = new PlantSet.Plant
                {
                    name = name, kind = kind, per100 = per100, likes = likes, scale = new Vector2(small, large), lean = lean, sink = sink, solid = solid,
                    levels = meshes.Select((m, i) => new PlantSet.Level { mesh = m, materials = looks[Mathf.Min(i, looks.Length - 1)] }).ToArray()
                };
                foreach (PlantSet.Level level in plant.levels)
                    if (level.mesh.subMeshCount != level.materials.Length)
                        throw new BuildFailedException($"{path}: {level.mesh.name} has {level.mesh.subMeshCount} parts but {level.materials.Length} materials.");
                Debug.Log($"PLANT {name}: {string.Join(", ", meshes.Select(m => $"{m.name} {m.triangles.Length / 3} tris {m.bounds.size:0.00}"))}");
                list.Add(plant);
                return plant;
            }

            for (int i = 0; i < 3; i++)
                Add("Oak " + i, PlantSet.Kind.Tree, Nature + $"oak{i}.fbx", 0.95f, new Vector4(1f, 0.10f, 0f, 0.12f), 0.75f, 1.2f, 0.1f, 0.25f, 0.32f,
                    new[] { oakBark, oakLeaves }, new[] { oakBark, oakLeaves }, new[] { oakFar });
            for (int i = 0; i < 2; i++)
                Add("Pine " + i, PlantSet.Kind.Tree, Nature + $"pine{i}.fbx", 0.7f, new Vector4(0.10f, 0.8f, 0f, 0.05f), 0.7f, 1.15f, 0.05f, 0.25f, 0.34f,
                    new[] { pineBark, pineNeedles }, new[] { pineBark, pineNeedles }, new[] { pineFar });
            Add("Tall grass", PlantSet.Kind.Grass, Nature + "grass_tall.fbx", 190f, new Vector4(0.07f, 1f, 0f, 0.10f), 0.7f, 1.35f, 0.5f, 0.02f, 0f, new[] { grass }).tall = true;
            Add("Short grass", PlantSet.Kind.Grass, Nature + "grass_short.fbx", 170f, new Vector4(0.28f, 1f, 0.12f, 0.15f), 0.6f, 1.3f, 0.7f, 0.02f, 0f, new[] { grass });
            for (int i = 0; i < 4; i++)
                Add("Fern " + i, PlantSet.Kind.Small, Haven + $"fern_02/fern_02_{i}.fbx", 9f, new Vector4(1f, 0.05f, 0f, 0.5f), 0.7f, 1.3f, 0.5f, 0.02f, 0f, new[] { fern });
            Material moss = NatureMaterial("MossRock", Haven + "rock_moss_set_01/rock_moss_set_01_diff_1k.jpg", bumps: Haven + "rock_moss_set_01/rock_moss_set_01_nor_gl_1k.jpg", tint: 1.1f);
            for (int i = 0; i < 6; i++)
                Add("Mossy rock " + i, PlantSet.Kind.Rock, Haven + $"rock_moss_set_01/rock_moss_set_01_{i}.fbx", 0.75f, new Vector4(0.16f, 0.12f, 0f, 1f), 0.4f, 1.25f, 0.8f, 0.3f, 0.9f, new[] { moss });
            Material boulder = NatureMaterial("Boulder", Haven + "boulder_01/boulder_01_diff_1k.jpg", bumps: Haven + "boulder_01/boulder_01_nor_gl_1k.jpg", tint: 0.8f, warm: 0.84f);
            Add("Boulder", PlantSet.Kind.Rock, Haven + "boulder_01/boulder_01_0.fbx", 1.1f, new Vector4(0.2f, 0.25f, 0f, 1f), 0.4f, 1.5f, 0.8f, 0.2f, 0.7f, new[] { boulder });
            Material stone = NatureMaterial("Stone", Haven + "rock_07/rock_07_diff_1k.jpg", bumps: Haven + "rock_07/rock_07_nor_gl_1k.jpg");
            Add("Stone", PlantSet.Kind.Small, Haven + "rock_07/rock_07_0.fbx", 22f, new Vector4(0.25f, 0.25f, 0.8f, 1f), 0.4f, 1.3f, 1f, 0.05f, 0f, new[] { stone });
            Material wood = NatureMaterial("DeadWood", Haven + "dry_branches_medium_01/dry_branches_medium_01_diff_1k.jpg", bumps: Haven + "dry_branches_medium_01/dry_branches_medium_01_nor_gl_1k.jpg");
            for (int i = 0; i < 3; i++)
                Add("Dead branch " + i, PlantSet.Kind.Small, Haven + $"dry_branches_medium_01/dry_branches_medium_01_{i}.fbx", 2.2f, new Vector4(1f, 0.15f, 0f, 0.3f), 0.7f, 1.4f, 1f, 0f, 0f, new[] { wood });

            PlantSet set = Data<PlantSet>("GorgePlants");
            set.plants = list.ToArray();
            EditorUtility.SetDirty(set);
            return set;
        }

        private static Material NatureMaterial(string name, string picture, string bumps = null, bool clip = false, float wind = 0f, float through = 0f, float tint = 1f, float warm = 1f)
        {
            Material m = Material(name, "Kaalvan/Nature");
            m.SetTexture("_BaseMap", Picture(picture));
            m.SetColor("_Tint", new Color(tint * warm, tint, tint / warm));
            m.SetFloat("_Wind", wind);
            m.SetFloat("_Through", through);
            m.SetFloat("_Wrap", clip ? 0.45f : 0.15f);
            m.SetFloat("_Cull", clip ? 0f : 2f);
            Switch(m, "_CLIP", "_Clip", clip);
            Switch(m, "_BUMPS", "_Bumps", bumps != null);
            if (bumps != null) m.SetTexture("_NormalMap", Picture(bumps));
            m.enableInstancing = true;
            return m;
        }

        // ---------------------------------------------------------------- animals

        /// <summary>The speeds are those of beasts.py, cow.py and hen.py.</summary>
        private static AnimalSet CreateAnimals()
        {
            AnimalKind Kind(string name, float size, float walk, float run, float thick, params string[] coats)
            {
                string file = $"{Animals}{name}/{name}.fbx";
                AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().ToArray();
                return new AnimalKind
                {
                    name = name, size = size, walkMade = walk, runMade = run, thick = thick, bird = name == "Hen" || name == "Cock",
                    model = AssetDatabase.LoadAssetAtPath<GameObject>(file) ?? throw new BuildFailedException("Missing animal: " + name),
                    coats = (coats.Length == 0 ? new[] { name.ToLowerInvariant() } : coats).Select(c =>
                    {
                        Material m = Material("Beast_" + c, "Kaalvan/Person");
                        m.SetTexture("_BaseMap", Picture($"{Animals}{name}/{c}_albedo.png"));
                        m.SetFloat("_Bright", 1.1f);
                        m.SetFloat("_Cull", 2f);
                        return m;
                    }).ToArray(),
                    calls = AssetDatabase.FindAssets($"voice_{name.ToLowerInvariant()}_ t:AudioClip", new[] { Root + "Audio" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray(),
                    moves = Beast.Names.Select(m => clips.FirstOrDefault(c => c.name == m) ?? throw new BuildFailedException($"{name} has no movement {m}")).ToArray()
                };
            }
            AnimalSet set = Data<AnimalSet>("Animals");
            set.kinds = new[]
            {
                Kind("Cow", 2f, 0.48f, 2.6f, 1.2f), Kind("Buffalo", 2.15f, 0.46f, 2.5f, 1.55f), Kind("Goat", 1.12f, 0.62f, 5.6f, 0.62f, "goat", "goat2"),
                Kind("Dog", 0.98f, 0.72f, 6f, 0.5f), Kind("Ghooral", 1.18f, 0.62f, 6.2f, 0.64f), Kind("Hen", 0.25f, 1.2f, 6f, 0.3f), Kind("Cock", 0.29f, 1.2f, 6f, 0.33f)
            };
            EditorUtility.SetDirty(set);
            return set;
        }

        // ---------------------------------------------------------------- village

        /// <summary>The parts of each mesh are listed by village.py; the materials here have the same order.</summary>
        private static VillageSet CreateVillage()
        {
            Material Of(string name, string set, float tint, float warm = 1f) => NatureMaterial(name, Haven + $"{set}/{set}_diff_1k.jpg", bumps: Haven + $"{set}/{set}_nor_gl_1k.jpg", tint: tint, warm: warm);
            Material stone = Of("VillageStone", "castle_wall_slates", 1f), wood = Of("VillageWood", "weathered_planks", 1.15f, 1.04f), clay = Of("VillageClay", "clay_plaster", 1f), paving = Of("VillagePaving", "stone_pathway", 0.8f, 0.94f);
            Material slate = NatureMaterial("VillageSlate", Haven + "mossy_rock/mossy_rock_Diffuse.jpg", bumps: Haven + "mossy_rock/mossy_rock_nor_gl.jpg", tint: 0.95f, warm: 0.96f);
            Material dark = NatureMaterial("VillageDark", Haven + "clay_plaster/clay_plaster_diff_1k.jpg", tint: 0.10f), pot = NatureMaterial("VillagePot", Haven + "clay_plaster/clay_plaster_diff_1k.jpg", tint: 0.5f, warm: 1.10f);
            Material wheat = NatureMaterial("Wheat", Homes + "wheat.png", clip: true, wind: 0.05f, through: 0.45f, tint: 1.05f, warm: 0.95f);
            foreach (Material m in new[] { stone, slate, wood, clay, paving, dark }) m.SetFloat("_Vary", 0.08f);
            Material iron = GunMaterial("VillageIron", null, new Color(0.10f, 0.10f, 0.11f), 0.5f);

            VillageSet set = Data<VillageSet>("Village");
            VillageSet.Thing Thing(string file, params Material[] materials)
            {
                Mesh[] meshes = AssetDatabase.LoadAllAssetsAtPath(Homes + file + ".fbx").OfType<Mesh>().OrderBy(m => m.name).ToArray();
                if (meshes.Length == 0) throw new BuildFailedException("No mesh in " + file);
                if (meshes[0].subMeshCount != materials.Length) throw new BuildFailedException($"{file} has {meshes[0].subMeshCount} parts but {materials.Length} materials.");
                return new VillageSet.Thing { meshes = meshes, materials = materials };
            }
            set.houseA = Thing("HouseA", stone, slate, wood, clay, dark);
            set.houseB = Thing("HouseB", stone, slate, wood, clay, dark);
            set.doorLeaf = Thing("DoorLeaf", wood, dark);
            set.gothLeaf = Thing("GothLeaf", wood, dark);
            set.spring = Thing("Spring", stone, slate, dark);
            set.straw = Thing("Straw", dark, wheat);
            set.pot = Thing("Pot", pot);
            set.hearth = Thing("Hearth", stone, wood);
            set.sickle = Thing("Sickle", wood, iron);
            set.sheaf = Thing("Sheaf", wheat);
            set.wheat = Thing("Wheat", wheat);
            set.stubble = Thing("Stubble", wheat);
            set.wall = stone;
            set.paving = paving;
            set.fire = Material("Fire", "Kaalvan/Fire");
            EditorUtility.SetDirty(set);
            return set;
        }

        // ---------------------------------------------------------------- scene

        private static void CreateScene(QualityProfile[] levels, PlantSet plants)
        {
            Material ground = Material("GorgeGround", "Kaalvan/Ground");
            void Lay(string slot, string set, bool bumps)
            {
                ground.SetTexture("_" + slot, Picture(Haven + $"{set}/{set}_Diffuse.jpg"));
                if (bumps) ground.SetTexture("_" + slot + "Bumps", Picture(Haven + $"{set}/{set}_nor_gl.jpg"));
            }
            Lay("Litter", "forest_leaves_03", true);
            Lay("Grass", "withered_grass", false);
            Lay("Soil", "brown_mud_leaves_01", true);
            Lay("Rock", "mossy_rock", true);

            Material skin = CatMaterial("TigressSkin", false, false), face = CatMaterial("TigressFace", false, true), fur = CatMaterial("TigressFur", true, false);
            Material sky = Material("GorgeSky", "Kaalvan/Sky");
            sky.SetTexture("_Noise", Picture(Haven + "mossy_rock/mossy_rock_Diffuse.jpg"));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0011f;
            RenderSettings.fogColor = Haze;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.60f, 0.70f);
            RenderSettings.ambientEquatorColor = new Color(0.43f, 0.44f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.17f, 0.14f, 0.10f);
            RenderSettings.skybox = sky;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.92f, 0.78f);
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 1f;
            sun.shadowNormalBias = 0.6f;
            // About half past two on an April afternoon: high in the south-west. The gorge side faces east.
            sun.transform.rotation = Quaternion.Euler(51f, 62f, 0f);
            RenderSettings.sun = sun;

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 58f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2600f;
            cameraObject.AddComponent<AudioListener>();

            var bootstrap = new GameObject("GorgeBootstrap").AddComponent<GorgeBootstrap>();
            var s = new SerializedObject(bootstrap);
            void Set(string field, Object value)
            {
                if (value == null) throw new BuildFailedException("Missing: " + field);
                s.FindProperty(field).objectReferenceValue = value;
            }
            Set("landData", AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/Land.bytes"));
            Set("ground", ground);
            Set("plants", plants);
            Set("movement", Data<PlayerMovementConfig>("PlayerMovement"));
            Set("corbettModel", AssetDatabase.LoadAssetAtPath<GameObject>(Corbett + "Corbett.fbx"));
            Set("corbett", PersonMaterial("Corbett", "Corbett", false));
            Set("corbettHair", PersonMaterial("CorbettHair", "Corbett", true));
            void SetMoves(string field, string model, string[] names)
            {
                AnimationClip[] moves = AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().ToArray();
                SerializedProperty clips = s.FindProperty(field);
                clips.arraySize = names.Length;
                for (int i = 0; i < names.Length; i++)
                    clips.GetArrayElementAtIndex(i).objectReferenceValue = moves.FirstOrDefault(c => c.name == names[i]) ?? throw new BuildFailedException("Missing movement: " + names[i]);
            }
            SetMoves("corbettMoves", Corbett + "Corbett.fbx", GaitBlend.Names);
            Set("kakarConfig", Data<KakarConfig>("Kakar"));
            Set("kakarModel", AssetDatabase.LoadAssetAtPath<GameObject>(Deer + "Kakar.fbx"));
            SetMoves("kakarMoves", Deer + "Kakar.fbx", KakarMoves.Names);
            Material kakar = Material("Kakar", "Kaalvan/Person");
            kakar.SetTexture("_BaseMap", Picture(Deer + "kakar_albedo.png"));
            kakar.SetFloat("_Bright", 1.15f);
            kakar.SetFloat("_Cull", 2f);
            Set("kakar", kakar);
            Set("fearConfig", Data<FearConfig>("Fear"));
            Set("tigressModel", AssetDatabase.LoadAssetAtPath<GameObject>(Cat + "Tigress.fbx"));
            SetMoves("tigressMoves", Cat + "Tigress.fbx", TigressMoves.Names);
            Set("sounds", CreateSounds());
            Set("people", CreatePeople());
            Set("village", CreateVillage());
            Set("animals", CreateAnimals());
            Material water = Material("Stream", "Kaalvan/Water");
            water.SetTexture("_Ripples", Picture(Haven + "mossy_rock/mossy_rock_nor_gl.jpg"));
            water.SetTexture("_Foam", Picture(Haven + "mossy_rock/mossy_rock_Diffuse.jpg"));
            Set("water", water);
            Set("smoke", Material("Smoke", "Kaalvan/Smoke"));
            Set("signFlat", Material("SignFlat", "Kaalvan/Sign"));
            Material solid = Material("SignSolid", "Kaalvan/Sign");
            solid.EnableKeyword("_SOLID");
            solid.SetFloat("_Solid", 1f);
            solid.SetFloat("_From", 1f);
            solid.SetFloat("_To", 0f);
            solid.SetFloat("_Write", 1f);
            solid.SetFloat("_Nearer", 0f);
            solid.renderQueue = 2951; // after the flat signs, which may lie under it
            Set("signSolid", solid);
            Set("steel", GunMaterial("GunSteel", null, new Color(0.055f, 0.06f, 0.07f), 0.75f));
            Set("wood", GunMaterial("GunWood", Picture(Haven + "pine_bark/pine_bark_Diffuse.jpg"), new Color(0.20f, 0.105f, 0.05f), 0.4f));
            Set("bright", GunMaterial("GunBright", null, new Color(0.85f, 0.80f, 0.66f), 0.3f));
            Set("boulder", AssetDatabase.LoadAssetAtPath<Material>(Materials + "Boulder.mat"));
            Set("boulderMesh", AssetDatabase.LoadAllAssetsAtPath(Haven + "boulder_01/boulder_01_0.fbx").OfType<Mesh>().OrderBy(m => m.name).First());
            Set("rifleModel", AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Equipment/Rifle500.fbx"));
            Set("martiniModel", AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Equipment/Martini.fbx"));
            Set("shotgunModel", AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Art/Equipment/Shotgun12.fbx"));
            s.FindProperty("menuPicture").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture>(Root + "Art/UI/menu.jpg");
            Set("skin", skin);
            Set("face", face);
            Set("fur", fur);
            Set("view", camera);
            SerializedProperty list = s.FindProperty("levels");
            list.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = levels[i];
            s.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static Material PersonMaterial(string name, string person, bool hair)
        {
            string pictures = $"{People}{person}/{person.ToLowerInvariant()}_";
            Material m = Material(name, "Kaalvan/Person");
            m.SetTexture("_BaseMap", Picture(pictures + "albedo.png"));
            m.SetTexture("_NormalMap", Picture(pictures + "normal.png"));
            m.SetFloat("_Cull", 0f); // coat and shorts are open below
            Switch(m, "_CLIP", "_Clip", hair);
            return m;
        }

        private static Material GunMaterial(string name, Texture picture, Color colour, float shine)
        {
            Material m = Material(name, "Kaalvan/Metal");
            m.SetTexture("_BaseMap", picture);
            m.SetColor("_Colour", colour);
            m.SetFloat("_Shine", shine);
            return m;
        }

        private static Material CatMaterial(string name, bool hair, bool twoSided)
        {
            Material m = Material(name, "Kaalvan/Fur");
            m.SetTexture("_BaseMap", Picture(Cat + "tigress_albedo.png"));
            m.SetTexture("_NormalMap", Picture(Cat + "tigress_normal.png"));
            m.SetTexture("_FurMap", Picture(Cat + "tigress_fur.png"));
            m.SetFloat("_Cull", twoSided ? 0f : 2f);
            Switch(m, "_HAIR", "_Hair", hair);
            return m;
        }

        // ---------------------------------------------------------------- helpers

        private static void Switch(Material m, string keyword, string property, bool on)
        {
            m.SetFloat(property, on ? 1f : 0f);
            if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }

        private static Texture2D Picture(string path)
        {
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (picture == null) throw new BuildFailedException("Missing picture: " + path);
            return picture;
        }

        private static Material Material(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new BuildFailedException(shaderName + " was not found.");
            if (ShaderUtil.ShaderHasError(shader)) throw new BuildFailedException(shaderName + " has errors.");
            string path = Materials + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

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
