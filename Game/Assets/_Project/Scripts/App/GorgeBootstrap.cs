using System;
using System.Collections;
using System.Collections.Generic;
using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Fear;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Sound;
using Kaalvan.Gameplay.Village;
using Kaalvan.Gameplay.World;
using Kaalvan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kaalvan.App
{
    public enum GameMode { Menu, Village, Hunt, Walk, Roam, Story }

    /// <summary>Shows the menu, then builds the real gorge with its plants, animals and the player, for a free walk (SPEC-20), the last hunt (SPEC-22) or the village (SPEC-23).</summary>
    public sealed class GorgeBootstrap : MonoBehaviour
    {
        private const float PlantReach = 260f, MapHalf = 150f, LandHalf = 132f;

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
        [SerializeField] private AnimalSet animals;
        [SerializeField] private GameObject tigressModel;
        [SerializeField] private AnimationClip[] tigressMoves; // in the order of TigressMove
        [SerializeField] private Material skin, face, fur;
        [SerializeField] private KakarConfig kakarConfig;
        [SerializeField] private GameObject kakarModel;
        [SerializeField] private AnimationClip[] kakarMoves; // in the order of KakarMoves
        [SerializeField] private Material kakar;
        [SerializeField] private SoundSet sounds;
        [SerializeField] private Material water, smoke, steel, wood, bright, boulder, signFlat, signSolid;
        [SerializeField] private GameObject rifleModel, shotgunModel, martiniModel;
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
        private bool _goOn;
        private MapView _map;
        private PauseMenu _pause;

        /// <summary>Skips the menu; used by the automatic check.</summary>
        public static GameMode First { get; set; }

        public GameMode Mode { get; private set; }
        public LastHunt Hunt { get; private set; }
        public HuntPeople Folk { get; private set; }
        public ClosedDoors Doors { get; private set; }
        public Roaming Roam { get; private set; }
        /// <summary>Plays the missions that are told in simple steps (SPEC-28).</summary>
        public Teller Story { get; private set; }
        /// <summary>The number of the told mission.</summary>
        public static int Telling { get; set; }
        /// <summary>Which place of the told mission, when it has more than one.</summary>
        public static int TellingPart { get; set; }
        private static int _next = -1, _nextPart;
        private Tale _tale;
        public VillageHerd Herd { get; private set; }
        public VillageLife Life => Doors != null ? Doors.Life : Roam != null ? Roam.Life : Story != null ? Story.Life : null;
        private HuntHud StoryHud => Doors != null ? Doors.Hud : Hunt != null ? Hunt.Hud : Roam != null ? Roam.Hud : Story != null ? Story.Hud : null;
        private bool InPali => Mode == GameMode.Village || Mode == GameMode.Roam || _tale != null && _tale.Area == Area.Pali;
        private bool InTheValley => _tale != null && _tale.Area == Area.Valley;
        private bool AtTheHunt => Mode == GameMode.Hunt || _tale != null && _tale.Area == Area.Hunt;
        private static GameMode _repeat;

        /// <summary>Loads the scene again and goes on from the last saved step.</summary>
        public static void Repeat(GameMode mode)
        {
            _repeat = mode;
            BackToMenu();
        }

        /// <summary>Goes straight to the next mission of the story, or to the menu after the last one.</summary>
        public static void StartMission(int number, int part = 0)
        {
            _next = number < Missions.All.Length ? number : -1;
            _nextPart = part;
            BackToMenu();
        }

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
            _goOn = GoOn;
            First = GameMode.Menu;
            GoOn = false;
            // An automatic check never touches the player's own saved game.
            if (Mode != GameMode.Menu && SaveGame.Folder == null) SaveGame.Folder = Application.temporaryCachePath;
            if (_repeat != GameMode.Menu) { Mode = _repeat; _goOn = true; _repeat = GameMode.Menu; }
            if (_next >= 0) { Choose(Missions.All[_next], _nextPart); _goOn = false; _next = -1; }
            Obstacles.Clear();
            Targets.Clear();
            AudioListener.volume = GameSettings.Sound;
            GameSettings.Changed += ApplySettings;
            if (Mode == GameMode.Menu) Menu = MainMenu.Show(menuPicture, Offer());
            while (Mode == GameMode.Menu) yield return null;
            _tale = Mode == GameMode.Story ? Tales.Of(Telling, TellingPart) : null;
            if (_tale != null && _tale.Night) MakeNight();
            Shader.SetGlobalColor("_SkyAbove", RenderSettings.ambientSkyColor.linear);
            Shader.SetGlobalColor("_SkyAround", RenderSettings.ambientEquatorColor.linear);
            Shader.SetGlobalColor("_SkyBelow", RenderSettings.ambientGroundColor.linear);
            Vector2Int middle = AtTheHunt ? LastHunt.Middle : InPali ? VillagePlan.Middle : InTheValley ? Valley.Middle : Vector2Int.zero;
            float began = Time.realtimeSinceStartup;
            LoadingScreen screen = LoadingScreen.Show();
            yield return null;
            Land = new Land(landData.bytes);
            Transform world = new GameObject("World").transform;
            yield return InParts(GroundBuilder.Build(Land, ground, world, middle), screen, 0f, 0.55f);
            _field = new GameObject("Plants").AddComponent<PlantField>();
            yield return InParts(_field.Initialise(Land, plants, levels[0], view, PlantReach, 1907, middle), screen, 0.55f, 0.88f);
            var sheet = new Texture2D(MapPainter.Size, MapPainter.Size, TextureFormat.RGB24, true) { name = "Map", wrapMode = TextureWrapMode.Clamp };
            yield return InParts(MapPainter.Paint(sheet, Land, middle, MapHalf, InPali), screen, 0.88f, 1f);
            WaterBuilder.Build(Land, water, world);
            VillageBuilder.Result houses = InPali ? VillageBuilder.Build(Land, village, plants, smoke, world) : null;
            if (houses == null && (_tale == null || _tale.DeadTigress)) AddTigress(); // near Pali and in the told missions she is heard and feared, not seen
            Physics.SyncTransforms();
            AddPlayer();
            _player.LandMiddle = middle;
            _player.LandHalf = LandHalf;
            Obstacles.Movers.Add(_player.transform);
            _fear = new FearModel(fearConfig);
            _heart = gameObject.AddComponent<HeartSound>();
            _forest = gameObject.AddComponent<ForestSound>();
            _forest.Initialise(sounds, Land, view.transform);
            _body = _player.gameObject.AddComponent<BodySound>();
            _body.Initialise(sounds, Land, _player, _person);
            if (_tale != null && AtTheHunt) AddRock();
            if (_tale != null && houses == null) AddTale(null);
            else if (houses != null) AddVillage(houses);
            else if (Mode == GameMode.Hunt) AddHunt();
            else AddKakar();
            SetLevel(FirstLevel());
            _map = new GameObject("Map").AddComponent<MapView>();
            _map.Initialise(sheet, middle, MapHalf, MapPlaces(), _player.transform, view.transform);
            _map.Goal = () => StoryHud != null ? StoryHud.Goal : null;
            BeginStory();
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

        // ---------------------------------------------------------------- menu, saving, settings

        /// <summary>Opens the saved mission; used with First by the automatic check.</summary>
        public static bool GoOn { get; set; }
        public MainMenu Menu { get; private set; }
        public MapView Map => _map;
        public PauseMenu Pause => _pause;
        public PlayerMotor Motor => _player;
        public GorgeHud Hud => _hud;

        private MenuOffer Offer()
        {
            var offer = new MenuOffer { Walk = () => Mode = GameMode.Walk, Roam = () => Mode = GameMode.Roam };
            if (SaveGame.CanContinue)
            {
                Missions.Mission open = Missions.Of((GameMode)SaveGame.Now.mission);
                offer.ContinueNote = $"{open.Title}\n{SaveGame.Now.when}";
                offer.Continue = () => { _goOn = true; Choose(open, SaveGame.Now.part); };
            }
            offer.Chapters = Array.ConvertAll(Missions.All, m => new MenuOffer.Chapter
            {
                Title = $"{m.Number}.  {m.Title}",
                Note = m.Mode == GameMode.Menu ? "not built yet" : Array.IndexOf(SaveGame.Now.finished, m.Number) >= 0 ? "finished" : "play",
                Start = m.Mode == GameMode.Menu ? (Action)null : () => Choose(m)
            });
            return offer;
        }

        private void Choose(Missions.Mission m, int part = 0)
        {
            Telling = m.Number;
            TellingPart = part;
            Mode = m.Mode;
        }

        private void BeginStory()
        {
            if (Mode == GameMode.Walk) return;
            SaveData d = SaveGame.Now;
            if (Story != null)
            {
                int step = _goOn && d.told == Telling && d.part == TellingPart ? d.step : 0;
                (Vector3 place, float yaw) = Story.Place(step);
                _player.PutAt(place, yaw);
                _follow.Follow(_player.transform, yaw);
                Story.Restore(step);
                Story.Changed += Save;
                d.mission = (int)Mode;
                Save();
                return;
            }
            if (Roam != null)
            {
                Roam.Restore(d);
                Roam.Changed += Save;
                return;
            }
            if (_goOn)
            {
                if (Doors != null)
                {
                    _player.PutAt(new Vector3(d.x, VillagePlan.Floor(Land, d.x, d.z) + 0.1f, d.z), d.yaw);
                    _follow.Follow(_player.transform, d.yaw);
                    Doors.Restore(d);
                }
                else Hunt.Restore(d);
            }
            d.mission = (int)Mode;
            if (Doors != null) { Doors.Course.Changed += _ => Save(); Doors.Moment += Save; }
            else Hunt.Course.Changed += _ => Save();
            Save();
        }

        /// <summary>Writes where the player is. A mission that is over is not opened again.</summary>
        public void Save()
        {
            SaveData d = SaveGame.Now;
            if (Roam != null) { Roam.Store(d); SaveGame.Write(); return; }
            if (Story != null)
            {
                if (Story.Over || Story.Failed || d.mission != (int)Mode) return;
                d.told = Telling;
                d.part = TellingPart;
                d.step = Story.Step;
                SaveGame.Write();
                return;
            }
            if (Doors != null && Doors.Failed || Hunt != null && Hunt.Failed) return; // the last good moment is kept
            if (Mode == GameMode.Walk || d.mission != (int)Mode || _player == null) return;
            d.yaw = _follow.Yaw;
            if (Doors != null) Doors.Store(d);
            else if (Hunt != null) Hunt.Store(d);
            SaveGame.Write();
        }

        private void ApplySettings()
        {
            AudioListener.volume = GameSettings.Sound;
            if (_field != null && _hud != null) SetLevel(FirstLevel());
        }

        private void OnDestroy() => GameSettings.Changed -= ApplySettings;

        private void OnApplicationPause(bool paused)
        {
            if (!paused || !Ready) return;
            Save();
            Stop();
        }

        private void Stop()
        {
            _hud.Release();
            if (!_map.LargeOpen) _pause.Show(true);
        }

        private IEnumerable<MapView.Place> MapPlaces()
        {
            MapView.Place At(string name, Vector2 p) => new MapView.Place { Name = name, At = p };
            MapView.Place In(string name, float u, float v) => At(name, VillagePlan.World(u, v));
            if (InPali)
            {
                MapView.Place Sign(string name, string icon, Vector2 local) => new MapView.Place { Name = name, Icon = icon, At = VillagePlan.World(local) };
                MapView.Place Who(string name, string icon, Func<Villager> who) => new MapView.Place { Name = name, Icon = icon, InKey = true, Where = () =>
                {
                    Villager v = who();
                    return v != null && v.Alive && v.gameObject.activeSelf ? new Vector2(v.transform.position.x, v.transform.position.z) : (Vector2?)null;
                } };
                var places = new List<MapView.Place>
                {
                    In("Pali, lower houses", 30f, 13f), In("Upper houses", 27f, 39f), In("Wheat fields", 18f, -25f), In("Forest edge", 20f, -50f),
                    Sign("Spring", "drink", VillagePlan.SpringPlace), new MapView.Place { Name = "Fire in the yard", Icon = "light", InKey = true, At = VillagePlan.World(VillagePlan.Hearth) }, Who("Headman", "talk", () => Life.Headman)
                };
                if (Roam == null) places.Add(In("Path from Dhunaghat", -75f, -1f));
                else
                {
                    places.Add(Who("Store", "store", () => Life.Storeman));
                    places.Add(Sign("Runner", "post", Roaming.RunnerPlace));
                    places.Add(Sign("Barking deer", "deer", new Vector2(34f, -72f)));
                    places.Add(Sign("Barking deer", "deer", new Vector2(-58f, 58f)));
                    places.Add(Sign("Ghooral grass", "deer", new Vector2(95f, 16f)));
                    places.Add(Sign("Ghooral grass", "deer", new Vector2(-96f, -40f)));
                }
                return places;
            }
            if (_tale != null && AtTheHunt) return new[] { At("The rock", LastHunt.RockPlace) };
            if (InTheValley) return new[] { At("The pine", Valley.Pine), At("Grass slope", Valley.Grass) };
            if (Mode == GameMode.Hunt) return new[] { At("Short grass by the stream", LastHunt.Cover), At("Your place above", LastHunt.StartPlace), At("The Tahsildar", LastHunt.ShotgunPlace), At("The rock", LastHunt.RockPlace) };
            Vector3 a = Land.Trail[Land.Trail.Count / 2], b = Land.Trail[Mathf.Min(Land.Trail.Count - 1, Land.Trail.Count / 2 + 90)];
            return new[] { At("Forest path", new Vector2(a.x, a.z)), At("The path goes on", new Vector2(b.x, b.z)) };
        }

        // ---------------------------------------------------------------- trees and doors

        private int _door = -1;

        private void OfferPlace()
        {
            bool black = StoryHud != null && StoryHud.Black;
            _door = Life != null && !black && !_player.Aiming && _player.Tree == null ? Life.DoorAt(VillagePlan.Local(_player.Position)) : -1;
            string icon = black || _player.Aiming ? null : _player.Tree != null ? _player.GoingDown ? null : "down" : _door >= 0 ? "door" : _player.TreeInReach != null ? "climb" : null;
            _hud.OfferPlace(icon);
            _hud.OnTree(_player.Tree != null);
            if (_player.AtTheEnd) _hud.Notice("The story does not go that way.");
        }

        /// <summary>The round button for trees and doors.</summary>
        public void UsePlace()
        {
            if (_player.Tree != null) { _player.GoingDown = true; return; }
            if (_door >= 0) { if (Doors != null) Doors.Knock(_door); else Life.Knock(_door); return; }
            if (_player.TreeInReach == null) return;
            if (_input.CrouchOn) _input.ToggleCrouch();
            _player.TakeHold();
        }

        /// <summary>A body that others walk against. It is moved by its own script, not by the physics.</summary>
        private static void Solid(GameObject animal, float radius, float height, float length)
        {
            var body = animal.AddComponent<CapsuleCollider>();
            body.direction = 2;
            body.radius = radius;
            body.height = length;
            body.center = Vector3.up * height;
            animal.AddComponent<Rigidbody>().isKinematic = true;
            Obstacles.Movers.Add(animal.transform);
        }

        /// <summary>The player's choice, or by the memory of the phone: little memory starts on Low.</summary>
        private int FirstLevel()
        {
            if (GameSettings.Quality >= 0) return GameSettings.Quality;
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
            if (Life != null) Life.SetLevel(_level);
            if (Herd != null) Herd.SetLevel(_level);
            _bodyFull.enabled = _level > 0;
            _bodyLow.enabled = _level == 0;
            if (Folk != null) Folk.SetLevel(_level);
            if (Kakar != null)
            {
                _kakarFull.enabled = _level > 0;
                _kakarLow.enabled = _level == 0;
            }
        }

        private void AddTigress()
        {
            GameObject animal = Instantiate(tigressModel);
            animal.name = "Tigress";
            Tigress = animal.transform;
            Solid(animal, 0.26f, 0.55f, 1.7f);
            var body = animal.GetComponentInChildren<SkinnedMeshRenderer>();
            _coat = animal.AddComponent<FurCoat>();
            _coat.Initialise(body, skin, face, fur);
            var moves = animal.AddComponent<TigressMoves>();
            moves.Initialise(tigressMoves, Land.Height);
            moves.Speed = 0.85f;
            if (_tale != null)
            {
                Vector2 lies = TigressLies;
                animal.transform.SetPositionAndRotation(Land.Point(lies.x, lies.y), Quaternion.Euler(0f, 70f, 0f));
                moves.Play(TigressMove.Dead);
                return;
            }
            if (Mode == GameMode.Hunt)
            {
                animal.AddComponent<HuntedTigress>().Initialise(Land, moves, tigressMoves[(int)TigressMove.Stand]);
                return;
            }
            animal.AddComponent<TrailWalker>().Initialise(Land, Land.Trail, 0.85f, Land.Trail.Count * 0.5f + 16f);
        }

        public static readonly Vector2 TigressLies = new Vector2(93.5f, -141f);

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
            Solid(animal, 0.14f, 0.45f, 0.8f);
            Kakar = animal.AddComponent<KakarBrain>();
            Kakar.Initialise(kakarConfig, Land, FeedingPlace(Land.Trail.Count / 2 + 62), Wind, _player.transform);
            Kakar.Fears(_player, 1f);
            if (Tigress != null) Kakar.Fears(Tigress.GetComponent<TrailWalker>(), kakarConfig.tigressFear);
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
            life.Initialise(Land, people, village, houses, wheat, _player.transform, view.transform, Mode == GameMode.Roam);
            Herd = gameObject.AddComponent<VillageHerd>();
            Herd.Initialise(Land, animals, life, _player.transform, view.transform, village.doorLeaf.materials[0]);
            if (Mode == GameMode.Roam)
            {
                Roam = gameObject.AddComponent<Roaming>();
                Roam.Initialise(Land, view, _player, _input, gunman, life, _forest, people, animals, village.doorLeaf.materials[0]);
                AddWild();
                return;
            }
            if (_tale != null) { AddTale(gunman, life); return; }
            Doors = gameObject.AddComponent<ClosedDoors>();
            Doors.Initialise(Land, view, _player, gunman, life, _forest);
        }

        private static readonly (string kind, float u, float v)[] FeedingPlaces = { ("Kakar", 34f, -72f), ("Kakar", -58f, 58f), ("Ghooral", 92f, 20f), ("Ghooral", 98f, 12f), ("Ghooral", -96f, -40f) };

        /// <summary>One of the told missions.</summary>
        private void AddTale(VillageLife life)
        {
            var gunman = _player.gameObject.AddComponent<Gunman>();
            gunman.Initialise(_person.transform, view, _follow, _player, sounds, _fear, Weapon(rifleModel, "Rifle"), Weapon(shotgunModel, "Shotgun"), smoke);
            if (!AtTheHunt && !InTheValley) AddKakar();
            AddTale(gunman, life);
        }

        private void AddTale(Gunman gunman, VillageLife life)
        {
            Story = gameObject.AddComponent<Teller>();
            Story.Initialise(_tale, Land, view, _player, _input, gunman, life, _forest, _fear, sounds, people);
            Story.AddSigns(_field, signFlat, signSolid);
            if (_tale.Martini) Story.GiveMartini(Weapon(martiniModel, "Martini-Henry"));
            for (int i = 0; i < _tale.Ghooral; i++)
            {
                KakarBrain animal = AddWild("Ghooral", Valley.Feeding(i), Valley.Middle, 0.0015f); // seen from 200 yards
                animal.ShortFlight = 14f;
                Story.AddGame(animal);
            }
        }

        /// <summary>Moonlight, made from the light of the day: weak and blue. A first form (SPEC-28).</summary>
        private static void MakeNight()
        {
            Color dark = new Color(0.035f, 0.05f, 0.085f);
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.13f, 0.20f);
            RenderSettings.ambientEquatorColor = new Color(0.06f, 0.08f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.025f, 0.035f);
            RenderSettings.fogColor = dark;
            if (RenderSettings.sun != null)
            {
                RenderSettings.sun.color = new Color(0.55f, 0.68f, 1f);
                RenderSettings.sun.intensity = 0.32f;
            }
            var sky = new Material(RenderSettings.skybox);
            sky.SetColor("_Top", new Color(0.01f, 0.018f, 0.045f));
            sky.SetColor("_Middle", dark);
            RenderSettings.skybox = sky;
        }

        /// <summary>Barking deer and ghooral round the village (R-26.08).</summary>
        private void AddWild()
        {
            foreach ((string kind, float u, float v) in FeedingPlaces) Roam.AddWild(AddWild(kind, VillagePlan.World(u, v), VillagePlan.Middle, 0.008f));
        }

        private KakarBrain AddWild(string kind, Vector2 at, Vector2 middle, float smallest)
        {
            {
                bool deer = kind == "Kakar";
                AnimalKind k = animals.Find(kind);
                GameObject animal = Instantiate(deer ? kakarModel : k.model);
                animal.name = kind;
                if (!deer) animal.transform.localScale *= k.size;
                SkinnedMeshRenderer full = null, low = null;
                foreach (SkinnedMeshRenderer body in animal.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    body.sharedMaterial = deer ? kakar : k.coats[0];
                    if (body.name.EndsWith("Low")) low = body; else full = body;
                }
                animal.AddComponent<LODGroup>().SetLODs(new[] { new LOD(0.2f, new Renderer[] { full }), new LOD(smallest, new Renderer[] { low }) });
                AnimationClip[] clips = deer ? kakarMoves : new[] { k.moves[1], k.moves[0], k.moves[0], k.moves[0], k.moves[2], k.moves[3], k.moves[4] };
                clips[1].SampleAnimation(animal, 0f);
                var life = animal.AddComponent<Quarry>();
                life.Initialise(kind, BodyMarks.FourLegged(animal.transform), deer ? 0.55f : 0.66f, false);
                Solid(animal, 0.14f, 0.45f, 0.8f);
                var brain = animal.AddComponent<KakarBrain>();
                brain.Initialise(kakarConfig, Land, Land.Point(at.x, at.y), Wind, _player.transform, middle);
                brain.Fears(_player, 1f);
                brain.MayBeShot(life);
                animal.AddComponent<KakarMoves>().Initialise(brain, clips, Land.Height);
                if (deer) animal.AddComponent<KakarVoice>().Initialise(brain, view.transform);
                return brain;
            }
        }

        private GameObject Weapon(GameObject model, string name)
        {
            // The imported model carries its own turn, so it needs a parent that can be aimed.
            var gun = new GameObject(name);
            Instantiate(model, gun.transform, false);
            gun.GetComponentInChildren<MeshRenderer>().sharedMaterials = new[] { wood, steel, bright };
            return gun;
        }

        /// <summary>The rock of the last stand. Gives back the place on its top.</summary>
        private Vector3 AddRock()
        {
            Vector2 at = LastHunt.RockPlace;
            var rock = new GameObject("The last rock", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            rock.GetComponent<MeshFilter>().sharedMesh = rock.GetComponent<MeshCollider>().sharedMesh = boulderMesh;
            rock.GetComponent<MeshRenderer>().sharedMaterial = boulder;
            Vector3 size = boulderMesh.bounds.size;
            rock.transform.localScale = new Vector3(6.2f / size.x, 4.6f / size.y, 5.2f / size.z); // 12 to 14 feet stand above the ground
            rock.transform.position = Land.Point(at.x, at.y) - Vector3.up * (0.7f + boulderMesh.bounds.min.y * rock.transform.localScale.y);
            Obstacles.Add(at, 2.7f);
            Physics.SyncTransforms();
            return Physics.Raycast(Land.Point(at.x, at.y) + Vector3.up * 12f, Vector3.down, out RaycastHit top, 14f) ? top.point : Land.Point(at.x, at.y);
        }

        private void AddHunt()
        {
            Vector3 ledge = AddRock();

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
            if (AtTheHunt)
            {
                start = Land.Point(LastHunt.StartPlace.x, LastHunt.StartPlace.y);
                ahead = Land.Point(LastHunt.Cover.x, LastHunt.Cover.y);
            }
            if (InPali)
            {
                Vector2 a = VillagePlan.World(Mode == GameMode.Roam ? new Vector2(-9f, 0f) : VillagePlan.StartPlace), b = VillagePlan.World(VillagePlan.Hearth);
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
            _person.Initialise(_player, corbettMoves, InPali ? (x, z) => VillagePlan.Floor(Land, x, z) : Land.Height);
            _follow = view.gameObject.AddComponent<FollowCamera>();
            _follow.Follow(player.transform, Quaternion.LookRotation(ahead - start).eulerAngles.y);
            _input = player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerController>().Initialise(_input, _player, _follow);

            _hud = new GameObject("UI").AddComponent<GorgeHud>();
            _hud.Initialise(_input);
            _pause = PauseMenu.Create(() => { Save(); BackToMenu(); });
            _hud.PauseAsked += Stop;
            _hud.PlaceTapped += UsePlace;
            _hud.MoreNumbers = () => $"heart {_fear.BeatsPerMinute:0}  plants {PlantsDrawn}  " + (Kakar != null ? $"kakar {Kakar.State} {Kakar.Senses.Fear:0.0}" : "");
        }

        private void Update()
        {
            if (_fear == null || !Ready) return;
            OfferPlace();
            float distance = Tigress != null ? Vector3.Distance(Tigress.position, _player.Position) : 999f;
            float pressure = Story != null ? Story.Pressure : Roam != null ? Roam.Pressure : Doors != null ? Doors.Pressure : Hunt != null ? Hunt.Pressure : Mathf.InverseLerp(45f, 6f, distance);
            if (Hunt == null && Doors == null && Roam == null && Story == null) _forest.Danger = distance < 30f ? 1f : 0f;
            _body.Fear = _fear.Fear;
            int beats = _fear.Tick(Time.deltaTime, pressure, _player.CurrentSpeed < 0.2f);
            if (beats <= 0) return;
            _heart.Beat(_fear.HeartVolume);
            if (Hunt != null) Hunt.Gun.Beat();
            if (Doors != null) Doors.Gun.Beat();
            if (Roam != null) Roam.Gun.Beat();
            if (Story != null) Story.Gun.Beat();
        }
    }
}
