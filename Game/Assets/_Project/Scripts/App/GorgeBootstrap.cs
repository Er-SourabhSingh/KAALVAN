using System.Collections;
using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Fear;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Player;
using Kaalvan.UI;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>Builds the stage 1 proof (SPEC-20): the real gorge, its plants, the tigress and the player.</summary>
    public sealed class GorgeBootstrap : MonoBehaviour
    {
        private const float PlantReach = 260f;

        // On a warm afternoon the air moves up the hill, here to the west and a little north.
        private static readonly Vector2 Wind = new Vector2(-0.9f, 0.35f);

        [SerializeField] private TextAsset landData;
        [SerializeField] private Material ground;
        [SerializeField] private PlantSet plants;
        [SerializeField] private QualityProfile[] levels; // Low, Medium, High
        [SerializeField] private PlayerMovementConfig movement;
        [SerializeField] private GameObject corbettModel;
        [SerializeField] private AnimationClip[] corbettMoves; // in the order of GaitBlend
        [SerializeField] private Material corbett, corbettHair;
        [SerializeField] private FearConfig fearConfig;
        [SerializeField] private GameObject tigressModel;
        [SerializeField] private AnimationClip tigressWalk;
        [SerializeField] private Material skin, face, fur;
        [SerializeField] private KakarConfig kakarConfig;
        [SerializeField] private GameObject kakarModel;
        [SerializeField] private AnimationClip[] kakarMoves; // in the order of KakarMoves
        [SerializeField] private Material kakar;
        [SerializeField] private Camera view;

        private FearModel _fear;
        private HeartSound _heart;
        private PlantField _field;
        private FurCoat _coat;
        private GorgeHud _hud;
        private PlayerMotor _player;
        private SkinnedMeshRenderer _bodyFull, _bodyLow, _kakarFull, _kakarLow;
        private int _level;

        public Land Land { get; private set; }
        public Transform Tigress { get; private set; }
        public KakarBrain Kakar { get; private set; }
        public Transform Player => _player.transform;
        public bool Ready { get; private set; }
        public int PlantsDrawn => _field.DrawnLastFrame;

        private IEnumerator Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            float began = Time.realtimeSinceStartup;
            LoadingScreen screen = LoadingScreen.Show();
            yield return null;
            Land = new Land(landData.bytes);
            Transform world = new GameObject("World").transform;
            yield return InParts(GroundBuilder.Build(Land, ground, world), screen, 0f, 0.6f);
            _field = new GameObject("Plants").AddComponent<PlantField>();
            yield return InParts(_field.Initialise(Land, plants, levels[0], view, PlantReach, 1907), screen, 0.6f, 1f);
            AddTigress();
            Physics.SyncTransforms();
            AddPlayer();
            AddKakar();
            _fear = new FearModel(fearConfig);
            _heart = gameObject.AddComponent<HeartSound>();
            SetLevel(FirstLevel());
            screen.Close();
            Ready = true;
            Debug.Log($"The gorge was built in {Time.realtimeSinceStartup - began:0.0} s.");
        }

        /// <summary>Gives the phone a frame after every 30 ms of work. Android closes an app that does not answer a touch for 5 seconds.</summary>
        private static IEnumerator InParts(IEnumerable<float> work, LoadingScreen screen, float from, float to)
        {
            float started = Time.realtimeSinceStartup;
            foreach (float done in work)
            {
                if (Time.realtimeSinceStartup - started < 0.03f) continue;
                screen.Report(Mathf.Lerp(from, to, done));
                yield return null;
                started = Time.realtimeSinceStartup;
            }
        }

        /// <summary>A phone with little memory starts on Low. The player can change it.</summary>
        private int FirstLevel()
        {
            int memory = SystemInfo.systemMemorySize;
            return memory < 5500 ? 0 : memory < 9500 ? 1 : 2;
        }

        public void SetLevel(int level)
        {
            _level = Mathf.Clamp(level, 0, levels.Length - 1);
            QualityProfile q = levels[_level];
            QualitySettings.renderPipeline = q.pipeline;
            QualitySettings.globalTextureMipmapLimit = q.textureDrop;
            QualitySettings.lodBias = q.groundDetail;
            QualitySettings.anisotropicFiltering = _level == 2 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            Application.targetFrameRate = q.framesPerSecond;
            if (q.groundBumps) Shader.EnableKeyword("KAALVAN_GROUND_BUMPS");
            else Shader.DisableKeyword("KAALVAN_GROUND_BUMPS");
            _field.SetQuality(q);
            _coat.SetLayers(q.furLayers);
            _bodyFull.enabled = _level > 0;
            _bodyLow.enabled = _level == 0;
            _kakarFull.enabled = _level > 0;
            _kakarLow.enabled = _level == 0;
            _hud.ShowQuality(q.name);
        }

        private void AddTigress()
        {
            GameObject animal = Instantiate(tigressModel);
            animal.name = "Tigress";
            Tigress = animal.transform;
            var body = animal.GetComponentInChildren<SkinnedMeshRenderer>();
            _coat = animal.AddComponent<FurCoat>();
            _coat.Initialise(body, skin, face, fur);
            var play = animal.AddComponent<ClipPlayer>();
            play.Play(tigressWalk);
            animal.AddComponent<TrailWalker>().Initialise(Land, Land.Trail, 0.85f, Land.Trail.Count * 0.5f + 16f);
        }

        /// <summary>One barking deer feeds beside the trail, further along than the tigress.</summary>
        private void AddKakar()
        {
            GameObject animal = Instantiate(kakarModel);
            animal.name = "Kakar";
            foreach (SkinnedMeshRenderer body in animal.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                body.sharedMaterial = kakar;
                if (body.name == "KakarLow") _kakarLow = body;
                else _kakarFull = body;
            }
            Kakar = animal.AddComponent<KakarBrain>();
            Kakar.Initialise(kakarConfig, Land, FeedingPlace(Land.Trail.Count / 2 + 62), Wind, _player.transform);
            Kakar.Fears(_player, 1f);
            Kakar.Fears(Tigress.GetComponent<TrailWalker>(), kakarConfig.tigressFear);
            animal.AddComponent<KakarMoves>().Initialise(Kakar, kakarMoves, Land.Height);
            animal.AddComponent<KakarVoice>().Initialise(Kakar, view.transform);
        }

        /// <summary>The flattest ground close to a point of the trail.</summary>
        private Vector3 FeedingPlace(int metre)
        {
            Vector3 trail = Land.Trail[Mathf.Clamp(metre, 0, Land.Trail.Count - 1)], best = trail;
            float flattest = 0f;
            for (int i = 0; i < 48; i++)
            {
                float turn = i * 2.4f, away = 4f + i * 0.2f;
                float x = trail.x + Mathf.Cos(turn) * away, z = trail.z + Mathf.Sin(turn) * away, flat = Land.Normal(x, z, 1.5f).y;
                if (flat <= flattest) continue;
                flattest = flat;
                best = Land.Point(x, z);
            }
            return best;
        }

        private void AddPlayer()
        {
            Vector3 start = Land.Trail[Land.Trail.Count / 2];
            Vector3 ahead = Land.Trail[Land.Trail.Count / 2 + 6];
            var player = new GameObject("Player");
            player.transform.position = Land.Point(start.x, start.z) + Vector3.up * 0.2f;
            player.AddComponent<CharacterController>();
            _player = player.AddComponent<PlayerMotor>();
            _player.Initialise(movement);
            _player.FallLimit = -200f;
            GameObject person = Instantiate(corbettModel, player.transform, false);
            person.name = "Corbett";
            foreach (SkinnedMeshRenderer body in person.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                body.sharedMaterials = new[] { corbett, corbettHair };
                if (body.name == "CorbettLow") _bodyLow = body;
                else _bodyFull = body;
            }
            person.AddComponent<PersonMoves>().Initialise(_player, corbettMoves, Land.Height);
            var follow = view.gameObject.AddComponent<FollowCamera>();
            follow.Follow(player.transform, Quaternion.LookRotation(ahead - start).eulerAngles.y);
            var input = player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerController>().Initialise(input, _player, follow);

            _hud = new GameObject("UI").AddComponent<GorgeHud>();
            _hud.Initialise(input);
            _hud.QualityAsked += () => SetLevel((_level + 1) % levels.Length);
            _hud.MoreNumbers = () => $"heart {_fear.BeatsPerMinute:0}  plants {PlantsDrawn}  kakar {Kakar.State} {Kakar.Senses.Fear:0.0}";
        }

        private void Update()
        {
            if (_fear == null) return;
            float distance = Vector3.Distance(Tigress.position, _player.Position);
            float pressure = Mathf.InverseLerp(45f, 6f, distance);
            int beats = _fear.Tick(Time.deltaTime, pressure, _player.CurrentSpeed < 0.2f);
            if (beats > 0) _heart.Beat(_fear.HeartVolume);
        }
    }
}
