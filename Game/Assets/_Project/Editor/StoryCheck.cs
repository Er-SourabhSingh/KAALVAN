using System;
using System.IO;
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
    /// Plays every told mission (SPEC-28) from the first step to the end and on into the next one. The player is put at each place, so
    /// this checks the steps and the places, not how the walk feels. Option: -taleFrom N -taleTo N. Pictures go to Logs/StoryCheck.
    /// </summary>
    [InitializeOnLoad]
    public static class StoryCheck
    {
        private const string Active = "Kaalvan.StoryCheck", Folder = "Logs/StoryCheck";
        private static GorgeBootstrap _game;
        private static int _number, _part, _last, _step, _errors, _bad, _wait, _shots;
        private static double _deadline, _stepSince, _until, _lastTick, _hang, _hangOf;
        private static bool _seen, _ending, _resumed;

        static StoryCheck()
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

        private static int Option(string name, int otherwise)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i > 0 ? int.Parse(args[i + 1]) : otherwise;
        }

        private static void Begin()
        {
            SaveGame.Folder = Path.GetFullPath(Folder);
            _number = Option("-taleFrom", 0);
            _last = Option("-taleTo", 13);
            GorgeBootstrap.Telling = _number;
            GorgeBootstrap.TellingPart = _part = 0;
            GorgeBootstrap.First = GameMode.Story;
            _step = -1;
            _deadline = EditorApplication.timeSinceStartup + 1800; // long enough for a slow PC
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (stack.Contains("UnityEditor.Search")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) { _errors++; if (_errors < 6) Debug.Log("GORGECHECK error: " + text); }
            };
            EditorApplication.update += Tick;
        }

        private static void Expect(bool right, string what)
        {
            if (!right) _bad++;
            Debug.Log($"GORGECHECK {(right ? "right" : "WRONG")}: {what}");
        }

        private static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            // A slow PC can stop for a minute in one frame. That is not a step that hangs, so one frame counts as one second at most.
            double gap = _lastTick > 0 ? now - _lastTick : 0;
            _lastTick = now;
            if (_hangOf != _stepSince) { _hangOf = _stepSince; _hang = 0; }
            _hang += Math.Min(gap, 1);
            if (gap > 10 && _game != null) Debug.Log($"GORGECHECK one frame took {gap:0} s in mission {_number}, step {_step}");
            if (now > _deadline) { Finish(2, $"timed out in mission {_number}, step {_step}"); return; }
            if (!EditorApplication.isPlaying) return;
            if (_game == null)
            {
                _game = UnityEngine.Object.FindAnyObjectByType<GorgeBootstrap>();
                if (_game == null || !_game.Ready) { _game = null; return; }
                _game.SetLevel(1);
                Time.timeScale = 4f;
                _step = -1;
                _ending = _seen = _counted = false;
                _view = _wrongs = 0;
                _shots = 0;
                if (_game.Story == null || _game.Story.Tale.Number != _number || _game.Story.Tale.Part != _part) { Finish(1, $"mission {_number}, part {_part} did not start"); return; }
                Debug.Log($"GORGECHECK mission {_number}: {Missions.All[_number].Title}");
                _until = now + 1;
                return;
            }
            if (_wait-- > 0 || now < _until) return;
            _wait = 0;
            try { Play(now); }
            catch (Exception e) { Debug.LogException(e); Finish(1, "stopped by an exception"); }
        }

        private static void Play(double now)
        {
            Teller s = _game.Story;
            if (_ending && Tales.Of(_number, _part + 1) != null)
            {
                _part++;
                Expect(SaveGame.Now.part == _part && SaveGame.Now.step == 0 && SaveGame.CanContinue, $"mission {_number} is saved at the start of part {_part}");
                Time.timeScale = 1f;
                GorgeBootstrap.StartMission(_number, _part);
                _game = null;
                _until = now + 0.3;
                return;
            }
            if (_ending)
            {
                _part = 0;
                Expect(Array.IndexOf(SaveGame.Now.finished, _number) >= 0, $"mission {_number} is finished and saved");
                if (_number >= _last) { Finish(_errors > 0 || _bad > 0 ? 1 : 0, $"stories done: {_errors} errors, {_bad} wrong"); return; }
                do _number++; while (Missions.All[_number].Mode != GameMode.Story);
                Time.timeScale = 1f;
                GorgeBootstrap.StartMission(_number);
                _game = null;
                _until = now + 0.3;
                return;
            }
            if (s.Over) { _ending = true; _until = now + 2.2; return; }
            if (s.Hud.Black) { if (s.Step == _step || s.Now.What == Do.Card || !_seen) { _seen = true; s.SendMessage("Next"); } _until = now + 0.4; return; }
            Beat b = s.Now;
            if (s.Step != _step)
            {
                _step = s.Step;
                _stepSince = now;
                if (b.What == Do.Card) return;
                Vector2 me = new Vector2(_game.Motor.Position.x, _game.Motor.Position.z);
                Vector3 to = Target(s, b);
                Debug.Log($"GORGECHECK   {_number}.{_step} {b.What} \"{b.Task}\" {Vector2.Distance(me, new Vector2(to.x, to.z)):0} m away");
                Beside(to, b.What == Do.Talk ? 1.9f : 0.6f);
                _until = now + 0.5;
                return;
            }
            if (_hang > 45) { Expect(false, $"mission {_number} hangs in step {_step} ({b.What})"); Finish(1, "a step hangs"); return; }
            if (b.What == Do.Talk && now - _stepSince < 0.9 || b.What == Do.Look && now - _stepSince < 0.9)
            {
                if (_wait == 0 && File.Exists($"{Folder}/{_number:00}-{_step}.png") == false) { PlayCheck.Capture($"{_number:00}-{_step}", Folder); _until = now + 0.2; }
            }
            if (b.What == Do.Look && b.Sign != Kaalvan.Gameplay.Signs.Sign.None && _photographed != _number * 100 + _step) { Photograph(s, b, now); return; }
            if (b.What == Do.Order)
            {
                if (_wrongs++ == 0) { s.Pick(2); Expect(s.Step == _step && !s.Failed, "a wrong order costs nothing"); _until = now + 0.5; return; }
                if (_wrongs == 2) PlayCheck.Capture($"{_number:00}-order", Folder);
                s.Pick(Mathf.Min(_wrongs - 2, b.Words.Length - 1));
                _until = now + 0.3;
                return;
            }
            if (b.What == Do.Talk || b.What == Do.Look) { s.Act(); if (now - _stepSince > 6 && Vector3.Distance(Target(s, b), _game.Motor.Position) > 3f) { Beside(Target(s, b), 1.7f); } _until = now + 0.3; }
            else if (b.What == Do.Stay && !_resumed && now - _stepSince > 3) { _resumed = true; PlayCheck.Capture($"{_number:00}-{_step}-night", Folder); }
            else if (b.What == Do.Shoot) Kill(s, now);
        }

        private static void Kill(Teller s, double now)
        {
            if (s.Tale.Martini) { LongShot(s, now); return; }
            foreach (KakarBrain g in s.Game)
            {
                if (g.Dead) continue;
                Quarry q = g.GetComponent<Quarry>();
                Vector3 heart = q.Pose().Heart, from = heart + g.transform.right * 2.5f;
                if (q.Alive) { s.SendMessage("Shot", new Ray(from, (heart - from).normalized)); _shots++; }
                break;
            }
            _until = now + 0.8;
        }

        private static int _photographed = -1, _wrongs, _view;

        /// <summary>A sign (SPEC-30): is it free, and how does it look from where the player stands and from close by?</summary>
        private static void Photograph(Teller s, Beat b, double now)
        {
            _stepSince = now;
            var follow = Camera.main.GetComponent<Kaalvan.Gameplay.Player.FollowCamera>();
            Vector2 at = s.Where(b);
            Vector3 on = new Vector3(at.x, s.Signs.Ground(at.x, at.y), at.y);
            if (_view++ == 0)
            {
                Beside(on, 1.7f);
                float near = Vector2.Distance(new Vector2(_game.Motor.Position.x, _game.Motor.Position.z), at);
                Expect(near < 3.6f, $"{b.Sign}: LOOK can be offered, {near:0.0} m");
                Expect(!Kaalvan.Gameplay.World.Obstacles.Within(on, 0.2f), $"{b.Sign}: no tree or rock on it");
                float worst = 0f;
                foreach (MeshFilter f in s.Signs.GetComponentsInChildren<MeshFilter>())
                    if (f.name == b.Sign + " flat")
                        foreach (Vector3 v in f.sharedMesh.vertices) { Vector3 p = f.transform.TransformPoint(v); worst = Mathf.Max(worst, Mathf.Abs(p.y - s.Signs.Ground(p.x, p.z))); }
                Expect(worst < 0.02f, $"{b.Sign}: {worst * 100f:0.0} cm from the ground at most");
                _until = now + 0.5;
                return;
            }
            if (_view == 2)
            {
                PlayCheck.Capture($"sign-{_number:00}-{b.Sign}-far", Folder);
                Time.timeScale = 1f;
                s.Act();
                _looked = Time.time;
                return;
            }
            if (Time.time - _looked < 1.6f) return; // the view bends down
            PlayCheck.Capture($"sign-{_number:00}-{b.Sign}-near", Folder);
            Expect(s.Step == _step && !follow.enabled, $"{b.Sign}: the view is close to it");
            Time.timeScale = 4f;
            _view = 0;
            _photographed = _number * 100 + _step;
            if (!_counted) { _counted = true; Expect(s.Signs.Triangles <= 5000, $"{s.Signs.Triangles} triangles in the signs of mission {_number}"); }
        }

        private static bool _counted;
        private static float _looked;
        private static bool _clear, _photo, _smoky, _gone, _side;
        private static double _lay;
        private static int _rounds;
        private static double _firedAt;

        /// <summary>The shot over the valley with the real gun (SPEC-29): lie down, look over the sights, fire, load.</summary>
        private static void LongShot(Teller s, double now)
        {
            _until = now + 0.1;
            Time.timeScale = 1f;
            _stepSince = now; // three slow shots take longer than other steps
            var follow = Camera.main.GetComponent<Kaalvan.Gameplay.Player.FollowCamera>();
            PlayerMotor me = _game.Motor;
            if (!me.Prone)
            {
                Vector2 rest = Kaalvan.Gameplay.Gorge.Valley.Rest;
                if (Vector2.Distance(new Vector2(me.Position.x, me.Position.z), rest) > 2f) Beside(new Vector3(rest.x, 0f, rest.y), 1f);
                else { s.Act(); _lay = now; }
                _until = now + 0.5;
                return;
            }
            KakarBrain target = null;
            foreach (KakarBrain g in s.Game) if (!g.Dead && (target == null || g.GetComponent<Quarry>().Hurt)) target = g;
            if (target == null) return;
            if (now - _lay < 2.5) return; // until he really lies there
            if (!_clear)
            {
                Expect(Vector3.Angle(_game.Player.GetChild(0).up, _game.Motor.transform.forward) < 40f, "his body lies along the ground");
                _clear = true;
                Vector3 eye = me.Position + me.transform.rotation * new Vector3(0.05f, Gunman.LyingEye, 0.45f);
                foreach (KakarBrain g in s.Game)
                {
                    Vector3 heart = g.GetComponent<Quarry>().Pose().Heart;
                    bool hit = Physics.Linecast(eye, heart, out RaycastHit h) && !h.transform.IsChildOf(g.transform);
                    Expect(!hit, $"the line over the valley is free, {Vector3.Distance(eye, heart):0} m" + (hit ? $"; {h.transform.name} at {h.distance:0} m" : ""));
                }
                PlayCheck.Capture("04-lying", Folder);
                follow.enabled = false;
                Transform eyes = Camera.main.transform, body = me.transform;
                eyes.position = body.position + body.right * 2.6f + Vector3.up * 0.9f - body.forward * 0.3f;
                eyes.LookAt(body.position + Vector3.up * 0.25f - body.forward * 0.2f);
                _until = now + 0.5;
                return;
            }
            if (!_side)
            {
                _side = true;
                PlayCheck.Capture("04-side", Folder);
                follow.enabled = true;
                _until = now + 0.3;
                return;
            }
            if (_rounds == 1 && !_smoky && now - _firedAt > 0.9) { _smoky = true; PlayCheck.Capture("04-smoke", Folder); }
            if (_rounds == 1 && _smoky && !_gone && now - _firedAt > 2.6) { _gone = true; PlayCheck.Capture("04-after", Folder); }
            if (s.Gun.Loading || now - _firedAt < 3) return;
            if (s.Gun.Magazine.Loaded == 0) { s.Gun.Load(); return; }
            if (!s.Gun.Aiming) { s.Gun.SetAim(true); _until = now + 0.6; return; }
            Vector3 to = target.GetComponent<Quarry>().Pose().Heart, line = s.Gun.Line.direction, way = to - Camera.main.transform.position;
            float yaw = Mathf.DeltaAngle(Yaw(line), Yaw(way)), pitch = Pitch(way) - Pitch(line);
            follow.Rotate(new Vector2(yaw, pitch) / follow.TurnFactor);
            if (target.Speed > 0.2f || Vector3.Angle(line, way) > 0.035f) { _until = now + 0.02; return; }
            if (!_photo) { _photo = true; PlayCheck.Capture("04-sights", Folder); _until = now + 0.2; return; }
            s.Gun.Fire();
            _rounds++;
            _firedAt = now;
            if (_rounds == 1)
            {
                Expect(s.Gun.Magazine.Loaded == 0, "the rifle holds one cartridge");
            }
            Debug.Log($"GORGECHECK   shot {_rounds}, {way.magnitude:0} m, {s.Gun.Magazine.Total} left");
            foreach (KakarBrain g in s.Game) Expect(Vector3.Distance(g.transform.position, me.Position) < 260f, "the ghooral stay within reach");
        }

        private static float Yaw(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        private static float Pitch(Vector3 v) => Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;

        private static Vector3 Target(Teller s, Beat b)
        {
            if (b.What == Do.Talk)
            {
                Villager who = b.Who == "Headman" ? s.Life.Headman : (Villager)typeof(Teller).GetMethod("Who", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, new object[] { b.Who });
                return who.transform.position;
            }
            Vector2 g = b.What == Do.Spot || b.What == Do.Shoot && s.Tale.Martini ? Kaalvan.Gameplay.Gorge.Valley.Rest : s.Where(b); // not among the ghooral
            return new Vector3(g.x, 0f, g.y);
        }

        private static void Beside(Vector3 at, float away)
        {
            Vector3 p = at + Quaternion.Euler(0f, 200f, 0f) * Vector3.forward * away;
            float ground = _game.Story.Tale.Area == Area.Pali ? VillagePlan.Floor(_game.Land, p.x, p.z) : _game.Land.Height(p.x, p.z);
            float yaw = Mathf.Atan2(at.x - p.x, at.z - p.z) * Mathf.Rad2Deg;
            _game.Motor.PutAt(new Vector3(p.x, ground + 0.15f, p.z), yaw);
            var follow = Camera.main.GetComponent<Kaalvan.Gameplay.Player.FollowCamera>();
            follow.Follow(_game.Motor.transform, yaw);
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
