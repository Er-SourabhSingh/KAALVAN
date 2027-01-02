using System;
using System.IO;
using Kaalvan.App;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kaalvan.Editor
{
    /// <summary>
    /// Plays the whole last hunt on the PC as a player would: runs, crouches, aims over the sights, loads, keeps still, fetches the shotgun.
    /// Pictures go to Logs/HuntCheck. Run in batch mode without -quit. It says nothing about phone speed.
    /// </summary>
    [InitializeOnLoad]
    public static class HuntCheck
    {
        private const string Active = "Kaalvan.HuntCheck", Folder = "Logs/HuntCheck";
        private static GorgeBootstrap _game;
        private static PlayerInputReader _input;
        private static FollowCamera _follow;
        private static HuntStep _seen;
        private static bool _met;
        private static int _beaterSeen;
        private static int _errors, _part, _wait, _shots, _failOnce;
        private static float _until;
        private static Func<Vector3> _target;
        private static double _deadline;

        static HuntCheck()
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
            GorgeBootstrap.First = GameMode.Hunt;
            _deadline = EditorApplication.timeSinceStartup + 1500; // long enough for a slow PC
            _failOnce = 1;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (stack.Contains("UnityEditor.Search")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
            };
            EditorApplication.update += Tick;
        }

        private static LastHunt Hunt => _game.Hunt;
        private static HuntStep Step => Hunt.Course.Step;

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup > _deadline) { Finish(2, $"timed out in {(_game ? Step.ToString() : "start")} part {_part}"); return; }
            if (!EditorApplication.isPlaying) return;
            if (_game == null)
            {
                _game = UnityEngine.Object.FindAnyObjectByType<GorgeBootstrap>();
                if (_game == null || !_game.Ready) { _game = null; return; }
                _input = UnityEngine.Object.FindAnyObjectByType<PlayerInputReader>();
                _follow = Camera.main.GetComponent<FollowCamera>();
                _game.SetLevel(2);
                _wait = 5;
            }
            if (_target != null) AimAt(_target());
            if (_wait-- > 0 || Time.time < _until) return;
            _wait = 0;
            try { Play(); }
            catch (Exception e) { Debug.LogException(e); Finish(1, "stopped by an exception"); }
        }

        private static void Pause(float seconds, int frames = 3) { _until = Time.time + seconds; _wait = frames; }

        private static void Play()
        {
            if (Step != _seen) { _seen = Step; _part = 0; _target = null; Debug.Log($"GORGECHECK hunt {Time.time:000.0} s: {Step}; {Hunt.Gun.Magazine.Total} cartridges, {Distance:0} m to the tigress, task \"{Hunt.Hud.TaskText}\""); }
            switch (Step)
            {
                case HuntStep.TooEarly:
                    if (_part == 0) { Shot("01-words"); Hunt.SendMessage("Next"); Next(2f); }
                    else if (_part == 1) { Shot("02-start"); Side(1.5f, 1.2f, 0.9f, 1.05f); Next(0f, 1); }
                    else if (_part == 2) { Shot("03-carried"); _follow.enabled = true; Next(); }
                    else if (_part == 3) { Look(new Vector3(1f, 2.6f, -5f), new Vector3(3f, -0.5f, 12f), new Vector2(106f, -136f)); Next(0f, 1); }
                    else if (_part == 4) { Shot("04-stream"); Next(); }
                    else Towards(LastHunt.Cover, true);
                    break;
                case HuntStep.Cover:
                    if (_part == 0) { _input.SetStick(Vector2.zero); if (!_input.CrouchOn) _input.ToggleCrouch(); Turn(50f, 2f); Next(1f); }
                    else if (_part == 1) { Shot("05-cover"); Vector2 far = Middle(); Turn(Mathf.Atan2(far.x, far.y) * Mathf.Rad2Deg, -4f); Next(0.4f, 2); }
                    else if (_part == 2) { Camera.main.fieldOfView = 30f; Shot("05a-beaters-seen"); Camera.main.fieldOfView = 58f; Turn(50f, 2f); Hunt.Gun.SeenFromOutside = true; Hunt.Gun.SetAim(true); Next(0.8f); }
                    else if (_part == 3) { Side(1.3f, 1.0f, 0.8f, 0.9f); Next(0f, 1); }
                    else if (_part == 4) { Shot("05b-aims-right"); Clean("menu"); Side(-1.1f, 1.1f, 1.0f, 0.95f); Next(0f, 1); }
                    else if (_part == 5) { Shot("05c-aims-left"); Hunt.Gun.SeenFromOutside = false; _follow.enabled = true; Hunt.Gun.SetAim(false); Next(); }
                    break;
                case HuntStep.TurnedBack:
                    if (_part == 0) { Zoom(_game.Folk.Beater(_beaterSeen++ % 2 == 0 ? 6 : 12)); Next(0f, 1); return; }
                    if (_part == 1) { Shot("05d-beaters-" + _beaterSeen); Camera.main.fieldOfView = 58f; _follow.enabled = true; Hunt.Gun.SetAim(true); Next(); }
                    _target = () => Hunt.Cat.Pose().Heart;
                    if (_part == 2 && Hunt.Cat.Arrived && Distance < 115f) { Shot("06-far"); Next(); }
                    break;
                case HuntStep.SheStops:
                    _target = () => Hunt.Cat.Pose().Heart;
                    if (_part == 0 && Hunt.Cat.CurrentSpeed > 6f && Distance < 75f) { Shot("07-breaks-out"); Next(); }
                    if (_part == 1 && Hunt.Cat.Arrived) Next(1.2f);
                    else if (_part == 2) { Shot("08-stops"); Bare("08b-without-gun"); Fire(); Next(0f, 1); }
                    else if (_part == 3) { Shot("09-fired"); Next(5f); }
                    break;
                case HuntStep.SheTurns:
                    _target = () => Hunt.Cat.Pose().Heart;
                    if (_failOnce > 0) { if (Hunt.Cat.Arrived && _part == 0) { _part = 1; Shot("10-first-try-lost"); Hunt.Gun.SetAim(false); } }
                    else if (_part == 0) { if (!Hunt.Gun.Aiming) Hunt.Gun.SetAim(true); if (Distance < 22f && Hunt.Cat.Arrived) Next(1f); }
                    else if (_part == 1) { Shot("11-she-turns"); Bare("11b-without-gun"); Next(); }
                    else if (_part < 40) { Fire(); _part++; Pause(1.3f); }
                    break;
                case HuntStep.EmptyRifle:
                    _target = () => Hunt.Cat.Pose().Heart;
                    if (_part == 0) Next(3f);
                    else if (_part == 1) { Shot("12-do-not-move"); Hunt.Gun.SetAim(false); Next(1f); }
                    else if (_part == 2) { BesideCat(2.4f, 0.7f, 1.6f); Next(0f, 1); }
                    else if (_part == 3) { Shot("13-threat"); _follow.enabled = true; Hunt.Gun.Magazine.Load(); while (Hunt.Gun.Magazine.Fire()) Hunt.Gun.Magazine.Load(); Next(); }
                    break;
                case HuntStep.TheRock:
                    if (_part == 0) { if (_input.CrouchOn) _input.ToggleCrouch(); Next(); }
                    else if (!Hunt.Gun.HasShotgun) { Transform t = _game.Folk.Tahsildar.transform; float near = Vector3.Distance(t.position, _game.Player.position); if (near < 6f && _part == 1) { View(t, 0.5f, 1.5f, 2.3f, 1.25f); Next(0f, 1); return; } if (_part == 2) { Shot("13b-tahsildar"); _follow.enabled = true; _part = 1; _met = true; } if (_met || near >= 6f) Towards(LastHunt.ShotgunPlace, true); }
                    else if (_part == 1) { _input.SetStick(Vector2.zero); Side(-1.4f, 1.3f, 1.2f, 1.1f); Next(0.2f, 2); }
                    else if (_part == 2) { Shot("14-shotgun"); _follow.enabled = true; Next(); }
                    else if (_part == 3) { Towards(LastHunt.RockPlace, true); if (Distance < 9.5f) { _input.SetStick(Vector2.zero); BesideCat(4.5f, 0.6f, 2.5f); Next(0.3f, 2); } }
                    else if (_part == 4) { Shot("15-on-the-rock"); _follow.enabled = true; Hunt.Gun.SetAim(true); Next(); }
                    else { _target = () => Hunt.Cat.Pose().Chest; if (_part == 5) Next(1.5f); else if (_part == 6) { Shot("16-last-shot"); Next(); } else { Fire(); Pause(1.4f); } }
                    break;
                case HuntStep.Silence:
                    if (_part == 0) Next(3f);
                    else if (_part == 1) { Hunt.Gun.SetAim(false); BesideCat(4.5f, 0.9f, 2.5f); Next(0f, 1); }
                    else if (_part == 2) { Shot("17-silence"); _follow.enabled = true; Next(5.5f); }
                    else if (_part == 3) { Vector3 p = _game.Folk.Tahsildar.transform.position; Turn(Mathf.Atan2(p.x - _game.Player.position.x, p.z - _game.Player.position.z) * Mathf.Rad2Deg, 6f); Next(0.4f, 2); }
                    else if (_part == 4) { Shot("17b-they-come"); Debug.Log($"GORGECHECK {_game.Folk.OnTheRidge} beaters, {_game.Folk.CameDown} men came down"); Next(9f); }
                    else { Shot("18-ending"); Finish(_errors > 0 || Hunt.Retries != 1 ? 1 : 0, $"hunt finished with {_errors} errors, {Hunt.Retries} retry (1 planned), {_shots} shots, {_game.Body.Steps} footsteps heard"); }
                    break;
                case HuntStep.Charge:
                    if (_part == 0) { _failOnce--; Next(0.5f); }
                    else if (_part == 1 && Hunt.Hud.Black) { Shot("10b-charge-black"); Next(); }
                    break;
            }
        }

        private static void Next(float seconds = 0f, int frames = 0) { _part++; Pause(seconds, frames); }
        private static float Distance => Vector3.Distance(_game.Player.position, Hunt.Cat.Position);

        private static void Fire()
        {
            int before = Hunt.Gun.Magazine.Total;
            Ray line = Hunt.Gun.Line;
            float off = HitRules.Near(line.origin, line.direction, Hunt.Cat.Pose().Heart, Hunt.Cat.Pose().Heart);
            if (Hunt.Gun.Magazine.Loaded == 0 && Hunt.Gun.Magazine.CanLoad) { Hunt.Gun.Load(); Pause(5.2f); Debug.Log("GORGECHECK loading"); return; }
            if (!Hunt.Gun.Aiming) { Hunt.Gun.SetAim(true); return; }
            Hunt.Gun.Fire();
            if (Hunt.Gun.Magazine.Total == before) return;
            _shots++;
            Debug.Log($"GORGECHECK shot at {Distance:0} m, line {off * 100f:0} cm from the heart: {Hunt.LastHit}");
        }

        /// <summary>Turns the view so that the bullet's line, not the sights, goes through the point: a good shooter aims low.</summary>
        private static void AimAt(Vector3 point)
        {
            Vector3 way = point - Hunt.Gun.Line.origin;
            Vector3 now = Quaternion.LookRotation(Hunt.Gun.Line.direction).eulerAngles, wanted = Quaternion.LookRotation(way).eulerAngles;
            float factor = 0.4f / Mathf.Max(_follow.TurnFactor, 0.01f);
            _follow.Rotate(new Vector2(Mathf.DeltaAngle(now.y, wanted.y), Mathf.DeltaAngle(wanted.x, now.x)) * factor);
        }

        private static void Turn(float yaw, float pitch) => _follow.Rotate(new Vector2(Mathf.DeltaAngle(_follow.Yaw, yaw), _follow.Pitch - pitch) / _follow.TurnFactor);

        private static Vector3 _last;
        private static float _lastTime, _asideUntil, _aside = -1f;

        private static void Towards(Vector2 place, bool run)
        {
            Vector3 gap = new Vector3(place.x, 0f, place.y) - _game.Player.position;
            Turn(Mathf.Atan2(gap.x, gap.z) * Mathf.Rad2Deg, 8f);
            // Stopped by something solid: one or two steps to the side, as a person would do, first right, then left.
            Vector3 here = _game.Player.position;
            if ((here - _last).magnitude > 0.5f) { _last = here; _lastTime = Time.time; }
            if (Time.time - _lastTime > 0.7f && Time.time > _asideUntil)
            {
                _aside = -_aside;
                _asideUntil = Time.time + 1.1f;
                _lastTime = Time.time + 1.1f;
                string by = "";
                foreach (Collider c in Physics.OverlapCapsule(here + Vector3.up * 0.3f, here + Vector3.up * 1.5f, 0.6f)) if (!c.transform.IsChildOf(_game.Player)) by += $"{c.name} ({c.GetType().Name}) ";
                Debug.Log($"GORGECHECK stopped at {here} on the way to {place} by {by}");
            }
            _input.SetStick(Time.time < _asideUntil ? new Vector2(_aside, 0.1f) : Vector2.up);
            if (run && !_input.RunOn) _input.ToggleRun();
        }

        private static void Shot(string name) => PlayCheck.Capture(name, Folder);

        /// <summary>A picture without buttons, for the menu.</summary>
        private static void Clean(string name)
        {
            Canvas[] all = UnityEngine.Object.FindObjectsByType<Canvas>();
            foreach (Canvas c in all) c.enabled = false;
            Shot(name);
            foreach (Canvas c in all) c.enabled = true;
        }

        /// <summary>The same view with the gun away and a cube on the heart: shows what the gun hides.</summary>
        private static void Bare(string name)
        {
            var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mark.transform.position = Hunt.Cat.Pose().Heart;
            mark.transform.localScale = Vector3.one * 0.4f;
            Vector3 away = Hunt.Gun.Gun.position;
            Hunt.Gun.Gun.position += Vector3.down * 5f;
            Shot(name);
            Hunt.Gun.Gun.position = away;
            Debug.Log($"GORGECHECK {name}: feet {Hunt.Cat.Position}, heart {Hunt.Cat.Pose().Heart}, eye {Camera.main.transform.position}, move {Hunt.Cat.Moves.Move}");
            UnityEngine.Object.DestroyImmediate(mark);
        }

        /// <summary>As through a field glass, from where the player is.</summary>
        private static void Zoom(Transform who)
        {
            _follow.enabled = false;
            Hunt.Gun.enabled = true;
            Transform eye = Camera.main.transform;
            Vector3 from = who.position + (_game.Player.position - who.position).normalized * 14f;
            from.y = Mathf.Max(from.y, _game.Land.Height(from.x, from.z) + 1.7f);
            eye.SetPositionAndRotation(from, Quaternion.LookRotation(who.position + Vector3.up - from));
        }

        private static Vector2 Middle()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < _game.Folk.OnTheRidge; i++) sum += _game.Folk.Beater(i).position - _game.Player.position;
            return new Vector2(sum.x, sum.z);
        }

        private static void Side(float side, float up, float ahead, float aim) => View(_game.Player, side, up, ahead, aim);
        private static void BesideCat(float side, float up, float ahead) => View(Hunt.Cat.transform, side, up, ahead, 0.4f);

        private static void View(Transform who, float side, float up, float ahead, float aim)
        {
            _follow.enabled = false;
            Vector3 eye = who.position + who.right * side + who.forward * ahead;
            eye.y = Mathf.Max(who.position.y + up, _game.Land.Height(eye.x, eye.z) + 0.3f);
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(who.position + Vector3.up * aim - eye));
        }

        private static void Look(Vector3 from, Vector3 to, Vector2 place)
        {
            _follow.enabled = false;
            Vector3 p = _game.Land.Point(place.x, place.y);
            Camera.main.transform.SetPositionAndRotation(p + from, Quaternion.LookRotation(to - from));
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
