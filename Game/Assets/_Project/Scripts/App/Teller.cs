using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Fear;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Signs;
using Kaalvan.Gameplay.Sound;
using Kaalvan.Gameplay.Village;
using Kaalvan.Gameplay.World;
using Kaalvan.UI;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>Plays one of the told missions (SPEC-28), step by step.</summary>
    public sealed class Teller : MonoBehaviour
    {
        private const float ActWithin = 3.2f, LookWithin = 3.6f;

        private sealed class Part { public Actor Role; public Villager Body; public bool Comes; public float Again; }

        private Land _land;
        private Camera _view;
        private PlayerMotor _player;
        private PlayerInputReader _input;
        private Gunman _gun;
        private VillageLife _life;
        private ForestSound _forest;
        private FearModel _fear;
        private SoundSet _sounds;
        private HuntHud _hud;
        private AudioSource _voice;
        private readonly List<Part> _cast = new List<Part>();
        private readonly List<KakarBrain> _game = new List<KakarBrain>();
        private float _wait, _held, _failedFor, _growlIn, _kneel, _empty, _seen;
        private string _why;
        private int _line = -1, _said, _down;
        private bool _card, _done;
        private SignOrder _order;
        private readonly Dictionary<Beat, Vector2> _lies = new Dictionary<Beat, Vector2>();

        public Tale Tale { get; private set; }
        public int Step { get; private set; }
        public bool Over { get; private set; }
        public bool Failed { get; private set; }
        public HuntHud Hud => _hud;
        public Gunman Gun => _gun;
        public VillageLife Life => _life;
        public float Pressure { get; private set; }
        public IReadOnlyList<KakarBrain> Game => _game;
        /// <summary>He saw the ghooral before the guide pointed at them.</summary>
        public bool SharpEyes { get; private set; }
        public Beat Now => Step < Tale.Beats.Length ? Tale.Beats[Step] : null;
        /// <summary>A step is finished; worth keeping.</summary>
        public event System.Action Changed;

        public void Initialise(Tale tale, Land land, Camera view, PlayerMotor player, PlayerInputReader input, Gunman gun, VillageLife life, ForestSound forest, FearModel fear, SoundSet sounds, PeopleSet people)
        {
            Tale = tale; _land = land; _view = view; _player = player; _input = input; _gun = gun; _life = life; _forest = forest; _fear = fear; _sounds = sounds;
            _hud = new GameObject("Story UI").AddComponent<HuntHud>();
            _hud.Initialise();
            _hud.AimTapped += () => { if (_bent < 0f) _gun.SetAim(!_gun.Aiming); }; // not while he bends down to a sign
            _hud.FireTapped += _gun.Fire;
            _hud.LoadTapped += _gun.Load;
            _hud.StoryTapped += Next;
            _hud.ActTapped += Act;
            _hud.Chosen += Pick;
            _gun.Fired += Shot;
            _gun.Restart(tale.Cartridges);
            _voice = new GameObject("She").AddComponent<AudioSource>();
            _voice.spatialBlend = 1f;
            _voice.minDistance = 10f;
            _voice.maxDistance = 200f;
            foreach (Actor role in tale.Cast)
            {
                Vector2 at = Ground(role.At);
                Villager body = Villager.Create(people.Find(role.Kind), land, at, Yaw(at, Ground(tale.Start)), PersonMove.Idle, view.transform);
                if (tale.Area == Area.Pali) body.Floor = (x, z) => VillagePlan.Floor(land, x, z);
                _cast.Add(new Part { Role = role, Body = body, Comes = role.Comes });
            }
            if (_life != null)
            {
                _life.Mood.Set(tale.Fear);
                if (!tale.Night) { _life.Fire.Light(); _life.Called = 2; }
                if (tale.Number > 3) for (int i = 0; i < VillagePlan.Fields; i++) _life.Wheat.Finish(i);
            }
            _hud.Curtain(true, 0.01f, tale.Opening, true);
            _card = true;
        }

        public void AddGame(KakarBrain animal) => _game.Add(animal);

        public SignField Signs { get; private set; }

        /// <summary>Lays what can be seen at the places of this tale. A sign points to the next one.</summary>
        public void AddSigns(PlantField plants, Material flat, Material solid)
        {
            if (!System.Array.Exists(Tale.Beats, b => b.Sign != Sign.None)) return;
            Signs = new GameObject("Signs").AddComponent<SignField>();
            Signs.Initialise(_land, plants, flat, solid);
            for (int i = 0; i < Tale.Beats.Length; i++)
            {
                Beat b = Tale.Beats[i];
                if (b.Sign == Sign.None) continue;
                Vector2 at = Ground(b.At), to = at + Vector2.up;
                at = Signs.Bed(at);
                for (int k = i + 1; k < Tale.Beats.Length; k++) if (Tale.Beats[k].What == Do.Look || Tale.Beats[k].What == Do.Go) { to = Ground(Tale.Beats[k].At); break; }
                _lies[b] = at;
                Signs.Add(b.Sign, at, to - at);
            }
        }

        /// <summary>The place of a step on the map. A sign lies a little aside when a tree stands there.</summary>
        public Vector2 Where(Beat b) => _lies.TryGetValue(b, out Vector2 at) ? at : Ground(b.At);
        private float Away(Beat b) => Vector2.Distance(Where(b), new Vector2(_player.Position.x, _player.Position.z));

        /// <summary>One of the things that the player can put next (R-30.06).</summary>
        public void Pick(int which)
        {
            if (_order == null || _done || _card || Failed) return;
            Beat b = Now;
            if (!_order.Choose(which)) { Say(b.Hints[_order.Found]); return; }
            Say($"{_order.Found}. {b.Words[which]}.");
            ShowChoices();
            if (_order.Done) Finish(2.5f);
        }

        private void ShowChoices()
        {
            if (_order == null || _order.Done) { _hud.Choose(null, null); return; }
            List<int> left = _order.Left();
            _hud.Choose(left, left.ConvertAll(i => Now.Words[i]));
        }

        public void GiveMartini(GameObject rifle)
        {
            _gun.TakeMartini(rifle, Tale.Cartridges);
        }

        private static float Yaw(Vector2 from, Vector2 to) => Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;

        /// <summary>A place of the tale on the map. Beside the forest path it moves towards the path until one can stand there.</summary>
        public Vector2 Ground(Vector2 p) => Ground(_land, Tale.Area, p);
        public static Vector2 Ground(Land land, Area area, Vector2 p)
        {
            if (area == Area.Pali) return VillagePlan.World(p);
            if (area == Area.Hunt || area == Area.Valley) return p;
            int i = Mathf.Clamp(land.Trail.Count / 2 + Mathf.RoundToInt(p.x), 1, land.Trail.Count - 2);
            Vector3 on = land.Trail[i], way = land.Trail[i + 1] - land.Trail[i - 1];
            Vector2 side = new Vector2(way.z, -way.x).normalized;
            Vector2 at = new Vector2(on.x, on.z);
            for (float share = 1f; share > 0.1f; share -= 0.2f)
            {
                Vector2 q = at + side * (p.y * share);
                Vector3 free = Obstacles.OutOfTrees(new Vector3(q.x, 0f, q.y), 0.5f);
                if (land.Normal(free.x, free.z, 1f).y > 0.84f && Mathf.Abs(land.Height(free.x, free.z) - on.y) < 2.5f) return new Vector2(free.x, free.z);
            }
            return at;
        }

        private Vector3 Above(Vector2 p, float up)
        {
            Vector2 w = Ground(p);
            return new Vector3(w.x, (Tale.Area == Area.Pali ? VillagePlan.Floor(_land, w.x, w.y) : _land.Height(w.x, w.y)) + up, w.y);
        }

        private float Away(Vector2 p) { Vector2 w = Ground(p); return Vector2.Distance(w, new Vector2(_player.Position.x, _player.Position.z)); }

        /// <summary>Where he stands when the mission goes on at a step.</summary>
        public (Vector3 place, float yaw) Place(int step)
        {
            Vector2 at = Tale.Start, to = Tale.Beats.Length > 0 ? Tale.Beats[0].At : at;
            for (int i = 0; i < step && i < Tale.Beats.Length; i++)
            {
                Beat b = Tale.Beats[i];
                if (b.What == Do.Go || b.What == Do.Look || b.What == Do.Stay) at = b.At;
                else if (b.What == Do.Talk) foreach (Actor a in Tale.Cast) if (a.Id == b.Who && !a.Comes) at = a.At + new Vector2(-1.8f, 0f);
            }
            for (int i = step; i < Tale.Beats.Length; i++) if (Tale.Beats[i].At != Vector2.zero) { to = Tale.Beats[i].At; break; }
            Vector2 a1 = Ground(at), b1 = Ground(to);
            return (Above(at, 0.15f), Yaw(a1, b1));
        }

        public void Restore(int step)
        {
            Step = Mathf.Clamp(step, 0, Tale.Beats.Length - 1);
            Vector3 here = Place(Step).place;
            for (int i = 0; i < Step; i++) if (Tale.Beats[i].Leaves) foreach (Part p in _cast) if (p.Role.Id == Tale.Beats[i].Who) p.Comes = false;
            int n = 0;
            foreach (Part p in _cast) if (p.Comes) p.Body.PutAt(new Vector2(here.x - 1.5f - n * 0.6f, here.z + 1.5f - n++ * 1.1f), 0f, PersonMove.Idle);
            if (Step == 0) return;
            _card = false;
            _hud.Curtain(false, 1.4f);
            Open();
        }

        private void Next()
        {
            if (Failed) { GorgeBootstrap.Repeat(GameMode.Story); return; }
            if (Over)
            {
                if (Tales.Of(Tale.Number, Tale.Part + 1) != null) GorgeBootstrap.StartMission(Tale.Number, Tale.Part + 1);
                else GorgeBootstrap.StartMission(Tale.Number + 1);
                return;
            }
            if (!_card) return;
            _card = false;
            _hud.Curtain(false, 1.4f);
            if (_done) Forward(); else Open();
        }

        /// <summary>Begins the present step.</summary>
        private void Open()
        {
            _done = false;
            _line = -1;
            _held = 0f;
            _said = 0;
            _growlIn = 0.5f;
            _seen = _empty = 0f;
            Beat b = Now;
            _hud.Task(b.Task);
            _order = b.What == Do.Order ? new SignOrder(b.Words) : null;
            ShowChoices();
            if (b.What != Do.Card) return;
            _card = _done = true;
            _hud.OfferAct(null);
            _hud.Curtain(true, 1.2f, b.Words[0], true);
        }

        /// <summary>The step is done. Words that were said last can be read before the picture goes dark.</summary>
        private void Finish(float read)
        {
            _done = true;
            bool dark = Step + 1 >= Tale.Beats.Length || Tale.Beats[Step + 1].What == Do.Card;
            _wait = dark ? Mathf.Max(read, 1.5f) : Mathf.Min(read, 1.2f);
        }

        private void Forward()
        {
            ComeUp();
            Step++;
            if (Step >= Tale.Beats.Length) { End(); return; }
            Changed?.Invoke();
            Open();
        }

        private void End()
        {
            Over = true;
            _gun.SetAim(false);
            _hud.Task("");
            _hud.OfferAct(null);
            _hud.Mark(_view, null);
            if (Tales.Of(Tale.Number, Tale.Part + 1) == null) SaveGame.Close(Tale.Number);
            else
            {
                SaveGame.Now.part = Tale.Part + 1;
                SaveGame.Now.step = 0;
                SaveGame.Write();
            }
            _hud.Curtain(true, 2f, Tale.Ending, true);
        }

        private static float Reading(string s) => 2f + s.Length * 0.05f;

        private void Say(string words) => _hud.Say(words, Reading(words));

        // ---------------------------------------------------------------- what the player does

        private Villager Who(string id)
        {
            if (id == "Headman" && _life != null) return _life.Headman;
            return _cast.Find(p => p.Role.Id == id)?.Body;
        }

        private bool Near(Villager v) => v != null && v.gameObject.activeSelf && Vector3.Distance(v.transform.position, _player.Position) < ActWithin;

        private string Offer()
        {
            Beat b = Now;
            if (_hud.Black || _card || _done || _gun.Aiming || _line >= 0 || b == null) return null;
            if (b.What == Do.Talk) return Near(Who(b.Who)) ? "TALK" : null;
            if (b.What == Do.Shoot && Tale.Martini) return !_player.Prone && !_gun.Loading && Away(Valley.Rest) < 3f ? "DOWN" : null;
            return b.What == Do.Look && Away(b) < LookWithin ? "LOOK" : null;
        }

        public void Act()
        {
            string what = Offer();
            if (what == "TALK")
            {
                _line = 0;
                _wait = 0f;
                Who(Now.Who).Play(PersonMove.Talk);
            }
            else if (what == "DOWN")
            {
                Vector2 rest = Ground(Valley.Rest), to = Ground(Now.At);
                float yaw = Yaw(rest, to);
                if (_input.CrouchOn) _input.ToggleCrouch();
                _player.PutAt(Above(Valley.Rest, 0.05f), yaw);
                _view.GetComponent<FollowCamera>().Follow(_player.transform, yaw);
                _player.LieDown(yaw);
            }
            else if (what == "LOOK")
            {
                if (!_input.CrouchOn) { _input.ToggleCrouch(); _kneel = 2.4f; }
                Say(Now.Words[0]);
                Finish(Reading(Now.Words[0]));
                if (_lies.ContainsKey(Now)) { BendDown(Now); _wait = Mathf.Max(_wait, 3.6f); }
            }
        }

        private Vector3 _bentFrom, _bentTo, _sees;
        private Quaternion _turnedFrom;
        private float _bent = -1f;

        /// <summary>The view goes close to the sign for a moment; his own body does not stand before it (R-30.01).</summary>
        private void BendDown(Beat b)
        {
            Vector2 at = Where(b);
            (float eye, float aim) = SignField.Closer(b.Sign);
            var on = new Vector3(at.x, Signs.Ground(at.x, at.y), at.y);
            Vector3 back = _player.Position - on;
            back.y = 0f;
            back = back.magnitude > 0.1f ? back.normalized : -_player.transform.forward;
            _sees = on + Vector3.up * aim;
            _bentTo = on + back * (eye * 0.75f);
            _bentTo.y = Mathf.Max(on.y, Signs.Ground(_bentTo.x, _bentTo.z)) + eye;
            _bentFrom = _view.transform.position;
            _turnedFrom = _view.transform.rotation;
            _view.GetComponent<FollowCamera>().enabled = false;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
            _bent = 0f;
        }

        private void ComeUp()
        {
            if (_bent < 0f) return;
            _bent = -1f;
            _view.GetComponent<FollowCamera>().enabled = true;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
        }

        private void LateUpdate()
        {
            if (_bent < 0f) return;
            _bent = Mathf.Min(1f, _bent + Time.deltaTime / 0.7f);
            float t = Mathf.SmoothStep(0f, 1f, _bent);
            Vector3 eye = Vector3.Lerp(_bentFrom, _bentTo, t);
            _view.transform.SetPositionAndRotation(eye, Quaternion.Slerp(_turnedFrom, Quaternion.LookRotation(_sees - _bentTo), t));
        }

        private void Shot(Ray line)
        {
            Strike s = Targets.Shoot(line, _player.transform, 400f);
            if (_life != null && Vector2.Distance(VillagePlan.Local(_player.Position), VillagePlan.Hearth) < 75f) _life.Flee();
            if (s.Who == null) return;
            if (s.Who.IsPerson)
                Fail("You have shot a man who trusted you.", "Jim Corbett never did this, and the story cannot go on from here.\n\nGo back to the last saved moment.");
            else if (Now == null || Now.What != Do.Shoot) _hud.Say("That was not what you came for.", 4f);
            else if (s.Effect == Effect.Wounded) _hud.Say("Hit, but not deadly. Follow it and end it.", 4f);
        }

        private void Fail(string now, string why)
        {
            Failed = true;
            ComeUp();
            _failedFor = 0f;
            _why = why;
            _gun.SetAim(false);
            _hud.Task("");
            _hud.OfferAct(null);
            _hud.Choose(null, null);
            _hud.Say(now, 4f);
        }

        // ---------------------------------------------------------------- every frame

        private void Update()
        {
            if (_hud == null || Tale == null || Over) return;
            float dt = Time.deltaTime;
            if (Failed) { AfterTheShot(dt); return; }
            _hud.ShowGun(_gun.Aiming, _gun.Aiming, _gun.Magazine.CanLoad && !_gun.Loading, $"{_gun.Magazine.Loaded} in the rifle, {_gun.Magazine.Pocket} in the pocket");
            if (_kneel > 0f && (_kneel -= dt) <= 0f && _input.CrouchOn) _input.ToggleCrouch();
            Company(dt);
            _hud.OfferAct(Offer());
            Pressure = Now != null ? Now.Pressure : 0f;
            _forest.Danger = Pressure > 0.5f ? 1f : 0f;
            if (_card) { _hud.Mark(_view, null); return; }
            if (_done) { _hud.Mark(_view, null); if ((_wait -= dt) <= 0f) Forward(); return; }
            Beat b = Now;
            Vector3? mark = null;
            if (b.Growl && (_growlIn -= dt) < 0f)
            {
                _growlIn = Random.Range(5f, 8f);
                Vector3 up = Above(b.At, 1f);
                _voice.transform.position = up + (_view.transform.right + _view.transform.forward) * 12f;
                _voice.PlayOneShot(SoundSet.Any(_sounds.tigressGrowl), 1f);
                _fear.Shock(0.25f);
            }
            switch (b.What)
            {
                case Do.Go:
                    mark = Above(b.At, 1.2f);
                    if (Away(b.At) > b.Within) break;
                    if (b.Words.Length > 0) Say(b.Words[0]);
                    Finish(b.Words.Length > 0 ? Reading(b.Words[0]) : 0f);
                    break;
                case Do.Look:
                    Vector2 w = Where(b);
                    mark = new Vector3(w.x, _land.Height(w.x, w.y) + 0.6f, w.y);
                    break;
                case Do.Talk:
                    if (_line < 0) mark = Who(b.Who).transform.position + Vector3.up * 2.1f;
                    else Speak(b, dt);
                    break;
                case Do.Stay:
                    if (Away(b.At) > b.Within || b.Growl && _player.CurrentSpeed > 3.5f)
                    {
                        mark = Above(b.At, 1.2f);
                        if (_held > 1f) _hud.Say(b.Growl ? "If you run, she comes." : "Out there you see less than she does. Go back.", 4f);
                        _held = 0f;
                        _said = 0;
                        break;
                    }
                    _held += dt;
                    if (_said < b.Words.Length && _held > b.Seconds * (_said + 0.4f) / b.Words.Length) Say(b.Words[_said++]);
                    if (_held > b.Seconds) Finish(1f);
                    break;
                case Do.Shoot:
                    mark = Hunting(b);
                    break;
                case Do.Spot:
                    _held += dt;
                    _seen = LooksAtGame() ? _seen + dt : 0f;
                    SharpEyes = _seen > 1.2f;
                    if (!SharpEyes && _held < b.Seconds) break;
                    string words = b.Words[SharpEyes ? 0 : 1];
                    Say(words);
                    Finish(Reading(words));
                    break;
            }
            _hud.Mark(_view, mark);
        }

        private void Speak(Beat b, float dt)
        {
            Villager who = Who(b.Who);
            who.Face(_player.Position);
            if ((_wait -= dt) > 0f) return;
            if (_line >= b.Words.Length)
            {
                _hud.Hush();
                who.Play(PersonMove.Idle);
                _line = -1;
                if (b.Leaves) _cast.Find(p => p.Body == who).Comes = false;
                Finish(0.4f);
                return;
            }
            string line = b.Words[_line++];
            _wait = Reading(line);
            bool his = line[0] != '>' && line[0] != '*';
            if (!his) { _hud.Hush(); _hud.Say(line[0] == '>' ? "You: " + line.Substring(1) : line.Substring(1), _wait); }
            else { _hud.Say("", 0f); _hud.Speak(who.transform, 2.05f, line, _wait, true); }
            who.Play(his ? PersonMove.Talk : PersonMove.Idle);
        }

        /// <summary>One of the animals is near the middle of the picture.</summary>
        private bool LooksAtGame() => _game.Exists(g => Vector3.Angle(_view.transform.forward, g.transform.position - _view.transform.position) < 5f);

        private Vector3? Hunting(Beat b)
        {
            int down = 0;
            KakarBrain next = null;
            foreach (KakarBrain g in _game)
            {
                if (g.Dead) down++;
                else if (next == null || Vector3.Distance(g.transform.position, _player.Position) < Vector3.Distance(next.transform.position, _player.Position)) next = g;
            }
            if (down > _down)
            {
                _down = down;
                if (down < b.Words.Length) Say(b.Words[down]);
                if (down >= Tale.Ghooral)
                {
                    _gun.SetAim(false);
                    _player.StandUp();
                    Finish(3f);
                    return null;
                }
            }
            if (_said == 0 && (Tale.Martini || Away(b.At) < 70f)) { _said = 1; Say(b.Words[0]); }
            if (Tale.Martini)
            {
                _empty = _gun.Magazine.Total == 0 ? _empty + Time.deltaTime : 0f;
                if (_empty > 4f) Fail("The pocket is empty.", "The ghooral are over the ridge, and the men walk home without meat.\n\nBut there will be another morning. Try again from the pine.");
                // Over the sights nothing may hide the animal.
                return _gun.Aiming || Failed ? (Vector3?)null : _player.Prone ? next.transform.position + Vector3.up * 1.6f : Above(Valley.Rest, 0.5f);
            }
            if (_gun.Magazine.Total == 0 && !_gun.Loading)
            {
                _gun.Restart(4);
                _hud.Say("The guide counts four more cartridges into your hand and says nothing.", 5f);
            }
            return next != null ? next.transform.position + Vector3.up * 1.1f : (Vector3?)null;
        }

        /// <summary>Men who walk with him keep a few steps behind, and stand when he stands.</summary>
        private void Company(float dt)
        {
            int n = 0;
            foreach (Part p in _cast)
            {
                if (!p.Comes || !p.Body.Alive) continue;
                float turn = 200f + n * 47f - n / 2 * 90f, back = 2.2f + n++ * 0.7f;
                float gap = Vector3.Distance(p.Body.transform.position, _player.Position);
                p.Again -= dt;
                if (gap < back + 1.4f || p.Again > 0f || _line >= 0 && p.Body == Who(Now.Who)) continue;
                p.Again = 0.7f;
                Vector3 to = _player.Position + Quaternion.Euler(0f, _player.transform.eulerAngles.y + turn, 0f) * Vector3.forward * back;
                var goal = new Vector2(to.x, to.z);
                if (gap > 45f) { p.Body.PutAt(goal, _player.transform.eulerAngles.y, PersonMove.Idle); continue; }
                p.Body.Go(goal, gap > 6f, PersonMove.Idle);
            }
        }

        private void AfterTheShot(float dt)
        {
            float before = _failedFor;
            _failedFor += dt;
            _hud.ShowGun(false, false, false, "");
            _hud.Mark(_view, null);
            Pressure = 0.9f;
            if (before < 3.5f && _failedFor >= 3.5f)
                _hud.Curtain(true, 1.5f, _why, true);
        }
    }
}
