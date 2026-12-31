using System.Collections;
using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Fear;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Sound;
using Kaalvan.Gameplay.Village;
using Kaalvan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kaalvan.App
{
    public enum GameMode { Menu, Village, Hunt, Walk }

    /// <summary>Shows the menu, then builds the real gorge with its plants, animals and the player, for a free walk (SPEC-20), the last hunt (SPEC-22) or the village (SPEC-23).</summary>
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
        [SerializeField] private PeopleSet people;
        [SerializeField] private VillageSet village;
        [SerializeField] private GameObject tigressModel;
        [SerializeField] private AnimationClip[] tigressMoves; // in the order of TigressMove
        [SerializeField] private Material skin, face, fur;
        [SerializeField] private KakarConfig kakarConfig;
        [SerializeField] private GameObject kakarModel;
        [SerializeField] private AnimationClip[] kakarMoves; // in the order of KakarMoves
        [SerializeField] private Material kakar;
        [SerializeField] private SoundSet sounds;
        [SerializeField] private Material water, smoke, steel, wood, bright, boulder;
        [SerializeField] private GameObject rifleModel, shotgunModel;
        [SerializeField] private Mesh boulderMesh;
        [SerializeField] private Texture menuPicture;
        [SerializeField] private Camera view;

        private FearModel _fear;
        private HeartSound _heart;
        private PlantField _field;
        private FurCoat _coat;
        private GorgeHud _hud;
        private PlayerMotor _player;
        private ForestSound _forest;
        private BodySound _body;
        private PersonMoves _person;
        private PlayerInputReader _input;
        private FollowCamera _follow;
        private SkinnedMeshRenderer _bodyFull, _bodyLow, _kakarFull, _kakarLow;
        private int _level;

        /// <summary>Skips the menu; used by the automatic check.</summary>
        public static GameMode First { get; set; }

        public GameMode Mode { get; private set; }
        public LastHunt Hunt { get; private set; }
        public HuntPeople Folk { get; private set; }
        public ClosedDoors Doors { get; private set; }
        public BodySound Body => _body;
        public Land Land { get; private set; }
        public Transform Tigress { get; private set; }
        public KakarBrain Kakar { get; private set; }
        public Transform Player => _player.transform;
        public bool Ready { get; private set; }
        public int PlantsDrawn => _field.DrawnLastFrame;

        private IEnumerator Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Mode = First;
            First = GameMode.Menu;
            if (Mode == GameMode.Menu) MainMenu.Show(menuPicture, () => Mode = GameMode.Village, () => Mode = GameMode.Hunt, () => Mode = GameMode.Walk);
            while (Mode == GameMode.Menu) yield return null;
            Vector2Int middle = Mode == GameMode.Hunt ? LastHunt.Middle : Mode == GameMode.Village ? VillagePlan.Middle : Vector2Int.zero;
            float began = Time.realtimeSinceStartup;
            LoadingScreen screen = LoadingScreen.Show();
            yield return null;
            Land = new Land(landData.bytes);
            Transform world = new GameObject("World").transform;
            yield return InParts(GroundBuilder.Build(Land, ground, world, middle), screen, 0f, 0.6f);
            _field = new GameObject("Plants").AddComponent<PlantField>();
            yield return InParts(_field.Initialise(Land, plants, levels[0], view, PlantReach, 1907, middle), screen, 0.6f, 1f);
            WaterBuilder.Build(Land, water, world);
            VillageBuilder.Result houses = Mode == GameMode.Village ? VillageBuilder.Build(Land, village, plants, smoke, world) : null;
            if (houses == null) AddTigress(); // near Pali she is heard and feared, not seen
            Physics.SyncTransforms();
            AddPlayer();
            _fear = new FearModel(fearConfig);
            _heart = gameObject.AddComponent<HeartSound>();
            _forest = gameObject.AddComponent<ForestSound>();
            _forest.Initialise(sounds, Land, view.transform);
            _body = _player.gameObject.AddComponent<BodySound>();
            _body.Initialise(sounds, Land, _player, _person);
            if (houses != null) AddVillage(houses);
            else if (Mode == GameMode.Hunt) AddHunt();
            else AddKakar();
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
            if (_coat != null) _coat.SetLayers(q.furLayers);
            if (Doors != null) Doors.Life.SetLevel(_level);
            _bodyFull.enabled = _level > 0;
            _bodyLow.enabled = _level == 0;
            if (Folk != null) Folk.SetLevel(_level);
            if (Kakar != null)
            {
                _kakarFull.enabled = _level > 0;
                _kakarLow.enabled = _level == 0;
            }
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
            var moves = animal.AddComponent<TigressMoves>();
            moves.Initialise(tigressMoves, Land.Height);
            moves.Speed = 0.85f;
            if (Mode == GameMode.Hunt)
            {
                animal.AddComponent<HuntedTigress>().Initialise(Land, moves, tigressMoves[(int)TigressMove.Stand]);
                return;
            }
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

        private void AddVillage(VillageBuilder.Result houses)
        {
            GameObject rifle = Weapon(rifleModel, "Rifle"), shotgun = Weapon(shotgunModel, "Shotgun");
            var gunman = _player.gameObject.AddComponent<Gunman>();
            gunman.Initialise(_person.transform, view, _follow, _player, sounds, _fear, rifle, shotgun, smoke);
            var wheat = new GameObject("Wheat").AddComponent<WheatFields>();
            wheat.Initialise(Land, village, view);
            var life = gameObject.AddComponent<VillageLife>();
            life.Initialise(Land, people, village, houses, wheat, _player.transform, view.transform);
            Doors = gameObject.AddComponent<ClosedDoors>();
            Doors.Initialise(Land, view, _player, gunman, life, _forest);
        }

        private GameObject Weapon(GameObject model, string name)
        {
            // The imported model carries its own turn, so it needs a parent that can be aimed.
            var gun = new GameObject(name);
            Instantiate(model, gun.transform, false);
            gun.GetComponentInChildren<MeshRenderer>().sharedMaterials = new[] { wood, steel, bright };
            return gun;
        }

        private void AddHunt()
        {
            Vector2 at = LastHunt.RockPlace;
            var rock = new GameObject("The last rock", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            rock.GetComponent<MeshFilter>().sharedMesh = rock.GetComponent<MeshCollider>().sharedMesh = boulderMesh;
            rock.GetComponent<MeshRenderer>().sharedMaterial = boulder;
            Vector3 size = boulderMesh.bounds.size;
            rock.transform.localScale = new Vector3(6.2f / size.x, 4.6f / size.y, 5.2f / size.z); // 12 to 14 feet stand above the ground
            rock.transform.position = Land.Point(at.x, at.y) - Vector3.up * (0.7f + boulderMesh.bounds.min.y * rock.transform.localScale.y);
            Physics.SyncTransforms();
            Vector3 ledge = Physics.Raycast(Land.Point(at.x, at.y) + Vector3.up * 12f, Vector3.down, out RaycastHit top, 14f) ? top.point : Land.Point(at.x, at.y);

            GameObject rifle = Weapon(rifleModel, "Rifle"), shotgun = Weapon(shotgunModel, "Shotgun");
            Vector2 lean = LastHunt.ShotgunPlace;
            shotgun.transform.position = Land.Point(lean.x, lean.y);
            GameObject spare = Instantiate(shotgun);
            shotgun.SetActive(false);

            var gunman = _player.gameObject.AddComponent<Gunman>();
            gunman.Initialise(_person.transform, view, _follow, _player, sounds, _fear, rifle, shotgun, smoke);
            Folk = gameObject.AddComponent<HuntPeople>();
            Folk.Initialise(Land, people, _player.transform, view.transform, spare.transform, lean, LastHunt.Cover);
            Hunt = gameObject.AddComponent<LastHunt>();
            Hunt.Initialise(Land, view, _follow, _player, _input, gunman, Tigress.GetComponent<HuntedTigress>(), _fear, _forest, sounds, spare.transform, ledge, Folk);
        }

        public static void BackToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
            if (Mode == GameMode.Hunt)
            {
                start = Land.Point(LastHunt.StartPlace.x, LastHunt.StartPlace.y);
                ahead = Land.Point(LastHunt.Cover.x, LastHunt.Cover.y);
            }
            if (Mode == GameMode.Village)
            {
                Vector2 a = VillagePlan.World(VillagePlan.StartPlace), b = VillagePlan.World(VillagePlan.Hearth);
                start = Land.Point(a.x, a.y);
                ahead = Land.Point(b.x, b.y);
            }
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
            _person = person.AddComponent<PersonMoves>();
            _person.Initialise(_player, corbettMoves, Land.Height);
            _follow = view.gameObject.AddComponent<FollowCamera>();
            _follow.Follow(player.transform, Quaternion.LookRotation(ahead - start).eulerAngles.y);
            _input = player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerController>().Initialise(_input, _player, _follow);

            _hud = new GameObject("UI").AddComponent<GorgeHud>();
            _hud.Initialise(_input);
            _hud.MenuAsked += BackToMenu;
            _hud.QualityAsked += () => SetLevel((_level + 1) % levels.Length);
            _hud.MoreNumbers = () => $"heart {_fear.BeatsPerMinute:0}  plants {PlantsDrawn}  " + (Kakar != null ? $"kakar {Kakar.State} {Kakar.Senses.Fear:0.0}" : "");
        }

        private void Update()
        {
            if (_fear == null) return;
            float distance = Tigress != null ? Vector3.Distance(Tigress.position, _player.Position) : 999f;
            float pressure = Doors != null ? Doors.Pressure : Hunt != null ? Hunt.Pressure : Mathf.InverseLerp(45f, 6f, distance);
            if (Hunt == null && Doors == null) _forest.Danger = distance < 30f ? 1f : 0f;
            _body.Fear = _fear.Fear;
            int beats = _fear.Tick(Time.deltaTime, pressure, _player.CurrentSpeed < 0.2f);
            if (beats <= 0) return;
            _heart.Beat(_fear.HeartVolume);
            if (Hunt != null) Hunt.Gun.Beat();
            if (Doors != null) Doors.Gun.Beat();
        }
    }
}
