using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Fear;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Sound;
using Kaalvan.Gameplay.Village;
using Kaalvan.UI;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>Plays the mission "Closed Doors" (SPEC-23): a village behind locked doors, a fire, two stories and a guarded harvest.</summary>
    public sealed class ClosedDoors : MonoBehaviour
    {
        private const float ActWithin = 3f;

        private static readonly string[] HeadmanSays =
        {
            "Headman: You came. Five days we have not opened these doors.",
            "Headman: She walks on this road at night. We hear her, and nobody sleeps.",
            "Headman: There is little flour left. The wheat is ripe, but who will go out to cut it?"
        };
        private static readonly string[] WomanSays =
        {
            "Woman: We were cutting oak leaves above the ravine, all of us together.",
            "Woman: She was climbing down from the tree. The tigress stood up below and took her by the foot.",
            "Woman: The men went after them. She roared, and they came back. That is all."
        };

        private Land _land;
        private Camera _view;
        private PlayerMotor _player;
        private Gunman _gun;
        private VillageLife _life;

        private ForestSound _forest;
        private HuntHud _hud;

        private AudioSource _bark;
        private float _stepTime, _nextLine, _barkIn = 1e9f, _lookedFor;
        private string[] _speech;
        private int _line;
        private bool _speechOfHeadman, _warned, _over, _tooFarSaid;
        private Vector2 _at;

        public VillageCourse Course { get; } = new VillageCourse();
        public HuntHud Hud => _hud;
        public VillageLife Life => _life;
        public Gunman Gun => _gun;
        private VillageTalk _talk;
        public VillageTalk Talk => _talk;
        /// <summary>How much danger the player feels now, 0 to 1.</summary>
        public float Pressure { get; private set; }

        public void Initialise(Land land, Camera view, PlayerMotor player, Gunman gun, VillageLife life, ForestSound forest)
        {
            _land = land; _view = view; _player = player; _gun = gun; _life = life; _forest = forest;
            _hud = new GameObject("Village UI").AddComponent<HuntHud>();
            _hud.Initialise();
            _hud.AimTapped += () => _gun.SetAim(!_gun.Aiming);
            _hud.FireTapped += _gun.Fire;
            _hud.LoadTapped += _gun.Load;
            _hud.StoryTapped += Next;
            _hud.ActTapped += Act;
            _gun.Fired += Shot;
            _talk = gameObject.AddComponent<VillageTalk>();
            _talk.Initialise(life, player.transform, _hud, false);
            _bark = new GameObject("Kakar far away").AddComponent<AudioSource>();
            _bark.clip = KakarVoice.Make();
            _bark.spatialBlend = 1f;
            _bark.minDistance = 12f;
            _bark.maxDistance = 400f;
            Vector2 below = VillagePlan.World(VillagePlan.ForestEdge + new Vector2(6f, -22f));
            _bark.transform.position = land.Point(below.x, below.y) + Vector3.up;
            Course.Changed += OnStep;
            Course.LeftAlone += () =>
            {
                _life.Mood.Feel(MoodCause.LeftAlone);
                _life.StopReaping();
                _hud.Say("They saw you go, and ran.", 5f);
            };
            _hud.Curtain(true, 0.01f, "Pali, Kumaon, 1907\n\nFive days ago the man-eater killed a woman of this village.\nSince then about fifty people have lived behind locked doors.\n\nYou have walked here from the last road.", true);
        }

        private void Next()
        {
            if (_over) { GorgeBootstrap.StartMission(4); return; }
            if (Failed) { GorgeBootstrap.Repeat(GameMode.Village); return; }
            _hud.Curtain(false, 1.6f);
            _hud.Task("Go to the houses");
        }

        // ---------------------------------------------------------------- saving and houses

        /// <summary>Something happened that is worth keeping.</summary>
        public event System.Action Moment;

        public void Store(SaveData d)
        {
            d.step = (int)Course.Step;
            d.fields = Course.FieldsCut;
            d.headman = Course.HeardHeadman;
            d.woman = Course.HeardWoman;
            d.fear = _life.Mood.Fear;
            d.cartridges = _gun.Magazine.Total;
            Vector3 p = _player.StandPlace;
            d.x = p.x;
            d.z = p.z;
        }

        public void Restore(SaveData d)
        {
            var step = (VillageStep)d.step;
            _gun.Restart(d.cartridges);
            for (int i = 0; i < d.fields && i < VillagePlan.Fields; i++) _life.Wheat.Finish(i);
            if (step > VillageStep.Fire) _life.Fire.Light();
            if (step > VillageStep.Doors) _life.Called = 2;
            _life.Mood.Set(d.fear);
            _hud.Curtain(false, 1.6f);
            _hud.Task("Go to the houses");
            Course.Restore(step, d.fields, d.headman, d.woman);
        }

        /// <summary>Asks at a door. In the first days nobody opens.</summary>
        public void Knock(int house)
        {
            if (_life.Knock(house)) _hud.Say("The bar is lifted. \"Come in, Sahib.\"", 4f);
            else _hud.Say("Somebody breathes behind the door. Nobody opens.", 4f);
        }

        // ---------------------------------------------------------------- steps

        private void OnStep(VillageStep step)
        {
            _stepTime = 0f;
            _speech = null;
            switch (step)
            {
                case VillageStep.Fire:
                    _hud.Task("Light the fire in the yard");
                    _hud.Say("No dog, no child, no voice. Behind the doors somebody is breathing.", 6f);
                    break;
                case VillageStep.Doors:
                    _hud.Task("Stay by the fire and wait");
                    break;
                case VillageStep.Listening:
                    _hud.Task("Listen to the headman and to the woman at the door");
                    break;
                case VillageStep.Harvest:
                    if (Course.FieldsCut == 0) _hud.Say("Headman: If you stand there with the gun, they will cut. If you go, it rots.", 7f);
                    _tooFarSaid = false;
                    break;
                case VillageStep.Alarm:
                    _life.Mood.Feel(MoodCause.Alarm);
                    _life.Gather(new Vector2(3f, VillagePlan.FieldMiddle(Course.Field - 1)));
                    _hud.Task("Something moves below. Look from the forest edge");
                    _hud.Say("A barking deer. It has seen something.", 5f);
                    _barkIn = 0.1f;
                    _lookedFor = 0f;
                    break;
                case VillageStep.Evening:
                    _life.StopReaping();
                    _life.Mood.Set(Mathf.Min(_life.Mood.Fear, 30f));
                    _hud.Task("Go back to the fire");
                    _hud.Say("Five fields in one day. Somebody laughs, and stops, and laughs again.", 7f);
                    break;
                case VillageStep.End:
                    _over = true;
                    _gun.SetAim(false);
                    SaveGame.Close(3);
                    _hud.Curtain(true, 2.5f, "That night the people of Pali eat fresh bread.\nThe doors are barred again at dark, but nobody whispers any more.\n\nThe tigress is still alive.\nTomorrow you will ask them to show you where she went.", true);
                    break;
            }
        }

        /// <summary>What the round button does here, or null. Whoever has no part in the story still has a word for him.</summary>
        private string Offer() => OfferOfTheStory() ?? (_speech == null && !_gun.Aiming && !_hud.Black && _talk.Near() != null ? "CHAT" : null);

        private string OfferOfTheStory()
        {
            if (_speech != null || _gun.Aiming || _hud.Black) return null;
            switch (Course.Step)
            {
                case VillageStep.Fire: return Vector2.Distance(_at, VillagePlan.Hearth) < ActWithin ? "LIGHT" : null;
                case VillageStep.Listening:
                    if (!Course.HeardHeadman && Near(_life.Headman)) return "TALK";
                    return !Course.HeardWoman && Near(_life.Witness) ? "TALK" : null;
                case VillageStep.Evening: return Near(_life.Headman) ? "TALK" : null;
                default: return null;
            }
        }

        private bool Near(Villager v) => v.gameObject.activeSelf && v.Arrived && Vector3.Distance(v.transform.position, _player.Position) < ActWithin;

        public void Act()
        {
            switch (Offer())
            {
                case "CHAT": _talk.Speak(_talk.Near()); break;
                case "LIGHT":
                    _life.Fire.Light();
                    _life.Mood.Feel(MoodCause.FireLit);
                    Course.Lit();
                    break;
                case "TALK" when Course.Step == VillageStep.Evening:
                    _life.Headman.Play(PersonMove.Greet);
                    Course.SaidGoodbye();
                    break;
                case "TALK":
                    _speechOfHeadman = !Course.HeardHeadman && Near(_life.Headman);
                    _speech = _speechOfHeadman ? HeadmanSays : WomanSays;
                    _line = 0;
                    _nextLine = 0f;
                    (_speechOfHeadman ? _life.Headman : _life.Witness).Play(PersonMove.Talk);
                    break;
            }
        }

        private void Shot(Ray line)
        {
            Strike s = Targets.Shoot(line, _player.transform, 400f);
            LastStrike = s;
            _life.Mood.Feel(MoodCause.Shot);
            _talk.Tell(s.Who == null ? News.Shot : News.DeadAnimal);
            _life.Flee();
            Course.Frighten();
            _speech = null;
            if (s.Who == null) { _hud.Say("The shot rolls through the valley. Every door slams.", 5f); return; }
            if (s.Who.IsPerson) { Fail(s); return; }
            _life.Mood.Feel(MoodCause.AnimalShot);
            _hud.Say(s.Effect == Effect.Wounded ? "The animal is hit and runs. A family lives from it." : "You have shot an animal of the village. A family lived from it.", 6f);
        }

        public Strike LastStrike { get; private set; }
        /// <summary>He has shot a person. The story ends here and goes on from the last saved step (R-25.20).</summary>
        public bool Failed { get; private set; }
        private float _failedFor;

        private void Fail(Strike s)
        {
            Failed = true;
            _gun.SetAim(false);
            _life.Mood.Set(95f);
            _hud.Task("");
            _hud.OfferAct(null);
            _hud.Say(s.Effect == Effect.Falls ? "He has shot one of us!" : "He shoots at us! Inside, inside!", 4f);
        }

        private void AfterTheShot(float dt)
        {
            float before = _failedFor;
            _failedFor += dt;
            _hud.ShowGun(false, false, false, "");
            _hud.Mark(_view, null);
            Pressure = 0.9f;
            if (before < 4.5f && _failedFor >= 4.5f)
                _hud.Curtain(true, 1.5f, "You have shot a person who had asked you for help.\n\nNo door in Pali will open for you again.\nJim Corbett never did this, and the story cannot go on from here.\n\nYou go back to the last saved moment.", true);
        }

        // ---------------------------------------------------------------- every frame

        private void Update()
        {
            if (_hud == null || _over) return;
            float dt = Time.deltaTime;
            _at = VillagePlan.Local(_player.Position);
            _stepTime += dt;
            _talk.Quiet = _speech != null || _hud.Black || Failed || Course.Step == VillageStep.Alarm;
            if (Failed) { AfterTheShot(dt); return; }
            _hud.ShowGun(_gun.Aiming, _gun.Aiming, _gun.Magazine.CanLoad && !_gun.Loading, $"{_gun.Magazine.Loaded} in the rifle, {_gun.Magazine.Pocket} in the pocket");
            _hud.OfferAct(Offer());
            _barkIn -= dt;
            if (_barkIn < 0f) { _bark.Play(); _barkIn = Course.Step == VillageStep.Alarm ? 3.5f : 1e9f; }
            Speak(dt);
            Vector3? mark = null;
            float pressure = 0.12f;
            switch (Course.Step)
            {
                case VillageStep.Arrival:
                    pressure = 0.35f;
                    mark = Above(VillagePlan.Hearth, 1.2f);
                    if (VillagePlan.Lower.Area.Contains(_at)) Course.InTheYard();
                    break;
                case VillageStep.Fire:
                    pressure = 0.35f;
                    mark = Above(VillagePlan.Hearth, 0.9f);
                    break;
                case VillageStep.Doors:
                    WaitForDoors();
                    break;
                case VillageStep.Listening:
                    if (_speech == null) mark = (Course.HeardHeadman ? _life.Witness : _life.Headman).transform.position + Vector3.up * 2.1f;
                    break;
                case VillageStep.Harvest:
                    mark = Harvest(dt);
                    break;
                case VillageStep.Alarm:
                    pressure = 0.55f;
                    mark = Above(VillagePlan.ForestEdge, 1.2f);
                    LookBelow(dt);
                    break;
                case VillageStep.Evening:
                    mark = _life.Headman.gameObject.activeSelf ? _life.Headman.transform.position + Vector3.up * 2.1f : Above(VillagePlan.Hearth, 1f);
                    break;
            }
            Pressure = pressure;
            _forest.Danger = Course.Step == VillageStep.Alarm || Course.Step < VillageStep.Listening ? 1f : 0f;
            _hud.Mark(_view, mark);
        }

        private Vector3 Above(Vector2 p, float up)
        {
            Vector2 w = VillagePlan.World(p);
            return _land.Point(w.x, w.y) + Vector3.up * up;
        }

        /// <summary>They come out one by one, but only while he stays by the fire.</summary>
        private void WaitForDoors()
        {
            if (Vector2.Distance(_at, VillagePlan.Hearth) > 9f)
            {
                _stepTime = Mathf.Min(_stepTime, 3f);
                if (!_warned) { _warned = true; _hud.Say("They will not come out to an empty yard.", 4f); }
                return;
            }
            if (_life.Called == 0 && _stepTime > 5f)
            {
                _life.Called = 1;
                _hud.Say("A bar is lifted. One door moves.", 5f);
            }
            if (_life.Called == 1 && _stepTime > 13f && _life.Headman.Arrived)
            {
                _life.Called = 2;
                _life.Mood.Feel(MoodCause.HeadmanCame);
            }
            if (_life.Called == 2 && _stepTime > 17f && _life.Witness.gameObject.activeSelf && _life.Witness.Arrived) Course.PeopleCameOut();
        }

        private void Speak(float dt)
        {
            if (_speech == null) return;
            Villager who = _speechOfHeadman ? _life.Headman : _life.Witness;
            if (Vector3.Distance(who.transform.position, _player.Position) > 5.5f) { _speech = null; who.Play(PersonMove.Idle); return; }
            _nextLine -= dt;
            if (_nextLine > 0f) return;
            if (_line < _speech.Length)
            {
                string line = _speech[_line++];
                _nextLine = 2.2f + line.Length * 0.045f;
                _hud.Say(line, _nextLine + 0.4f);
                return;
            }
            _speech = null;
            who.Play(PersonMove.Idle);
            _life.Mood.Feel(MoodCause.Listened);
            Course.Heard(_speechOfHeadman);
            Moment?.Invoke();
        }

        private Vector3? Harvest(float dt)
        {
            int field = Course.Field;
            float middle = (VillagePlan.WheatFrom + VillagePlan.WheatTo) / 2f;
            // Near to the field, not only to its middle: he may stand at any side of it.
            float distance = Mathf.Max(0f, Mathf.Abs(_at.x - middle) - 10f) + Mathf.Abs(_at.y - VillagePlan.FieldMiddle(field));
            Course.Guard(dt, distance);
            _hud.Task($"Guard the reapers: {Course.FieldsCut} of {VillagePlan.Fields} fields" + (Course.Working ? "" : ". Stand by the marked field"));
            if (Course.Working && !_life.Reaping) _life.Reap(field);
            if (Course.Working && distance > VillageCourse.GuardNear * 0.8f && !_tooFarSaid) { _tooFarSaid = true; _hud.Say("They look round for you. Do not go further.", 4f); }
            if (_life.FieldDone)
            {
                _life.Wheat.Finish(field);
                _life.Mood.Feel(MoodCause.FieldCut);
                _life.Reap(Mathf.Min(field + 1, VillagePlan.Fields - 1));
                Course.CutField();
                Moment?.Invoke();
            }
            return Course.Working ? (Vector3?)null : Above(new Vector2(middle, VillagePlan.FieldMiddle(Course.Field)), 1.6f);
        }

        private void LookBelow(float dt)
        {
            Vector3 way = _bark.transform.position - _view.transform.position;
            bool looks = Vector2.Distance(_at, VillagePlan.ForestEdge) < 9f && Vector3.Angle(way, _view.transform.forward) < 32f;
            if (looks) _lookedFor += dt;
            if (_lookedFor < 3.5f) return;
            _hud.Say("Only a deer, and the wind going up. She is not here. Not now.", 5f);
            _barkIn = 1e9f;
            _life.Mood.Feel(MoodCause.AllClear);
            Course.LookedAtTheForest();
        }
    }
}
