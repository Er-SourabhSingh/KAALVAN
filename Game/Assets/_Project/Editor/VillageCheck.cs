using System;
using System.IO;
using Kaalvan.App;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Village;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kaalvan.Editor
{
    /// <summary>
    /// Plays "Closed Doors" on the PC as a player would, then photographs the village at fear 90, 50 and 10.
    /// Pictures go to Logs/VillageCheck. Run in batch mode without -quit. It says nothing about phone speed.
    /// </summary>
    [InitializeOnLoad]
    public static class VillageCheck
    {
        private const string Active = "Kaalvan.VillageCheck", OnlyLooks = "Kaalvan.VillageLooks", Folder = "Logs/VillageCheck";
        private static GorgeBootstrap _game;
        private static PlayerInputReader _input;
        private static FollowCamera _follow;
        private static VillageStep _seen = (VillageStep)(-1);
        private static int _errors, _part, _wait, _left, _walls, _most, _trunks;
        private static float _until;
        private static bool _looks, _ran, _wentOn;
        private static int _aimed;
        private static double _deadline;

        static VillageCheck()
        {
            if (SessionState.GetBool(Active, false)) Begin();
        }

        public static void Run() => Start(false);

        /// <summary>Only the pictures at the three fear values; about a minute.</summary>
        public static void Looks() => Start(true);

        private static void Start(bool looks)
        {
            Directory.CreateDirectory(Folder);
            EditorSceneManager.OpenScene(GorgeSetup.ScenePath);
            SessionState.SetBool(Active, true);
            SessionState.SetBool(OnlyLooks, looks);
            Begin();
            EditorApplication.EnterPlaymode();
        }

        private static void Begin()
        {
            _looks = SessionState.GetBool(OnlyLooks, false);
            GorgeBootstrap.First = GameMode.Village;
            _deadline = EditorApplication.timeSinceStartup + (_looks ? 600 : 1800); // long enough for a slow PC
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (stack.Contains("UnityEditor.Search")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors++;
            };
            EditorApplication.update += Tick;
        }

        private static ClosedDoors Mission => _game.Doors;
        private static VillageLife Life => _game.Doors.Life;
        private static VillageStep Step => Mission.Course.Step;
        private static Vector2 Me => VillagePlan.Local(_game.Player.position);

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup > _deadline) { if (_game) Shot("99-timeout"); Finish(2, $"timed out in {(_game ? Step.ToString() : "start")} part {_part}, at {(_game ? Me : Vector2.zero)}"); return; }
            if (!EditorApplication.isPlaying) return;
            if (_game == null)
            {
                _game = UnityEngine.Object.FindAnyObjectByType<GorgeBootstrap>();
                if (_game == null || !_game.Ready) { _game = null; return; }
                _input = UnityEngine.Object.FindAnyObjectByType<PlayerInputReader>();
                _follow = Camera.main.GetComponent<FollowCamera>();
                _game.SetLevel(2);
                if (_aimed == 3) { _part = 0; _wentOn = Step == VillageStep.Evening && Life.Headman.Alive; Debug.Log($"GORGECHECK went on from {Step}, the headman is alive: {Life.Headman.Alive}"); }
                _wait = 5;
            }
            foreach (Villager v in Life.Everybody)
                if (!VillagePlan.Free(VillagePlan.Local(v.transform.position)) && _walls++ < 6) Debug.Log($"GORGECHECK {v.Kind} is outside the allowed places at {VillagePlan.Local(v.transform.position)}");
            foreach (Kaalvan.Gameplay.Animals.Beast b in _game.Herd.Everybody)
                if (!VillagePlan.Free(VillagePlan.Local(b.transform.position)) && _walls++ < 6) Debug.Log($"GORGECHECK {b.name} is outside the allowed places at {VillagePlan.Local(b.transform.position)}");
            foreach (Villager v in Life.Everybody)
                if (!v.Arrived && Kaalvan.Gameplay.World.Obstacles.Within(v.transform.position, 0.1f)) _trunks++;
            if (_wait-- > 0 || Time.time < _until) return;
            _wait = 0;
            try { if (_looks) Look(); else Play(); }
            catch (Exception e) { Debug.LogException(e); Finish(1, "stopped by an exception"); }
        }

        private static void Next(float seconds = 0f, int frames = 0) { _part++; _until = Time.time + seconds; _wait = frames; }

        private static void Play()
        {
            if (Step != _seen)
            {
                _seen = Step;
                _part = 0;
                Debug.Log($"GORGECHECK village {Time.time:000.0} s: {Step}, fear {Life.Mood.Fear:0}, {Life.Outside} outside, {Mission.Course.FieldsCut} fields, task \"{Mission.Hud.TaskText}\"");
            }
            switch (Step)
            {
                case VillageStep.Arrival:
                    if (_part == 0) { Shot("01-words"); Mission.SendMessage("Next"); Next(2.2f); }
                    else if (_part == 1) { Shot("02-arrival"); Next(); }
                    else Towards(new Vector2(9f, 0f), true);
                    break;
                case VillageStep.Fire:
                    if (_part == 0) { Stop(); Turn(new Vector2(20f, 7f), 2f); Next(1f, 2); }
                    else if (_part == 1) { Shot("03-closed"); Next(); }
                    else if (Vector2.Distance(Me, VillagePlan.Hearth) > 2f) Towards(VillagePlan.Hearth, false);
                    else if (_part == 2) { Stop(); Next(0.5f, 2); }
                    else { Shot("04-hearth"); Mission.Act(); Next(1f); }
                    break;
                case VillageStep.Doors:
                    if (_part == 0) { Eye(new Vector2(13.6f, -1.6f), 1.1f, VillagePlan.Hearth, 0.4f); Next(1f, 2); }
                    else if (_part == 1) { Shot("05-fire"); _follow.enabled = true; Turn(new Vector2(18f, 7f), 4f); Next(); }
                    else if (_part == 2 && Life.Called > 0) Next(3.2f);
                    else if (_part == 3) { Shot("06-first-door"); Next(); }
                    break;
                case VillageStep.Listening:
                    Villager who = Mission.Course.HeardHeadman ? Life.Witness : Life.Headman;
                    Vector2 there = VillagePlan.Local(who.transform.position);
                    if (_part == 0 || _part == 3)
                    {
                        if (_part == 3 && !Mission.Course.HeardHeadman) return;
                        if (Vector2.Distance(Me, there) > 2.2f) { Towards(there, false); return; }
                        Stop();
                        Mission.Act();
                        Next(2.5f);
                    }
                    else if (_part == 1 || _part == 4) { Vector2 side = (Me - there).normalized; Eye(there + side * 1.7f + new Vector2(side.y, -side.x) * 0.9f, 1.5f, there, 1.35f); Next(0f, 2); }
                    else if (_part == 2 || _part == 5) { Shot(_part == 2 ? "07-headman" : "08-woman"); _follow.enabled = true; Next(); }
                    break;
                case VillageStep.Harvest: Harvest(); break;
                case VillageStep.Alarm:
                    if (_part == 0) { Shot("12-alarm"); Next(2.5f); }
                    else if (_part == 1) { Villager v = Life.Witness; Vector2 p = VillagePlan.Local(v.transform.position); Eye(p + new Vector2(3.5f, -1.5f), 1.6f, p, 1f); Next(0f, 2); }
                    else if (_part == 2) { Shot("13-they-stand-together"); _follow.enabled = true; Next(); }
                    // Down the lane, then along the last field: the walls between the fields are too high to climb.
                    else if (_part == 3) { Towards(new Vector2(-4f, Me.y), true); if (Mathf.Abs(Me.x + 4f) < 1f) Next(); }
                    else if (_part == 4) { Towards(new Vector2(-4f, -48.5f), true); if (Me.y < -47.5f) Next(); }
                    else if (_part == 5) { Towards(VillagePlan.ForestEdge, true); if (Vector2.Distance(Me, VillagePlan.ForestEdge) < 5f) { Stop(); Next(); } }
                    else if (_part == 6) { Turn(VillagePlan.ForestEdge + new Vector2(6f, -22f), 4f); Next(1f); }
                    else if (_part == 7) { Shot("14-forest-edge"); Next(); }
                    break;
                case VillageStep.Evening:
                    if (_part == 0) { Next(3f); return; }
                    if (Me.x > 5f && Me.y > -4.5f) { if (_part < 9) { _part = 9; Stop(); } }
                    else if (Me.x > -2f && Me.y < -4.5f) Towards(new Vector2(-4f, Me.y), true);
                    else if (Me.y < -1.5f) Towards(new Vector2(-4f, 0f), true);
                    else Towards(new Vector2(9f, 0f), true);
                    if (_part == 9) { Next(6f); }
                    else if (_part == 10) { Shot("16-evening"); Next(); }
                    else if (_part > 10)
                    {
                        Vector2 head = VillagePlan.Local(Life.Headman.transform.position);
                        if (Vector2.Distance(Me, head) > 2.2f) Towards(head, false);
                        else if (_aimed == 0) { Stop(); Turn(head, 3f); Mission.Gun.SetAim(true); _aimed = 1; Next(1.2f); }
                        else if (_aimed == 1)
                        {
                            // He shoots the headman: the story stops and goes on from the last saved step (R-25.20).
                            Mission.Gun.Fire();
                            Debug.Log($"GORGECHECK rifle at the headman: hit {Mission.LastStrike.Part}, {Mission.LastStrike.Effect}, story stopped {Mission.Failed}");
                            _aimed = Mission.Failed ? 2 : 0;
                            Next(6.5f);
                        }
                        else if (_aimed == 2)
                        {
                            Shot("18-shot-a-person");
                            _aimed = 3;
                            Mission.SendMessage("Next"); // the scene is loaded again
                            _game = null;
                        }
                        else { Stop(); Mission.Act(); }
                    }
                    break;
                case VillageStep.End:
                    if (_part == 0) Next(4f);
                    else
                    {
                        Shot("17-end");
                        bool good = _errors == 0 && _walls == 0 && _trunks == 0 && _left == 1 && _wentOn;
                        Finish(good ? 0 : 1, $"village finished with {_errors} errors, {_walls} frames with somebody outside the allowed places, {_trunks} inside a trunk, left alone {_left} time (1 planned), most people at work {_most}, fear {Life.Mood.Fear:0}");
                    }
                    break;
            }
        }

        private static void Harvest()
        {
            int field = Mission.Course.Field;
            _most = Mathf.Max(_most, Life.AtWork);
            var stand = new Vector2(field == 1 ? -4f : 15f, VillagePlan.FieldMiddle(field) - 3f);
            if (_part == 0) // to the field by the lane
            {
                if (Me.y > -4.5f && Me.x > 0f) Towards(new Vector2(-4f, 0f), true);
                else if (Mathf.Abs(Me.y - stand.y) > 1.5f && Me.x > -2f) Towards(new Vector2(-4f, Me.y), true);
                else if (Mathf.Abs(Me.y - stand.y) > 1.2f) Towards(new Vector2(-4f, stand.y), true);
                else if (Vector2.Distance(Me, stand) > 1.2f) Towards(stand, true);
                else { Stop(); Turn(new Vector2(20f, VillagePlan.FieldMiddle(field)), 6f); Next(); }
            }
            else if (field == 0 && _part == 1 && Life.AtWork >= 4) { Next(2f); }
            else if (field == 0 && _part == 2) { Shot("09-guard"); Eye(new Vector2(8f, VillagePlan.FieldMiddle(0) - 3.3f), 1.5f, new Vector2(16f, VillagePlan.FieldMiddle(0)), 0.7f); Next(0f, 2); }
            else if (field == 0 && _part == 3) { Shot("10-reapers"); _follow.enabled = true; Next(); }
            else if (field == 1 && !_ran && _part == 1 && Life.AtWork >= 3) Next();
            else if (field == 1 && !_ran && _part == 2) // he walks away once: they must run
            {
                Towards(new Vector2(-55f, 0f), true);
                if (Mission.Course.Working) return;
                _ran = true;
                _left++;
                Stop();
                Turn(new Vector2(8f, 0f), 3f);
                Shot("11-they-run");
                _part = 0;
            }
            else if (_part >= 1 && field != _shown && Mission.Course.Working) { _shown = field; if (field > 1) _part = 0; }
            if (_part >= 1 && Vector2.Distance(Me, stand) > 6f && _part != 2) _part = 0;
        }

        private static int _shown;

        private static readonly float[] Fears = { 90f, 50f, 10f };

        private static void Look()
        {
            int n = _part / 10, k = _part % 10;
            if (n == 0 && k == 0) { Mission.SendMessage("Next"); }
            if (n >= Fears.Length) { Finish(_errors > 0 ? 1 : 0, $"looks finished with {_errors} errors, {_walls} frames with somebody outside the allowed places"); return; }
            string name = $"fear-{Fears[n]:00}-";
            switch (k)
            {
                case 0: Life.Jump(Fears[n]); if (n > 0) Life.Fire.Light(); if (n == 1) Life.Reap(0); Hide(false); Next(n == 0 ? 3f : 26f); return;
                case 1: Eye(new Vector2(-12f, -7f), 3.6f, new Vector2(18f, 4f), 2f); break;
                case 2: Shot(name + "a-path"); Eye(new Vector2(9f, -2.6f), 1.65f, new Vector2(24f, 5.5f), 1.5f); break;
                case 3: Shot(name + "b-yard"); Eye(new Vector2(18.6f, 1.6f), 1.6f, new Vector2(18f, 6.4f), 1.45f); break;
                case 4: Shot(name + "c-door"); Eye(new Vector2(46f, -34f), 4f, new Vector2(18f, 2f), 3f); break;
                case 5: Shot(name + "d-fields"); Eye(new Vector2(14f, -26f), 1.6f, new Vector2(20f, -6f), 3.2f); break;
                case 6: Shot(name + "e-walls"); Eye(new Vector2(-33f, 0f), 1.7f, new Vector2(-38f, 5f), 0.9f); break;
                case 7: Shot(name + "f-spring"); Eye(new Vector2(13f, 24.5f), 7.5f, new Vector2(27f, 36f), 3f); break;
                case 8: Shot(name + "g-upper"); if (n == 1) Eye(new Vector2(41.4f, -0.6f), 1.5f, new Vector2(45f, 2.9f), 0.8f); else if (n == 2) Eye(new Vector2(34.6f, 28.6f), 1.5f, new Vector2(38.4f, 31.2f), 0.8f); else Eye(new Vector2(-80f, -62f), 26f, new Vector2(18f, 8f), 2f); break;
                case 9: Shot(name + "h-far"); break;
            }
            Next(0f, 3);
        }

        private static void Hide(bool shown) { foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>()) c.enabled = shown; }

        private static void Stop() => _input.SetStick(Vector2.zero);

        private static void Turn(Vector2 to, float pitch)
        {
            Vector2 w = VillagePlan.World(to);
            float yaw = Mathf.Atan2(w.x - _game.Player.position.x, w.y - _game.Player.position.z) * Mathf.Rad2Deg;
            _follow.Rotate(new Vector2(Mathf.DeltaAngle(_follow.Yaw, yaw), _follow.Pitch - pitch) / _follow.TurnFactor);
        }

        private static void Towards(Vector2 place, bool run)
        {
            Turn(place, 8f);
            _input.SetStick(Vector2.up);
            if (run != _input.RunOn) _input.ToggleRun();
        }

        private static void Eye(Vector2 from, float up, Vector2 to, float aim)
        {
            _follow.enabled = false;
            Vector2 a = VillagePlan.World(from), b = VillagePlan.World(to);
            Vector3 eye = new Vector3(a.x, VillagePlan.Floor(_game.Land, a.x, a.y) + up, a.y), at = new Vector3(b.x, VillagePlan.Floor(_game.Land, b.x, b.y) + aim, b.y);
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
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
