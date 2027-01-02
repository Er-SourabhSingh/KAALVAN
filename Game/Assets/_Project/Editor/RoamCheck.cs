using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kaalvan.App;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Village;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kaalvan.Editor
{
    /// <summary>
    /// Plays free roaming on the PC: buys, carries the post, leads the goat home, guards a field, then shoots one animal of every kind and at last a person (SPEC-25, SPEC-26).
    /// Pictures go to Logs/RoamCheck. Run in batch mode without -quit.
    /// </summary>
    [InitializeOnLoad]
    public static class RoamCheck
    {
        private const string Active = "Kaalvan.RoamCheck", Folder = "Logs/RoamCheck";
        private static GorgeBootstrap _game;
        private static PlayerInputReader _input;
        private static FollowCamera _follow;
        private static int _errors, _part, _wait, _bad, _kind, _step, _outside;
        private static double _until, _deadline;
        private static ITarget _target;
        private static KakarBrain _dead;
        private static float _food;
        private static int _before, _tries;
        private static readonly List<Villager> _talkers = new List<Villager>();
        private static readonly List<Vector2> Route = new List<Vector2>();

        static RoamCheck() { if (SessionState.GetBool(Active, false)) Begin(); }

        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            EditorSceneManager.OpenScene(GorgeSetup.ScenePath);
            SessionState.SetBool(Active, true);
            Begin();
            EditorApplication.EnterPlaymode();
        }

        private static void Begin()
        {
            GorgeBootstrap.First = GameMode.Roam;
            _deadline = EditorApplication.timeSinceStartup + 1500; // long enough for a slow PC
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (stack.Contains("UnityEditor.Search")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
            };
            EditorApplication.update += Tick;
        }

        private static Roaming Roam => _game.Roam;
        private static Vector2 Me => VillagePlan.Local(_game.Player.position);

        private static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (now > _deadline) { if (_game) PlayCheck.Capture("99-timeout", Folder); Finish(2, $"timed out in part {_part}, step {_step}, at {(_game ? Me : Vector2.zero)}"); return; }
            if (!EditorApplication.isPlaying) return;
            if (_game == null)
            {
                _game = UnityEngine.Object.FindAnyObjectByType<GorgeBootstrap>();
                if (_game == null || !_game.Ready) { _game = null; return; }
                _input = UnityEngine.Object.FindAnyObjectByType<PlayerInputReader>();
                _follow = Camera.main.GetComponent<FollowCamera>();
                _game.SetLevel(2);
                Roam.Restore(new SaveData());
                string[] args = Environment.GetCommandLineArgs();
                int from = Array.IndexOf(args, "-roamFrom"); // only the last part, while something is being repaired
                if (from > 0) { _part = int.Parse(args[from + 1]); Roam.SendMessage("Next"); _until = now + 14; }
                _wait = 5;
            }
            foreach (Beast b in _game.Herd.Everybody)
                if (!VillagePlan.Free(VillagePlan.Local(b.transform.position)) && _outside++ < 6) Debug.Log($"GORGECHECK {b.name} is outside the allowed places at {VillagePlan.Local(b.transform.position)}");
            if (_wait-- > 0 || now < _until) return;
            _wait = 0;
            try { Play(); }
            catch (Exception e) { Debug.LogException(e); Finish(1, "stopped by an exception"); }
        }

        private static void Next(double seconds = 0, int frames = 0) { _part++; _until = EditorApplication.timeSinceStartup + seconds; _wait = frames; }

        private static void Expect(bool right, string what)
        {
            if (!right) _bad++;
            Debug.Log($"GORGECHECK {(right ? "right" : "WRONG")}: {what}");
        }

        private static void Play()
        {
            Villager head = Roam.Life.Headman;
            switch (_part)
            {
                case 0: Shot("01-words"); Roam.SendMessage("Next"); Next(12); break;
                case 1:
                    Expect(Roam.Purse.Annas == Purse.FirstAnnas && Roam.Gun.Magazine.Total == Purse.FirstCartridges, $"he starts with {Roam.Purse.Annas} annas and {Roam.Gun.Magazine.Total} cartridges");
                    Expect(_game.Herd.Everybody.Count() == 13 && Roam.Wild.Count == 5, $"{_game.Herd.Everybody.Count()} village animals are out, {Roam.Wild.Count} wild ones live round the village");
                    Next();
                    break;
                case 2: Look("Goat", 3.2f, 0.9f); Next(0, 2); break;
                case 3: Shot("02-goat"); Look("Hen", 1.7f, 0.5f); Next(0, 2); break;
                case 4: Shot("03-hen"); Look("Cock", 1.7f, 0.5f); Next(0, 2); break;
                case 5: Shot("04-cock"); Look("Dog", 2.4f, 0.7f); Next(0, 2); break;
                case 6: Shot("05-dog"); Look("Buffalo", 4.4f, 1.4f); Next(0, 2); break;
                case 7: Shot("06-buffalo"); Look("Ghooral", 3.4f, 0.9f); Next(0, 2); break;
                case 8: Shot("07-ghooral"); Look("Kakar", 3.4f, 0.9f); Next(0, 2); break;
                case 9: Shot("08-kakar"); _follow.enabled = true; Beside(Roam.Life.Storeman); Next(1); break;
                case 10: Shot("09-storeman"); Roam.Act(); Next(0.5, 2); break;
                case 11:
                    Shot("10-store");
                    Expect(Roam.Page.Open && Roam.Page.Count == 4, "the store is open");
                    Roam.Page.Choose(2);
                    Expect(!Roam.Purse.HasShotgun, "the shotgun is too dear for 8 annas");
                    Roam.Page.Choose(0);
                    Expect(Roam.Purse.Annas == 4 && Roam.Gun.Magazine.Total == 4, $"two cartridges bought: {Roam.Purse.Annas} annas, {Roam.Gun.Magazine.Total} cartridges");
                    Roam.Page.Close();
                    Beside(head);
                    Next(1);
                    break;
                case 12: Roam.Act(); Next(0.5, 2); break;
                case 13: Shot("11-work"); Roam.Page.Choose(2); Expect(Roam.Job == Work.CarryPost, "he carries the post"); Next(0.5); break;
                case 14: Beside(Roam.Runner); Next(1); break;
                case 15: Shot("12-runner"); Roam.Act(); Beside(head); Next(1); break;
                case 16: Roam.Act(); Expect(Roam.Job == Work.None && Roam.Purse.Annas == 9, $"paid for the post: {Roam.Purse.Annas} annas"); Next(1); break;
                case 17: Roam.Act(); Next(0.5, 2); break;
                case 18: Roam.Page.Choose(1); Expect(Roam.LostGoat != null, "a goat is lost"); Next(0.5, 2); break;
                case 19:
                    Vector2 goat = VillagePlan.Local(Roam.LostGoat.transform.position);
                    PutAt(goat + new Vector2(1.6f, 0.6f), goat);
                    Next(1);
                    break;
                case 20:
                    Shot("13-lost-goat");
                    Roam.Act();
                    Expect(Roam.LostGoat.Friend != null, "the goat follows");
                    Route.Clear();
                    Route.AddRange(new[] { new Vector2(-6f, -52f), new Vector2(-4f, -44f), new Vector2(-4f, 0f), new Vector2(9f, 0f), new Vector2(21f, -1.5f) });
                    Next();
                    break;
                case 21:
                    if (Roam.Job == Work.None) { Stop(); Expect(Roam.Purse.Annas == 15, $"paid for the goat: {Roam.Purse.Annas} annas"); Shot("14-goat-home"); Next(2); }
                    else if (Route.Count == 0) Stop();
                    else if (Vector2.Distance(Me, Route[0]) < 1.5f) { Route.RemoveAt(0); if (Route.Count == 2) Shot("14-goat-behind-him"); }
                    else Towards(Route[0]);
                    break;
                case 22: Beside(head); Next(1); break;
                case 23: Roam.Act(); Next(0.5, 2); break;
                case 24: Roam.Page.Choose(0); Expect(Roam.Job == Work.GuardField, "he guards a field"); PutAt(new Vector2(15f, VillagePlan.FieldMiddle(0) - 3f), new Vector2(20f, VillagePlan.FieldMiddle(0))); Time.timeScale = 2.5f; Next(1); break;
                case 25:
                    if (Roam.Job != Work.None) return;
                    Time.timeScale = 1f;
                    Expect(Roam.Purse.Annas == 23, $"paid for the field: {Roam.Purse.Annas} annas");
                    Next();
                    break;
                case 26: Animals(); break;
                case 27: // he hunts, roasts and eats (SPEC-27)
                    _dead = Roam.Wild.First(w => w.Dead);
                    PutAt(VillagePlan.Local(_dead.transform.position) + new Vector2(1.1f, 0.4f), VillagePlan.Local(_dead.transform.position));
                    Next(1);
                    break;
                case 28: Shot("19-meat"); Roam.Act(); Next(1.6, 2); break;
                case 29: Shot("20-he-kneels"); Next(3.6); break;
                case 30: Expect(Roam.Needs.Raw == 4 && !Roam.Wild.Contains(_dead), $"meat taken: {Roam.Needs.Raw} raw pieces"); PutAt(VillagePlan.Hearth + new Vector2(-1.3f, -1.5f), VillagePlan.Hearth); Next(1.2); break;
                case 31: Roam.Act(); Expect(Roam.Roasting != null, "the meat is over the fire"); Next(3, 2); break;
                case 32: Eye(Roam.Roasting.transform, 2.1f, 1.3f); Next(0, 2); break;
                case 33: Shot("21-roasting-raw"); Next(8, 2); break;
                case 34: Shot("22-roasting-brown"); _follow.enabled = true; Next(5); break;
                case 35:
                    Expect(Roam.Needs.Cooked == 4 && Roam.Needs.Raw == 0, $"roasted: {Roam.Needs.Cooked} pieces");
                    _food = Roam.Needs.Food;
                    Roam.OpenBag();
                    Next(0.4, 2);
                    break;
                case 36: Shot("23-bag"); Roam.Page.Choose(0); Expect(Roam.Needs.Cooked == 3 && Roam.Needs.Food >= Mathf.Min(99f, _food + 30f), $"eaten: food {_food:0} to {Roam.Needs.Food:0}"); Roam.Page.Close(); PutAt(VillagePlan.SpringPlace + new Vector2(0.4f, -2.4f), VillagePlan.SpringPlace); Next(1); break;
                case 37: Shot("24-spring"); Roam.Act(); Next(2.8); break;
                case 38: Expect(Roam.Needs.Water > 98f, $"he drank: water {Roam.Needs.Water:0}"); Next(6); break;
                case 39: // everybody has a word for him
                    if (_step == 0) { _talkers.Clear(); foreach ((Villager v, Duty d) in Roam.Life.OutsideNow) if (d != Duty.Headman && d != Duty.Store) _talkers.Add(v); _step = 1; _kind = 0; }
                    if (_kind >= Mathf.Min(4, _talkers.Count)) { _step = 0; Expect(_talkers.Count >= 3, $"{_talkers.Count} people were outside to talk to"); Next(); break; }
                    if (_step == 1) { if (!_talkers[_kind].Arrived || !_talkers[_kind].gameObject.activeSelf) { _kind++; break; } Beside(_talkers[_kind]); _step = 2; _until = EditorApplication.timeSinceStartup + 0.8; }
                    else if (_step == 2) { Villager who = Roam.Talk.Near(); if (who != null) Roam.Talk.Speak(who); Expect(who != null && Roam.Talk.LastWords.Length > 5, $"{(who ? Talk.Title(Roam.Life.DutyOf(who)) : "nobody")}: {Roam.Talk.LastWords}"); _step = 3; _until = EditorApplication.timeSinceStartup + 1; }
                    else { Shot($"25-talk-{_kind}"); _step = 1; _kind++; }
                    break;
                case 40: // neighbours talk to each other
                    if (_step == 0) { _before = Roam.Talk.ChatsHeard; _step = 1; _until = EditorApplication.timeSinceStartup + 7; PutAt(VillagePlan.Doorstep(3) + new Vector2(0f, -4.5f), VillagePlan.Doorstep(3)); break; }
                    if (_tries == 0) _tries = (int)EditorApplication.timeSinceStartup;
                    if (Roam.Talk.ChatsHeard == _before && EditorApplication.timeSinceStartup < _tries + 25) break;
                    if (Roam.Talk.ChatsHeard == _before) foreach ((Villager v, Duty d) in Roam.Life.OutsideNow) Debug.Log($"GORGECHECK {d} {Vector3.Distance(v.transform.position, _game.Player.position):0.0} m away, arrived {v.Arrived}, {v.Move}, at {VillagePlan.Local(v.transform.position)}");
                    Expect(Roam.Talk.ChatsHeard > _before, $"neighbours talk: {Roam.Talk.LastWords}");
                    Next(0.8);
                    break;
                case 41: Shot("26-neighbours"); _step = 0; _game.Map.ShowLarge(true); Next(0.4, 2); break;
                case 42: Shot("27-map"); _game.Map.ShowLarge(false); Beside(head); Next(1); break;
                case 43: Roam.Act(); Next(0.4, 2); break;
                case 44: Roam.Page.Choose(3); Expect(Roam.Needs.Cooked == 1, $"meat for the village: {Roam.Talk.LastWords}"); Next(1); break;
                case 45: Shot("28-meat-for-pali"); Roam.Restore(new SaveData { roamed = true, food = 0.02f, water = 50f, annas = 7 }); Roam.SendMessage("Next"); Next(7); break;
                case 46: Shot("29-fainted"); Expect(Roam.Hud.Black && Roam.Needs.Food > 55f && Vector2.Distance(Me, VillagePlan.Hearth) < 5f, $"he faints and is fed by the fire: food {Roam.Needs.Food:0}"); Roam.SendMessage("Next"); Next(2); break;
                case 47: Expect(!Roam.Hud.Black, "he goes on"); Beside(head); Next(1); break;
                case 48:
                    Vector3 eye = _game.Player.position + Vector3.up * 1.6f;
                    Fire(new Ray(eye, head.Pose().Heart - eye));
                    Expect(!head.Alive && Roam.Purse.Outlawed, $"a person dies from a shot in the {Roam.LastStrike.Part}, and the day is over");
                    Next(1.8);
                    break;
                case 49: Shot("17-person"); Next(4.5); break;
                case 50:
                    Shot("18-the-doors-are-barred");
                    int before = Roam.Purse.Annas;
                    Roam.Buy(Ware.RifleCartridges);
                    Expect(before == Roam.Purse.Annas, "nothing is sold to him");
                    Finish(_errors == 0 && _bad == 0 && _outside == 0 ? 0 : 1, $"roaming finished with {_errors} errors, {_bad} wrong answers, {_outside} frames with an animal outside the allowed places");
                    break;
            }
        }

        private static readonly string[] Kinds = { "Goat", "Dog", "Hen", "Cock", "Cow", "Buffalo", "Ghooral", "Kakar" };

        /// <summary>Goat, hen, dog and cock: one shot. The large and the wild ones: first a leg, then the heart.</summary>
        private static void Animals()
        {
            if (_kind >= Kinds.Length) { Next(); return; }
            string kind = Kinds[_kind];
            if (_step == 0) { _target = Targets.All.First(t => t.Alive && t.Name == kind && t.Root.gameObject.activeInHierarchy); }
            BodyPose p = _target.Pose();
            int annas = Roam.Purse.Annas;
            if (_step == 0)
            {
                bool leg = _kind >= 4;
                Vector3 at = leg ? Vector3.Lerp(p.RightElbow, p.RightHand, 0.6f) : p.Heart;
                Fire(Clear(at));
                Effect wanted = leg ? Effect.Wounded : kind == "Hen" || kind == "Cock" ? Effect.Falls : Effect.FallsSoon;
                Expect(Roam.LastStrike.Who == _target && Roam.LastStrike.Effect == wanted, $"{kind}: hit in the {Roam.LastStrike.Part}, {Roam.LastStrike.Effect}, {annas - Roam.Purse.Annas} annas paid");
                _step = leg ? 1 : 2;
                _until = EditorApplication.timeSinceStartup + (leg ? 1.2 : 3.6);
            }
            else if (_step == 1)
            {
                Fire(Clear(p.Heart));
                Expect(Roam.LastStrike.Who == _target && Roam.LastStrike.Effect == Effect.Falls, $"{kind}: the second shot, in the {Roam.LastStrike.Part}, {Roam.LastStrike.Effect}");
                _step = 2;
                _until = EditorApplication.timeSinceStartup + 2.4;
            }
            else if (_step == 2)
            {
                Expect(!_target.Alive, $"{kind} is dead");
                Eye(_target.Root, 2.2f + _target.Thick * 2.4f, 1.2f + _target.Thick * 0.5f);
                _step = 3;
                _wait = 2;
            }
            else { Shot($"16-dead-{kind}"); _follow.enabled = true; _kind++; _step = 0; }
        }

        /// <summary>A line to the place from a side where no tree or wall stands between.</summary>
        private static Ray Clear(Vector3 at)
        {
            Transform t = _target.Root;
            foreach (float up in new[] { 0.25f, 0.9f })
                foreach (Vector3 way in new[] { t.right, -t.right })
                {
                    Vector3 side = way * (_target.Thick * 0.5f + 2.2f) + Vector3.up * up;
                    if (!Physics.RaycastAll(at + side, -side, side.magnitude).Any(h => !Targets.All.Any(o => h.transform.IsChildOf(o.Root)))) return new Ray(at + side, -side);
                }
            return new Ray(at + Vector3.up * 2f, Vector3.down);
        }

        /// <summary>The same way as from the gun, without a cartridge.</summary>
        private static void Fire(Ray line) => Roam.SendMessage("Shot", new Ray(line.origin, line.direction.normalized));

        private static void Look(string kind, float away, float up)
        {
            ITarget t = Targets.All.First(a => a.Alive && a.Name == kind && a.Root.gameObject.activeInHierarchy);
            Eye(t.Root, away, up);
        }

        private static void Eye(Transform who, float away, float up)
        {
            _follow.enabled = false;
            Vector3 eye = who.position + (who.right + who.forward * 0.6f).normalized * away;
            eye.y = Mathf.Max(who.position.y, _game.Land.Height(eye.x, eye.z)) + up;
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(who.position + Vector3.up * (up * 0.35f) - eye));
        }

        private static void Beside(Villager v)
        {
            Vector2 fire = VillagePlan.World(VillagePlan.Hearth);
            Vector3 way = v.transform.forward, off = v.transform.position - new Vector3(fire.x, v.transform.position.y, fire.y);
            if (off.magnitude < 3f) way = off.normalized; // not into the fire
            Vector3 at = v.transform.position + way * 1.9f;
            PutAt(VillagePlan.Local(at), VillagePlan.Local(v.transform.position));
        }

        private static void PutAt(Vector2 place, Vector2 looks)
        {
            Vector2 a = VillagePlan.World(place), b = VillagePlan.World(looks);
            float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
            _game.Motor.PutAt(new Vector3(a.x, VillagePlan.Floor(_game.Land, a.x, a.y) + 0.1f, a.y), yaw);
            _follow.Follow(_game.Player, yaw);
        }

        private static void Stop() => _input.SetStick(Vector2.zero);

        private static void Towards(Vector2 place)
        {
            Vector2 w = VillagePlan.World(place);
            float yaw = Mathf.Atan2(w.x - _game.Player.position.x, w.y - _game.Player.position.z) * Mathf.Rad2Deg;
            _follow.Rotate(new Vector2(Mathf.DeltaAngle(_follow.Yaw, yaw), _follow.Pitch - 8f) / _follow.TurnFactor);
            _input.SetStick(Vector2.up);
            if (!_input.RunOn) _input.ToggleRun();
        }

        private static void Shot(string name) => PlayCheck.Capture(name, Folder);

        private static void Finish(int code, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(Active, false);
            Debug.Log($"GORGECHECK {message}");
            EditorApplication.Exit(code);
        }
    }
}
