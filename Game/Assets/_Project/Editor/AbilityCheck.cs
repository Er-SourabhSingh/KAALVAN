using System;
using System.IO;
using Kaalvan.App;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Village;
using Kaalvan.Gameplay.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kaalvan.Editor
{
    /// <summary>
    /// Tries what SPEC-24 adds: menu, saving, map, border, solid trees, jump, climbing, houses. Pictures go to Logs/AbilityCheck.
    /// Run in batch mode without -quit. It uses its own save folder.
    /// </summary>
    [InitializeOnLoad]
    public static class AbilityCheck
    {
        private const string Active = "Kaalvan.AbilityCheck", Folder = "Logs/AbilityCheck";
        private static GorgeBootstrap _game, _old;
        private static PlayerInputReader _input;
        private static FollowCamera _follow;
        private static int _part, _wait, _errors, _failed;
        private static float _until, _began, _ground, _top;
        // Runs on in a pause, but never faster than the game. On a slow PC one frame can take 1.5 s, and the game then moves on only 0.33 s.
        private static float _clock;
        private static int _frame;
        private static readonly Vector2 Oak = new Vector2(-24f, -9.5f);
        private static double _deadline;
        private static Trunk _tree;
        private static Vector3 _saved;

        static AbilityCheck()
        {
            if (SessionState.GetBool(Active, false)) Begin();
        }

        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            foreach (string f in Directory.GetFiles(Folder, "save.json*")) File.Delete(f);
            EditorSceneManager.OpenScene(GorgeSetup.ScenePath);
            SessionState.SetBool(Active, true);
            Begin();
            EditorApplication.EnterPlaymode();
        }

        private static void Begin()
        {
            SaveGame.Folder = Path.GetFullPath(Folder);
            GorgeBootstrap.First = GameMode.Menu;
            _deadline = EditorApplication.timeSinceStartup + 2400;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (stack.Contains("UnityEditor.Search")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
            };
            EditorApplication.update += Tick;
        }

        private static PlayerMotor Motor => _game.Motor;
        private static Vector2 Me => VillagePlan.Local(Motor.Position);

        private static void Expect(bool good, string what)
        {
            if (!good) _failed++;
            Debug.Log($"GORGECHECK {(good ? "ok    " : "FAILED")} {what}");
        }

        private static int _side;
        private static Vector2 Way(int side) => side switch { 0 => Vector2.left, 1 => Vector2.up, 2 => Vector2.right, _ => Vector2.down };

        private static void Next(float seconds = 0f, int frames = 0) { _part++; _until = _clock + seconds; _wait = frames; }
        private static void Shot(string name) => PlayCheck.Capture(name, Folder);

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup > _deadline) { Finish(2, $"abilities timed out in part {_part}"); return; }
            if (!EditorApplication.isPlaying) return;
            if (_frame != Time.frameCount) { _frame = Time.frameCount; _clock += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime); }
            if (_game == null)
            {
                _game = UnityEngine.Object.FindAnyObjectByType<GorgeBootstrap>();
                if (_game == null) return;
                _wait = 5;
            }
            if (_part >= 5 && !_game.Ready) return;
            if (_part >= 5 && (_input == null || _follow == null))
            {
                _input = UnityEngine.Object.FindAnyObjectByType<PlayerInputReader>();
                _follow = Camera.main.GetComponent<FollowCamera>();
            }
            if (_wait-- > 0 || _clock < _until) return;
            _wait = 0;
            try { Play(); }
            catch (Exception e) { Debug.LogException(e); Finish(1, "abilities stopped by an exception"); }
        }

        private static void Play()
        {
            switch (_part)
            {
                case 0: Expect(_game.Menu != null && !_game.Ready, "the game opens in the menu"); Shot("01-menu"); _game.Menu.ShowChapters(); Next(0f, 3); break;
                case 1: Shot("02-chapters"); _game.Menu.Back(); _game.Menu.ShowSettings(); Next(0f, 3); break;
                case 2: Shot("03-settings"); Next(); break;
                case 3: Expect(!SaveGame.CanContinue, "nothing to continue at first"); GorgeBootstrap.First = GameMode.Village; Reload(); break;
                case 4: if (_game == _old || !_game.Ready) return; _old = null; Next(); break;
                case 5: Expect(SaveGame.CanContinue && SaveGame.Now.mission == (int)GameMode.Village, "a new mission is saved at once"); _game.SetLevel(SystemInfo.systemMemorySize < 6000 ? 0 : 2); _game.Doors.SendMessage("Next"); Next(2.4f); break;

                // jump
                case 6: _ground = _top = Motor.Position.y; Turn(new Vector2(-20f, 0f), 6f); _input.SetStick(Vector2.up); Next(1.2f); break;
                case 7: _ground = _top = Motor.Position.y; _input.PressJump(); _began = Time.time; Next(); break;
                case 8:
                    if (Motor.Position.y > _top) { _top = Motor.Position.y; }
                    if (Time.time - _began > 0.2f && _began > 0f) { Side(2.6f, 0.9f); _began = -98f; return; }
                    if (_began == -98f) { _began = -97f; return; }
                    if (_began == -97f) { Shot("04-jump"); _follow.enabled = true; _began = -99f; return; }
                    if (_began < 0f && Motor.Grounded) { Expect(_top - _ground > 0.35f, $"he jumps {_top - _ground:0.00} m high"); _input.SetStick(Vector2.zero); Next(0.4f); }
                    break;

                // a tree stops him, then he climbs it
                case 9: Put(Oak + new Vector2(-4f, 0f)); Turn(Oak, 5f); _input.SetStick(Vector2.up); Next(2.6f); break;
                case 10:
                    _tree = Obstacles.TreeNear(Motor.Position, 1.6f);
                    Expect(Motor.TreeInReach != null && Me.x < Oak.x + 0.2f, "a trunk stops him");
                    _input.SetStick(Vector2.zero);
                    Next(0.4f);
                    break;
                case 11: Shot("05-at-the-tree"); _game.UsePlace(); _input.SetStick(Vector2.up); Next(2f); break;
                case 12: Side(2.8f, 1.1f); Next(0f, 2); break;
                case 13: Expect(Motor.Tree != null && Motor.Climbed > 0.8f, $"he climbs, {Motor.Climbed:0.0} m"); Shot("06-climbs"); Next(0.35f); break;
                case 14: Side(2.8f, 1.1f, 80f); Next(0f, 2); break;
                case 15: Shot("07-climbs-side"); _follow.enabled = true; Next(); break;
                case 16: if (!Motor.Perched) return; _input.SetStick(Vector2.zero); Next(1.2f); break;
                case 17: Side(3.4f, 1.0f, 40f); Next(0f, 2); break;
                case 18: Shot("08-in-the-fork"); Expect(Obstacles.Within(Motor.Position, -0.2f) == false, "he is not inside the stem"); _follow.enabled = true; Turn(new Vector2(20f, -40f), 14f); _game.Doors.Gun.SetAim(true); Next(0.9f); break;
                case 19: { Transform h = Kaalvan.Gameplay.Animals.FourLegs.Bone(Motor.transform, "head"); Vector3 e = Motor.transform.InverseTransformPoint(Camera.main.transform.position); Debug.Log($"GORGECHECK head {Motor.transform.InverseTransformPoint(h.position):0.00}, eye {e:0.00}, crouching {Motor.Crouching}, yaw {Motor.transform.eulerAngles.y:0} to {_follow.Yaw:0}"); } Expect(_game.Doors.Gun.Aiming && Motor.Position.y > _tree.Foot.y + 2.4f, $"he aims from {Motor.Position.y - _tree.Foot.y:0.0} m up"); Shot("09-aims-from-the-tree"); _game.Doors.Gun.SetAim(false); Next(0.5f); break;
                case 20: _game.UsePlace(); Next(); break;
                case 21: if (Motor.Tree != null) return; Next(0.6f); break;
                case 22: Expect(Mathf.Abs(Motor.Position.y - _game.Land.Height(Motor.Position.x, Motor.Position.z)) < 0.4f, "he is down again"); Next(); break;

                // houses
                case 23: Put(new Vector2(18f, 4.2f)); Turn(new Vector2(18f, 9f), 4f); Next(0.8f); break;
                case 24: _game.UsePlace(); Next(2.2f); break;
                case 25: Expect(_game.Doors.Life.Guest < 0, "a barred door stays closed"); _input.SetStick(Vector2.up); Next(1.5f); break;
                case 26: Expect(Me.y < 6.2f, "nobody walks through a closed door"); Shot("10-barred"); _input.SetStick(Vector2.zero); _game.Doors.Life.Mood.Set(60f); Put(new Vector2(10.5f, 4.2f)); Turn(new Vector2(10.5f, 9f), 4f); Next(0.6f); break;
                case 27: _game.UsePlace(); Next(2.6f); break;
                case 28: Expect(_game.Doors.Life.DoorOpen(0), "the door opens for him"); _input.SetStick(Vector2.up * 0.7f); Next(); break;
                case 29: if (Me.y < 9.2f) { if (_clock - _until > 7f) { Expect(false, $"he cannot get in, at {Me}"); Next(); } return; } _input.SetStick(Vector2.zero); Expect(true, $"he is in the room at {Me}, floor {Motor.Position.y:0.00}"); Next(0.8f); break;
                case 30: Expect(_game.Doors.Life.InTheRoom > 0, $"{_game.Doors.Life.InTheRoom} of the family in the room"); Shot("11-in-the-room"); _follow.Rotate(new Vector2(120f, 0f)); Next(0.6f); break;
                case 31: Shot("12-in-the-room"); Turn(new Vector2(10.5f, 0f), 6f); _input.SetStick(Vector2.up * 0.7f); Next(3.2f); break;
                case 32: Expect(Me.y < 5.4f, $"he walks out again, at {Me}"); _input.SetStick(Vector2.zero); Next(); break;

                // map
                case 33: Put(new Vector2(-20f, 0f)); Turn(new Vector2(16f, 0f), 6f); Next(1f); break;
                case 34: Shot("13-small-map"); _game.Map.ShowLarge(true); Next(0.3f, 3); break;
                case 35: Expect(Time.timeScale == 0f && _game.Map.Goal() != null, "the large map stops the game and shows the goal"); Shot("14-large-map"); _game.Map.ShowLarge(false); Next(); break;

                // border
                case 36: { float yaw = 270f + 90f * _side; Vector2 w = VillagePlan.Middle + Way(_side) * 129f; _input.SetStick(Vector2.zero); Motor.PutAt(_game.Land.Point(w.x, w.y) + Vector3.up * 0.2f, yaw); _follow.Rotate(new Vector2(Mathf.DeltaAngle(_follow.Yaw, yaw), 0f)); _input.SetStick(Vector2.up); if (!_input.RunOn) _input.ToggleRun(); Next(3f); break; }
                case 37: { float far = Vector2.Dot(new Vector2(Motor.Position.x, Motor.Position.z) - VillagePlan.Middle, Way(_side)); Expect(far < 133f && Motor.AtTheEnd, $"he cannot leave the land in the {(_side == 0 ? "west" : _side == 1 ? "north" : _side == 2 ? "east" : "south")}, {far:0.0} m from its middle"); if (_side == 0) Shot("15-border"); _input.SetStick(Vector2.zero); if (++_side < 4) _part = 35; Next(); break; }

                // pause, save, continue
                case 38: Put(new Vector2(-15f, 0f)); _game.Pause.Show(true); Next(0.3f, 3); break;
                case 39: Shot("16-pause"); _game.Pause.Show(false); Next(0.5f); break;
                case 40: _game.Doors.Restore(new SaveData { step = (int)VillageStep.Harvest, fields = 3, headman = true, woman = true, fear = 38f, cartridges = 2 }); Next(1f); break;
                case 41: _saved = Motor.Position; _game.Save(); SaveGame.Forget(); Expect(SaveGame.CanContinue && SaveGame.Now.fields == 3, "the saved file is read again"); GorgeBootstrap.First = GameMode.Village; GorgeBootstrap.GoOn = true; Reload(); break;
                case 42: if (_game == _old || !_game.Ready) return; _old = null; Next(2.5f); break;
                case 43:
                    VillageCourse c = _game.Doors.Course;
                    Expect(c.Step == VillageStep.Harvest && c.FieldsCut == 3 && _game.Doors.Life.Wheat.Standing(2) == 0f && _game.Doors.Life.Wheat.Standing(3) > 0.9f, $"continue: {c.Step}, {c.FieldsCut} fields cut");
                    Expect(Vector3.Distance(_saved, Motor.Position) < 1f && _game.Doors.Gun.Magazine.Total == 2, $"continue: {Vector3.Distance(_saved, Motor.Position):0.00} m from the saved place, {_game.Doors.Gun.Magazine.Total} cartridges");
                    Shot("17-continued");
                    Next();
                    break;
                default: Finish(_failed + _errors > 0 ? 1 : 0, $"abilities finished with {_errors} errors, {_failed} failed"); break;
            }
        }

        private static void Reload()
        {
            _old = _game;
            _game = null;
            _input = null;
            _follow = null;
            _part++;
            // The old scene is still there for a moment.
            UnityEngine.Object.DestroyImmediate(_old.gameObject);
            GorgeBootstrap.BackToMenu();
            _until = _clock + 1f;
        }

        private static void Put(Vector2 p)
        {
            _input.SetStick(Vector2.zero);
            Vector2 w = VillagePlan.World(p);
            Motor.PutAt(new Vector3(w.x, VillagePlan.Floor(_game.Land, w.x, w.y) + 0.15f, w.y), 0f);
        }

        private static void Turn(Vector2 to, float pitch)
        {
            Vector2 w = VillagePlan.World(to);
            float yaw = Mathf.Atan2(w.x - Motor.Position.x, w.y - Motor.Position.z) * Mathf.Rad2Deg;
            _follow.Rotate(new Vector2(Mathf.DeltaAngle(_follow.Yaw, yaw), _follow.Pitch - pitch) / _follow.TurnFactor);
        }

        /// <summary>Looks at him from the side.</summary>
        private static void Side(float away, float up, float turn = 60f)
        {
            _follow.enabled = false;
            Vector3 at = Motor.Position + Vector3.up * up, from = at + Quaternion.Euler(0f, Motor.transform.eulerAngles.y + 180f + turn, 0f) * Vector3.forward * away + Vector3.up * 0.4f;
            Camera.main.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        }

        private static void Finish(int code, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(Active, false);
            Debug.Log($"GORGECHECK {message}");
            EditorApplication.Exit(code);
        }
    }
}
