using System;
using System.Collections.Generic;
using System.IO;
using Kaalvan.App;
using Kaalvan.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kaalvan.Editor
{
    /// <summary>
    /// Plays the gorge on the PC and saves pictures in Logs/GorgeCheck. Run in batch mode without -quit.
    /// It checks that the scene starts, looks right and can be walked. It says nothing about phone speed.
    /// </summary>
    [InitializeOnLoad]
    public static class GorgeCheck
    {
        private const string Active = "Kaalvan.GorgeCheck";
        private const string Folder = "Logs/GorgeCheck";
        private static readonly List<Action> Steps = new List<Action>();
        private static int _step, _errors, _wait;
        private static float _until;
        private static double _deadline, _started;
        private static GorgeBootstrap _game;
        private static Vector3 _from;

        static GorgeCheck()
        {
            if (SessionState.GetBool(Active, false)) Begin();
        }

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
            EditorApplication.update -= Tick;
            Steps.Clear();
            _step = _errors = 0;
            _wait = 5;
            _started = EditorApplication.timeSinceStartup;
            _deadline = _started + 100;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (stack.Contains("UnityEditor.Search")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
            };
            Plan();
            EditorApplication.update += Tick;
        }

        private static void Plan()
        {
            var input = new Func<PlayerInputReader>(() => UnityEngine.Object.FindAnyObjectByType<PlayerInputReader>());
            Steps.Add(() =>
            {
                Debug.Log($"GORGECHECK ready after {EditorApplication.timeSinceStartup - _started:0.0} s");
                _game.SetLevel(2);
                Free(false);
            });
            Steps.Add(() => { Shot("1-start-high"); _game.SetLevel(0); });
            Steps.Add(() => { Shot("2-start-low"); _game.SetLevel(2); BesideTigress(3.6f, 0.75f, 0.3f); });
            Steps.Add(() => { Shot("3-tigress-side"); BesideTigress(1.5f, 0.9f, 2.6f); });
            Steps.Add(() => { Shot("4-tigress-front"); _game.SetLevel(0); BesideTigress(1.5f, 0.9f, 2.6f); });
            Steps.Add(() => { Shot("5-tigress-front-low"); _game.SetLevel(2); BesideTigress(0.7f, 0.8f, 2.0f); });
            Steps.Add(() => { Shot("5b-face"); Look(new Vector3(-12f, 14f, -30f), new Vector3(120f, -45f, 40f)); });
            Steps.Add(() => { Shot("6-gorge"); Look(new Vector3(-6f, 1.7f, 4f), new Vector3(-40f, 4f, 30f)); });
            Steps.Add(() => { Shot("7-uphill"); BesidePlayer(0.35f, 1.6f, 1.25f, 1.5f); });
            Steps.Add(() => { Shot("9-corbett-face"); BesidePlayer(0.9f, 1.2f, 2.6f, 0.95f); });
            Steps.Add(() => { Shot("9b-corbett-front"); _game.SetLevel(0); BesidePlayer(0.9f, 1.2f, 2.6f, 0.95f); });
            Steps.Add(() => { Shot("9c-corbett-front-low"); _game.SetLevel(2); input().SetStick(Vector2.up * 0.4f); _until = Time.time + 2f; });
            Steps.Add(() => { BesidePlayer(2.6f, 1.0f, 0.4f, 0.9f); Shot("10-corbett-walk"); Feet("walking"); input().ToggleCrouch(); _until = Time.time + 1.5f; });
            Steps.Add(() => { BesidePlayer(2.6f, 0.9f, 0.4f, 0.7f); Shot("11-corbett-crouch"); Feet("crouching"); input().ToggleCrouch(); input().ToggleRun(); _until = Time.time + 1.5f; });
            Steps.Add(() => { BesidePlayer(2.8f, 1.0f, 0.4f, 0.9f); Shot("12-corbett-run"); input().ToggleRun(); input().SetStick(Vector2.zero); _until = Time.time + 1f; });
            Steps.Add(() => { Feet("standing"); BesidePlayer(-2.2f, 0.9f, 0.6f, 0.8f); });
            Steps.Add(() => { Shot("13-corbett-stand"); Free(false); _from = _game.Player.position; input().SetStick(Vector2.up); _until = Time.time + 6f; });
            Steps.Add(() =>
            {
                Vector3 now = _game.Player.position;
                Debug.Log($"GORGECHECK walked {Vector3.Distance(_from, now):0.0} m in 6 s; feet {now.y - _game.Land.Height(now.x, now.z):0.00} m above the ground");
                Shot("8-after-walk");
                Finish(_errors > 0 ? 1 : 0, $"finished with {_errors} errors");
            });
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup > _deadline) { Finish(2, "timed out"); return; }
            if (!EditorApplication.isPlaying) return;
            if (_game == null)
            {
                _game = UnityEngine.Object.FindAnyObjectByType<GorgeBootstrap>();
                if (_game == null || !_game.Ready) { _game = null; return; }
            }
            if (_wait-- > 0 || Time.time < _until) return;
            _wait = 5; // a few frames, so plants and camera settle
            try { Steps[_step++](); }
            catch (Exception e) { Debug.LogException(e); Finish(1, "stopped by an exception"); }
        }

        private static void Shot(string name)
        {
            Debug.Log($"GORGECHECK {name}: {_game.PlantsDrawn} plants");
            PlayCheck.Capture(name, Folder);
        }

        private static void Free(bool free) => Camera.main.GetComponent<FollowCamera>().enabled = !free;

        private static void Look(Vector3 from, Vector3 to)
        {
            Free(true);
            from.y += _game.Land.Height(from.x, from.z);
            Camera.main.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - (to.y < -20f ? from : new Vector3(from.x, from.y - _game.Land.Height(from.x, from.z), from.z))));
        }

        private static void BesidePlayer(float side, float up, float ahead, float aim)
        {
            Free(true);
            Transform man = _game.Player;
            Vector3 eye = man.position + man.right * side + man.forward * ahead;
            eye.y = Mathf.Max(man.position.y + up, _game.Land.Height(eye.x, eye.z) + 0.3f);
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(man.position + Vector3.up * aim - eye));
        }

        /// <summary>Height of both ankles above the ground below them; about 0.09 m when a foot stands flat.</summary>
        private static void Feet(string when)
        {
            string text = "";
            foreach (Transform t in _game.Player.GetComponentsInChildren<Transform>())
                if (t.name == "foot_l" || t.name == "foot_r") text += $" {t.name} {t.position.y - _game.Land.Height(t.position.x, t.position.z):0.000}";
            Debug.Log($"GORGECHECK {when}: ankles above ground{text}, speed {_game.Player.GetComponent<PlayerMotor>().CurrentSpeed:0.00}");
        }

        private static void BesideTigress(float side, float up, float ahead)
        {
            Free(true);
            Transform cat = _game.Tigress;
            Vector3 eye = cat.position + cat.right * side + cat.forward * ahead;
            eye.y = Mathf.Max(cat.position.y + up, _game.Land.Height(eye.x, eye.z) + 0.4f);
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(cat.position + Vector3.up * 0.55f + cat.forward * (ahead > 1f ? 0.4f : 0f) - eye));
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
