using System;
using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Sound;
using Kaalvan.Gameplay.Village;
using Kaalvan.Gameplay.World;
using Kaalvan.UI;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>Free roaming in Pali (SPEC-26): work for the village, a little money, a store, and the forest. Fiction.</summary>
    public sealed class Roaming : MonoBehaviour
    {
        private const float ActWithin = 3f;
        public static readonly Vector2 RunnerPlace = new Vector2(-84f, 0.4f);
        private static readonly Vector2[] GoatPlaces = { new Vector2(-28f, -66f), new Vector2(26f, -68f), new Vector2(74f, -30f), new Vector2(-20f, 62f), new Vector2(40f, 66f) };

        private Land _land;
        private Camera _view;
        private PlayerMotor _player;
        private Gunman _gun;
        private VillageLife _life;
        private ForestSound _forest;
        private HuntHud _hud;
        private ChoicePage _page;
        private PeopleSet _people;
        private AnimalSet _animals;
        private Magazine _rifle, _shotgun;
        private Villager _runner;
        private Beast _goat;
        private readonly VillageCourse _guard = new VillageCourse();
        private readonly List<KakarBrain> _wild = new List<KakarBrain>();
        private readonly HashSet<ITarget> _paidFor = new HashSet<ITarget>();
        private int _field, _goatAt;
        private bool _hasPost, _fainted;
        private VillageTalk _talk;
        private NeedsBars _bars;
        private PlayerInputReader _input;
        private Material _wood;
        private Roast _roast;
        private float _kneel = -1f, _dark = -1f;
        private Vector3 _kneltAt;
        private Action _whenDone, _inTheDark;
        private float _failedFor = -1f, _tasks;
        private Vector2 _at;

        public Purse Purse { get; private set; }
        public Needs Needs { get; private set; }
        public VillageTalk Talk => _talk;
        public Roast Roasting => _roast;
        public Work Job { get; private set; }
        public HuntHud Hud => _hud;
        public ChoicePage Page => _page;
        public Gunman Gun => _gun;
        public VillageLife Life => _life;
        public Beast LostGoat => _goat;
        public Villager Runner => _runner;
        public IReadOnlyList<KakarBrain> Wild => _wild;
        public Strike LastStrike { get; private set; }
        public float Pressure { get; private set; }
        /// <summary>Money, guns or work have changed.</summary>
        public event Action Changed;

        public void Initialise(Land land, Camera view, PlayerMotor player, PlayerInputReader input, Gunman gun, VillageLife life, ForestSound forest, PeopleSet people, AnimalSet animals, Material wood)
        {
            _land = land; _view = view; _player = player; _gun = gun; _life = life; _forest = forest; _people = people; _animals = animals; _input = input; _wood = wood;
            _hud = new GameObject("Roaming UI").AddComponent<HuntHud>();
            _hud.Initialise();
            _hud.AimTapped += () => _gun.SetAim(!_gun.Aiming);
            _hud.FireTapped += _gun.Fire;
            _hud.LoadTapped += _gun.Load;
            _hud.StoryTapped += Next;
            _hud.ActTapped += Act;
            _hud.SwapTapped += Swap;
            _page = ChoicePage.Create();
            _bars = NeedsBars.Create();
            _bars.BagTapped += OpenBag;
            _talk = gameObject.AddComponent<VillageTalk>();
            _talk.Initialise(life, player.transform, _hud, true);
            _gun.Fired += Shot;
            _guard.LeftAlone += () => { _life.StopReaping(); _hud.Say("They saw you go, and ran home.", 5f); };
            _life.Mood.Set(12f);
            _life.Fire.Light();
        }

        public void Restore(SaveData d)
        {
            Purse = d.roamed ? new Purse(d.annas, d.shotgun) : new Purse();
            _rifle = new Magazine(d.roamed ? d.rifleRounds : Purse.FirstCartridges);
            _shotgun = new Magazine(d.roamed ? d.shells : 0);
            _gun.Carry(false, _rifle);
            Needs = d.roamed ? new Needs(d.food, d.water, d.rawMeat, d.meat, d.bread) : new Needs();
            _hud.Curtain(true, 0.01f, "Pali, some years later\n\nThe tigress is gone and the doors stand open.\nThe headman has work for you. The storeman sells cartridges and bread.\nMind your food and water. The spring is to the west.\n\nThis part of the game is invented. The story ends with the missions.", true);
        }

        public void Store(SaveData d)
        {
            d.roamed = true;
            d.annas = Purse.Annas;
            d.shotgun = Purse.HasShotgun;
            d.rifleRounds = _rifle.Total;
            d.shells = _shotgun.Total;
            d.food = Needs.Food;
            d.water = Needs.Water;
            d.rawMeat = Needs.Raw;
            d.meat = Needs.Cooked;
            d.bread = Needs.Bread;
        }

        private void Next()
        {
            if (Purse.Outlawed) { GorgeBootstrap.BackToMenu(); return; }
            _fainted = false;
            _hud.Curtain(false, 1.4f);
        }

        // ---------------------------------------------------------------- food and water (SPEC-27)

        private bool ByTheFire => Vector2.Distance(_at, VillagePlan.Hearth) < 2.4f;
        private bool ByWater => Vector2.Distance(_at, VillagePlan.SpringPlace) < 3.2f || _land.DistanceToBrook(_player.Position.x, _player.Position.z, out _) < 2.4f;

        /// <summary>A wild animal that lies here and still has its meat. The animals of the village belong to a family.</summary>
        private KakarBrain Game() => _wild.Find(w => w.Dead && Vector3.Distance(w.transform.position, _player.Position) < 2.6f);

        /// <summary>He goes down on his heels and does something with his hands. Walking away stops it.</summary>
        private void Kneel(float seconds, Action whenDone)
        {
            _kneel = seconds;
            _kneltAt = _player.Position;
            _whenDone = whenDone;
            if (!_input.CrouchOn) _input.ToggleCrouch();
        }

        /// <summary>A short black moment, for what is not shown.</summary>
        private void InTheDark(Action what)
        {
            _hud.Curtain(true, 0.5f);
            _dark = 1.3f;
            _inTheDark = what;
        }

        private void TakeMeat(KakarBrain animal)
        {
            _hud.Say("He takes the meat.", 3f);
            Kneel(2.6f, () => InTheDark(() =>
            {
                Needs.TakeMeat();
                _wild.Remove(animal);
                Obstacles.Movers.Remove(animal.transform);
                Destroy(animal.gameObject);
                _hud.Say($"{Needs.PiecesOfOne} pieces of meat. Roast them on the fire in the yard.", 5f);
                Changed?.Invoke();
            }));
        }

        private void Cook()
        {
            Vector2 w = VillagePlan.World(VillagePlan.Hearth);
            _roast = Roast.Over(_land.Point(w.x, w.y), VillagePlan.Down + 90f, _wood, _animals.Find("Goat").coats[0]);
            _hud.Say("The fat drips into the fire. The whole yard smells it.", 5f);
            Kneel(2f, null);
        }

        private void Drink()
        {
            Kneel(1.8f, () =>
            {
                Needs.Drink();
                _hud.Say("Cold and clean. He drinks until his teeth hurt.", 4f);
                Changed?.Invoke();
            });
        }

        public void OpenBag()
        {
            if (_hud.Black || _gun.Aiming || _page.Open || _failedFor >= 0f || _kneel > 0f) return;
            _page.Show("The bag", $"Food {Needs.Food:0} of 100.   Water {Needs.Water:0} of 100.",
                new ChoicePage.Row { Text = $"Roasted meat: {Needs.Cooked}", Note = Needs.Cooked > 0 ? "eat" : "", Chosen = Needs.Cooked > 0 ? () => { Needs.EatMeat(); Ate(); } : (Action)null },
                new ChoicePage.Row { Text = $"Bread and raw sugar: {Needs.Bread}", Note = Needs.Bread > 0 ? "eat" : "", Chosen = Needs.Bread > 0 ? () => { Needs.EatBread(); Ate(); } : (Action)null },
                new ChoicePage.Row { Text = $"Raw meat: {Needs.Raw}", Note = Needs.Raw > 0 ? "roast it on the fire" : "" });
        }

        private void Ate() { Changed?.Invoke(); OpenBagAgain(); }
        private void OpenBagAgain() { _page.Close(); OpenBag(); }

        private void Live(float dt)
        {
            if (!_hud.Black) Needs.Live(dt, _player.CurrentSpeed > 3f);
            _player.MayRun = Needs.CanRun;
            _gun.Weak = Needs.Weak;
            _bars.Show(Needs.Food, Needs.Water, Needs.Low);
            if (_kneel > 0f)
            {
                if (Vector3.Distance(_player.Position, _kneltAt) > 0.6f || !_input.CrouchOn) _kneel = -1f;
                else if ((_kneel -= dt) <= 0f)
                {
                    _input.ToggleCrouch();
                    Action done = _whenDone;
                    _whenDone = null;
                    done?.Invoke();
                }
            }
            if (_dark > 0f && (_dark -= dt) <= 0f)
            {
                _inTheDark?.Invoke();
                _inTheDark = null;
                _hud.Curtain(false, 0.8f);
            }
            if (_roast != null && _roast.Ready)
            {
                Destroy(_roast.gameObject);
                _roast = null;
                Needs.Roast();
                _hud.Say($"The meat is done: {Needs.Cooked} pieces in the bag.", 5f);
                Changed?.Invoke();
            }
            if (!Needs.Fainted || _fainted) return;
            bool thirst = Needs.Water <= 0f;
            _fainted = true;
            _gun.SetAim(false);
            _player.LetGo();
            _hud.Curtain(true, 1.2f, (thirst ? "You have drunk nothing for too long." : "You have eaten nothing for too long.") + "\n\nThe ground comes up to meet you.\n\nWhen you open your eyes you lie by the fire of Pali.\nSomebody holds a cup to your lips. Somebody else puts bread into your hand.", true);
            _dark = -1f;
            Invoke(nameof(CarriedHome), 1.5f);
        }

        private void CarriedHome()
        {
            Vector2 w = VillagePlan.World(VillagePlan.Hearth + new Vector2(-2.6f, -1.6f)), fire = VillagePlan.World(VillagePlan.Hearth);
            _player.PutAt(new Vector3(w.x, VillagePlan.Floor(_land, w.x, w.y) + 0.1f, w.y), Mathf.Atan2(fire.x - w.x, fire.y - w.y) * Mathf.Rad2Deg);
            Needs.Meal();
            Changed?.Invoke();
        }

        public void AddWild(KakarBrain animal) => _wild.Add(animal);

        // ---------------------------------------------------------------- what can be done here

        private bool Near(Villager v) => v != null && v.Alive && v.gameObject.activeSelf && v.Arrived && Vector3.Distance(v.transform.position, _player.Position) < ActWithin;
        private bool NearGoat => _goat != null && _goat.Life.Alive && Vector3.Distance(_goat.transform.position, _player.Position) < ActWithin;

        private string Offer()
        {
            if (_gun.Aiming || _hud.Black || _page.Open || Purse.Outlawed || _kneel > 0f || _dark > 0f) return null;
            if (Game() != null) return "MEAT";
            if (Needs.Raw > 0 && _roast == null && ByTheFire) return "COOK";
            if (Needs.Water < 92f && ByWater) return "DRINK";
            if (Job == Work.LostGoat && NearGoat && _goat.Friend == null) return "LEAD";
            if (Near(_life.Headman)) return "TALK";
            if (Near(_life.Storeman)) return "STORE";
            if (Job == Work.CarryPost && _hasPost && Near(_runner)) return "TALK";
            return _talk.Near() != null ? "CHAT" : null;
        }

        public void Act()
        {
            string what = Offer();
            if (what == "MEAT") { TakeMeat(Game()); return; }
            if (what == "COOK") { Cook(); return; }
            if (what == "DRINK") { Drink(); return; }
            if (what == "CHAT")
            {
                if (Needs.Weak > 0.2f) _talk.Tell(News.Hungry);
                _talk.Speak(_talk.Near());
                return;
            }
            if (what == "LEAD")
            {
                _goat.Friend = _player.transform;
                _hud.Say("The goat knows your voice. It comes with you.", 5f);
            }
            else if (what == "STORE") OpenStore();
            else if (what == "TALK" && Near(_life.Headman)) Headman();
            else if (what == "TALK")
            {
                _hasPost = false;
                _runner.Play(PersonMove.Greet);
                _hud.Say("Runner: Good. I shall be in Dhunaghat before dark. Tell the headman.", 5f);
            }
        }

        private void Headman()
        {
            if (Job == Work.CarryPost && !_hasPost) { Pay("Headman: The letters are on their way. Here, take this."); return; }
            if (Job != Work.None) { _hud.Say("Headman: First finish what you have begun.", 4f); return; }
            _field = -1;
            for (int i = VillagePlan.Fields - 1; i >= 0; i--) if (_life.Wheat.Standing(i) > 0.5f) _field = i;
            _page.Show("Work in Pali", $"\"{Word(Duty.Headman)}\"\nYou have {Purse.Words(Purse.Annas)}.",
                new ChoicePage.Row { Text = "Guard a wheat field", Note = _field < 0 ? "all is cut" : Purse.Words(Purse.Pay(Work.GuardField)), Chosen = _field < 0 ? (Action)null : () => Begin(Work.GuardField) },
                new ChoicePage.Row { Text = "Find a lost goat", Note = Purse.Words(Purse.Pay(Work.LostGoat)), Chosen = () => Begin(Work.LostGoat) },
                new ChoicePage.Row { Text = "Carry the post to the runner", Note = Purse.Words(Purse.Pay(Work.CarryPost)), Chosen = () => Begin(Work.CarryPost) },
                new ChoicePage.Row { Text = $"Give {Needs.Gift} pieces of meat to the village", Note = Needs.CanGive ? "they thank you with a meal" : "you have no meat", Chosen = Needs.CanGive ? GiveMeat : (Action)null });
        }

        private int _words;
        private string Word(Duty who) { string[] l = Gameplay.People.Talk.Lines(who, true, 0f); return l[_words++ % l.Length]; }

        private void GiveMeat()
        {
            _page.Close();
            if (!Needs.Give()) return;
            _talk.Tell(News.Meat);
            _talk.Speak(_life.Headman);
            _talk.Tell(News.Meat);
            Changed?.Invoke();
        }

        public void Begin(Work work)
        {
            _page.Close();
            Job = work;
            switch (work)
            {
                case Work.GuardField:
                    _guard.Restore(VillageStep.Harvest, Mathf.Min(_field, VillagePlan.Fields - 1), true, true);
                    _hud.Say("Headman: Stand where they can see you.", 5f);
                    break;
                case Work.LostGoat:
                    Vector2 at = VillagePlan.World(GoatPlaces[_goatAt++ % GoatPlaces.Length]);
                    _goat = Beast.Create(_animals.Find("Goat"), _goatAt % 2, at, 40f * _goatAt, _land.Height, _view.transform, null);
                    _goat.MakeSolid(0.16f, 0.42f, 0.8f);
                    _goat.Range = 5f;
                    _hud.Say("Headman: She was seen near the forest this morning. Listen for her.", 6f);
                    break;
                case Work.CarryPost:
                    _hasPost = true;
                    if (_runner == null)
                    {
                        _runner = Villager.Create(_people.Find("Mohan"), _land, VillagePlan.World(RunnerPlace), 90f, PersonMove.Idle, _view.transform, 1.01f);
                    }
                    _hud.Say("Headman: The runner waits on the path to Dhunaghat.", 5f);
                    break;
            }
        }

        private void Pay(string words)
        {
            Purse.Finish(Job);
            _hud.Say($"{words}\n+ {Purse.Words(Purse.Pay(Job))}", 6f);
            _life.Headman.Play(PersonMove.Greet);
            Job = Work.None;
            Changed?.Invoke();
        }

        private void OpenStore()
        {
            ChoicePage.Row For(Ware ware, string text)
            {
                bool owned = ware == Ware.Shotgun && Purse.HasShotgun, noGun = ware == Ware.ShotgunCartridges && !Purse.HasShotgun, can = Purse.CanBuy(ware);
                return new ChoicePage.Row { Text = text, Note = owned ? "yours" : noGun ? "needs the shotgun" : can ? Purse.Words(Purse.Price(ware)) : Purse.Words(Purse.Price(ware)) + ", too dear", Chosen = can ? () => Buy(ware) : (Action)null };
            }
            _page.Show("The store", $"\"{Word(Duty.Store)}\"\nYou have {Purse.Words(Purse.Annas)}.   Rifle: {_rifle.Total} cartridges" + (Purse.HasShotgun ? $".   Shotgun: {_shotgun.Total}" : ""),
                For(Ware.RifleCartridges, "2 rifle cartridges"), For(Ware.ShotgunCartridges, "4 shotgun cartridges"), For(Ware.Shotgun, "Old double shotgun"), For(Ware.Bread, $"Bread and raw sugar (you have {Needs.Bread})"));
        }

        public void Buy(Ware ware)
        {
            if (!Purse.Buy(ware)) return;
            if (ware == Ware.RifleCartridges) _rifle.Add(Purse.Count(ware));
            else if (ware == Ware.ShotgunCartridges) _shotgun.Add(Purse.Count(ware));
            else if (ware == Ware.Bread) Needs.AddBread();
            Changed?.Invoke();
            OpenStore();
        }

        /// <summary>The other gun, when he owns one.</summary>
        private void Swap()
        {
            if (Purse.HasShotgun) _gun.Carry(!_gun.HasShotgun, _gun.HasShotgun ? _rifle : _shotgun);
        }

        // ---------------------------------------------------------------- shots

        private void Shot(Ray line)
        {
            Strike s = Targets.Shoot(line, _player.transform, _gun.HasShotgun ? 38f : 400f);
            LastStrike = s;
            bool heard = Vector2.Distance(_at, VillagePlan.Hearth) < 75f;
            if (heard) { _life.Flee(); _guard.Frighten(); _talk.Tell(News.Shot); }
            if (s.Who != null && s.Who.IsPerson)
            {
                Purse.ShotAPerson();
                _life.Mood.Set(95f);
                _life.Called = 0;
                _life.Flee();
                Job = Work.None;
                _hud.Say(s.Effect == Effect.Falls ? "He has shot one of us!" : "He shoots at us! Inside, inside!", 4f);
                _failedFor = 0f;
            }
            else if (s.Who != null && Purse.Worth(s.Who.Name) > 0 && !s.Who.Root.TryGetComponent(out KakarBrain _))
            {
                if (_goat != null && s.Who.Root == _goat.transform) { Job = Work.None; }
                _talk.Tell(News.DeadAnimal);
                if (_paidFor.Add(s.Who)) // once, also when it needs a second shot
                {
                    int paid = Purse.PayFor(s.Who.Name);
                    _hud.Say("That animal fed a family. " + (paid > 0 ? $"You pay {Purse.Words(paid)}." : "You have nothing left to pay with."), 6f);
                }
            }
            else if (s.Who != null) _hud.Say(s.Effect == Effect.Wounded ? "Hit, but not deadly. Follow it and end it." : s.Effect == Effect.FallsSoon ? "A good shot. It will not go far." : "It falls where it stood.", 5f);
            else if (heard) _hud.Say("The shot rolls through the valley. Everybody runs indoors.", 4f);
            Changed?.Invoke();
        }

        // ---------------------------------------------------------------- every frame

        private void Update()
        {
            if (_hud == null || Purse == null) return;
            float dt = Time.deltaTime;
            _at = VillagePlan.Local(_player.Position);
            Pressure = _failedFor >= 0f ? 0.8f : 0.05f;
            _forest.Danger = 0f;
            _talk.Quiet = _hud.Black || _failedFor >= 0f;
            if (_failedFor < 0f) Live(dt);
            Magazine m = _gun.Magazine;
            _hud.ShowGun(_gun.Aiming, _gun.Aiming, m.CanLoad && !_gun.Loading, $"{Purse.Words(Purse.Annas)}\n{(_gun.HasShotgun ? "Shotgun" : "Rifle")}: {m.Loaded} loaded, {m.Pocket} in the pocket");
            _hud.OfferSwap(Purse.HasShotgun && !_gun.Aiming && !_gun.Loading);
            _hud.OfferAct(Offer());
            if (_failedFor >= 0f)
            {
                float before = _failedFor;
                _failedFor += dt;
                _hud.Task("");
                _hud.Mark(_view, null);
                if (before < 4.5f && _failedFor >= 4.5f) _hud.Curtain(true, 1.5f, "You have shot a person.\n\nThe doors of Pali are barred. Nobody will give you work or sell to you today.\n\nCome back another day.", true);
                return;
            }
            Vector3? mark = null;
            switch (Job)
            {
                case Work.None: _hud.Task(m.Total == 0 && _rifle.Total == 0 ? "No cartridges. The headman has work for you" : "Ask the headman for work, visit the store, or hunt in the forest"); break;
                case Work.GuardField: mark = Guard(dt); break;
                case Work.LostGoat: mark = Goat(dt); break;
                case Work.CarryPost:
                    _hud.Task(_hasPost ? "Take the post to the runner on the west path" : "Tell the headman");
                    mark = (_hasPost ? _runner.transform.position : _life.Headman.transform.position) + Vector3.up * 2.1f;
                    break;
            }
            _hud.Mark(_view, mark);
        }

        private Vector3 Above(Vector2 p, float up)
        {
            Vector2 w = VillagePlan.World(p);
            return _land.Point(w.x, w.y) + Vector3.up * up;
        }

        private Vector3? Guard(float dt)
        {
            float middle = (VillagePlan.WheatFrom + VillagePlan.WheatTo) / 2f, distance = Mathf.Max(0f, Mathf.Abs(_at.x - middle) - 10f) + Mathf.Abs(_at.y - VillagePlan.FieldMiddle(_field));
            _guard.Guard(dt, distance);
            _hud.Task(_guard.Working ? "Guard the reapers" : "Stand by the marked field");
            if (_guard.Working && !_life.Reaping) _life.Reap(_field);
            if (_life.FieldDone)
            {
                _life.Wheat.Finish(_field);
                _life.StopReaping();
                Pay("The field is cut.");
                return null;
            }
            return _guard.Working ? (Vector3?)null : Above(new Vector2(middle, VillagePlan.FieldMiddle(_field)), 1.6f);
        }

        private Vector3? Goat(float dt)
        {
            if (_goat == null || !_goat.Life.Alive) { Job = Work.None; return null; }
            float away = Vector3.Distance(_goat.transform.position, _player.Position);
            if (_goat.Friend == null)
            {
                _hud.Task(away > 25f ? "Look for the goat near the mark" : "The goat is close");
                if (away < 60f && (_tasks -= dt) < 0f) { _goat.CallNow(); _tasks = 6f; }
                return away > 25f ? _goat.transform.position + new Vector3(6f, 1.5f, -5f) : (Vector3?)null; // only about here
            }
            _hud.Task("Lead the goat to the fire in the yard");
            if (VillagePlan.Lower.Area.Contains(VillagePlan.Local(_goat.transform.position)))
            {
                _goat.Friend = null;
                _goat.Home = VillagePlan.World(new Vector2(22f, -1.5f));
                _goat.Range = 5f;
                _goat.MayStand = VillageHerd.Pasture;
                Pay("Headman: There she is! That house will have milk again.");
                return null;
            }
            return Above(VillagePlan.Hearth, 1.2f);
        }
    }
}
