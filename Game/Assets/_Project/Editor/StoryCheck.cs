using System;
using System.IO;
using Kaalvan.App;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.People;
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
        private static int _number, _last, _step, _errors, _bad, _wait, _shots;
        private static double _deadline, _stepSince, _until;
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
            GorgeBootstrap.First = GameMode.Story;
            _step = -1;
            _deadline = EditorApplication.timeSinceStartup + 540;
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
            if (now > _deadline) { Finish(2, $"timed out in mission {_number}, step {_step}"); return; }
            if (!EditorApplication.isPlaying) return;
            if (_game == null)
            {
                _game = UnityEngine.Object.FindAnyObjectByType<GorgeBootstrap>();
                if (_game == null || !_game.Ready) { _game = null; return; }
                _game.SetLevel(1);
                Time.timeScale = 4f;
                _step = -1;
                _ending = _seen = false;
                _shots = 0;
                if (_game.Story == null || _game.Story.Tale.Number != _number) { Finish(1, $"mission {_number} did not start"); return; }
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
            if (_ending)
            {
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
            if (now - _stepSince > 45) { Expect(false, $"mission {_number} hangs in step {_step} ({b.What})"); Finish(1, "a step hangs"); return; }
            if (b.What == Do.Talk && now - _stepSince < 0.9 || b.What == Do.Look && now - _stepSince < 0.9)
            {
                if (_wait == 0 && File.Exists($"{Folder}/{_number:00}-{_step}.png") == false) { PlayCheck.Capture($"{_number:00}-{_step}", Folder); _until = now + 0.2; }
            }
            if (b.What == Do.Talk || b.What == Do.Look) { s.Act(); if (now - _stepSince > 6 && Vector3.Distance(Target(s, b), _game.Motor.Position) > 3f) { Beside(Target(s, b), 1.7f); } _until = now + 0.3; }
            else if (b.What == Do.Stay && !_resumed && now - _stepSince > 3) { _resumed = true; PlayCheck.Capture($"{_number:00}-{_step}-night", Folder); }
            else if (b.What == Do.Shoot) Kill(s, now);
        }

        private static void Kill(Teller s, double now)
        {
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

        private static Vector3 Target(Teller s, Beat b)
        {
            if (b.What == Do.Talk)
            {
                Villager who = b.Who == "Headman" ? s.Life.Headman : (Villager)typeof(Teller).GetMethod("Who", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(s, new object[] { b.Who });
                return who.transform.position;
            }
            Vector2 g = s.Ground(b.At);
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
