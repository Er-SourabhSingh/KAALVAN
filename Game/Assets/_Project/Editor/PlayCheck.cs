using System;
using System.IO;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kaalvan.Editor
{
    /// <summary>
    /// Plays the scene on the PC, walks a little and saves pictures in Logs/PlayCheck.
    /// Run in batch mode without -quit. It checks that the game starts and moves; it does not test Android.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayCheck
    {
        private const string Active = "Kaalvan.PlayCheck";
        private const string Folder = "Logs/PlayCheck";
        private static int _step;
        private static int _errors;
        private static float _next = 2f;
        private static Vector3 _from;
        private static double _deadline;

        static PlayCheck()
        {
            if (SessionState.GetBool(Active, false)) Begin();
        }

        private static void Begin()
        {
            EditorApplication.update -= Tick;
            _deadline = EditorApplication.timeSinceStartup + 240;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (stack.Contains("UnityEditor.Search")) return; // Unity's own search index, not the game
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
            };
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            EditorSceneManager.OpenScene(ProjectSetup.ScenePath);
            SessionState.SetBool(Active, true);
            Begin(); // Unity 6.7 may enter Play mode without reloading scripts
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup > _deadline) { Finish(2, "timed out"); return; }
            if (!EditorApplication.isPlaying || Time.timeSinceLevelLoad < _next) return;
            try { Step(); }
            catch (Exception e) { Debug.LogException(e); Finish(1, "stopped by an exception"); }
        }

        private static void Step()
        {
            var input = UnityEngine.Object.FindAnyObjectByType<PlayerInputReader>();
            var herd = UnityEngine.Object.FindAnyObjectByType<Herd>();
            Transform player = input.transform;
            switch (_step++)
            {
                case 0:
                    Capture("1-start");
                    _from = player.position;
                    input.SetStick(Vector2.up);
                    _next = Time.timeSinceLevelLoad + 4f;
                    break;
                case 1:
                    Debug.Log($"PLAYCHECK jogged {Vector3.Distance(_from, player.position):0.0} m in 4 s, height {player.position.y:0.0}");
                    Capture("2-after-jog");
                    input.SetStick(Vector2.zero);
                    PlaceNearHerd(player, herd, 22f);
                    _next = Time.timeSinceLevelLoad + 1.5f;
                    break;
                case 2:
                    Debug.Log($"PLAYCHECK nearest deer {herd.NearestDistance():0.0} m, awareness {herd.HighestAwareness():0.00}");
                    Capture("3-herd");
                    Finish(_errors > 0 ? 1 : 0, $"finished with {_errors} errors");
                    break;
            }
        }

        private static void PlaceNearHerd(Transform player, Herd herd, float distance)
        {
            var body = player.GetComponent<CharacterController>();
            Vector3 centre = new Vector3(herd.Centre.x, 0f, herd.Centre.y);
            Vector3 away = (new Vector3(player.position.x, 0f, player.position.z) - centre).normalized;
            Vector3 target = centre + away * distance + Vector3.up * 200f;
            body.enabled = false;
            if (Physics.Raycast(target, Vector3.down, out RaycastHit hit, 400f)) target = hit.point + Vector3.up * 0.2f;
            player.position = target;
            body.enabled = true;
            float yaw = Quaternion.LookRotation(-away).eulerAngles.y;
            Camera.main.GetComponent<FollowCamera>().Follow(player, yaw);
        }

        internal static void Capture(string name, string folder = Folder)
        {
            Camera camera = Camera.main;
            var target = new RenderTexture(1560, 720, 24);
            camera.targetTexture = target;
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>())
            {
                if (!canvas.isRootCanvas) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.2f;
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"{folder}/{name}.png", picture.EncodeToPNG());
        }

        private static void Finish(int code, string message)
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(Active, false);
            Debug.Log($"PLAYCHECK {message}");
            EditorApplication.Exit(code);
        }
    }
}
