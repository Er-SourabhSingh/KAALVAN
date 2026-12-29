using System;
using Kaalvan.Core;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.Tracking;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Everything on screen: touch controls, objective, print details, herd mood, pause and result.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private const float InfoSeconds = 6f;

        private PlayerInputReader _input;
        private PlayerInteractor _interactor;
        private HerdMission _mission;
        private Herd _herd;

        private TouchStick _stick;
        private TouchLook _look;
        private TapButton _interact;
        private GameObject _infoPanel, _menu;
        private Text _objective, _info, _mood, _runLabel, _interactLabel, _menuTitle, _menuBody, _stats;
        private TapButton _resume;
        private float _infoTimer, _moodTimer, _statsTimer, _worstFrame;
        private int _frames;
        private string _moodText;
        private bool _runShown;

        public event Action RestartAsked;

        public void Initialise(PlayerInputReader input, PlayerInteractor interactor, HerdMission mission, Herd herd)
        {
            _input = input;
            _interactor = interactor;
            _mission = mission;
            _herd = herd;
            Build();
            _interactor.CurrentChanged += ShowInteraction;
            _mission.StepChanged += ShowStep;
            ShowStep(_mission.Step);
        }

        public void ShowPrint(Footprint print)
        {
            _info.text = print.Describe();
            _infoPanel.SetActive(true);
            _infoTimer = InfoSeconds;
        }

        private void Build()
        {
            RectTransform canvas = UiFactory.Canvas("HUD");
            canvas.SetParent(transform, false);
            RectTransform safe = UiFactory.Rect("Safe", canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();

            // Order matters: later parts are on top and receive touches first.
            RectTransform lookArea = UiFactory.Rect("LookArea", safe, new Vector2(0.4f, 0f), Vector2.one);
            UiFactory.Paint(lookArea, Color.clear, false, true);
            _look = lookArea.gameObject.AddComponent<TouchLook>();
            _look.Initialise(_input);

            RectTransform stickArea = UiFactory.Rect("StickArea", safe, Vector2.zero, new Vector2(0.4f, 1f));
            UiFactory.Paint(stickArea, Color.clear, false, true);
            RectTransform ring = UiFactory.Box("Ring", stickArea, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 300f);
            UiFactory.Paint(ring, new Color(1f, 1f, 1f, 0.18f), true);
            RectTransform knob = UiFactory.Box("Knob", ring, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 120f);
            UiFactory.Paint(knob, new Color(1f, 1f, 1f, 0.55f), true);
            _stick = stickArea.gameObject.AddComponent<TouchStick>();
            _stick.Initialise(_input, ring, knob, 150f);

            var bottomRight = new Vector2(1f, 0f);
            UiFactory.Button("RUN", safe, bottomRight, new Vector2(-60f, 60f), Vector2.one * 190f, true, out _runLabel)
                .Tapped += _input.ToggleRun;
            UiFactory.Button("JUMP", safe, bottomRight, new Vector2(-280f, 60f), Vector2.one * 170f, true, out _)
                .Tapped += _input.PressJump;
            _interact = UiFactory.Button("Examine", safe, bottomRight, new Vector2(-150f, 290f), new Vector2(300f, 140f), false, out _interactLabel);
            _interact.Tapped += _interactor.InteractWithCurrent;
            _interact.gameObject.SetActive(false);
            UiFactory.Button("II", safe, Vector2.one, new Vector2(-40f, -30f), Vector2.one * 120f, true, out _)
                .Tapped += () => SetPaused(true);

            var top = new Vector2(0.5f, 1f);
            _objective = UiFactory.Label(UiFactory.Box("Objective", safe, top, new Vector2(0f, -30f), new Vector2(1100f, 60f)), "", 40, TextAnchor.UpperCenter);
            _mood = UiFactory.Label(UiFactory.Box("Mood", safe, top, new Vector2(0f, -90f), new Vector2(900f, 50f)), "", 32, TextAnchor.UpperCenter);
            _stats = UiFactory.Label(UiFactory.Box("Stats", safe, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(420f, 40f)), "", 26, TextAnchor.UpperLeft);
            _stats.gameObject.SetActive(Debug.isDebugBuild);

            RectTransform info = UiFactory.Box("Info", safe, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(720f, 190f));
            UiFactory.Paint(info, new Color(0.12f, 0.1f, 0.07f, 0.8f));
            _info = UiFactory.Label(UiFactory.Rect("Text", info, Vector2.zero, Vector2.one), "", 36, TextAnchor.MiddleCenter);
            _infoPanel = info.gameObject;
            _infoPanel.SetActive(false);

            RectTransform menu = UiFactory.Rect("Menu", canvas, Vector2.zero, Vector2.one);
            UiFactory.Paint(menu, new Color(0.04f, 0.06f, 0.05f, 0.6f), false, true);
            var middle = Vector2.one * 0.5f;
            _menuTitle = UiFactory.Label(UiFactory.Box("Title", menu, middle, new Vector2(0f, 220f), new Vector2(1500f, 110f)), "", 76, TextAnchor.MiddleCenter);
            _menuBody = UiFactory.Label(UiFactory.Box("Body", menu, middle, new Vector2(0f, 85f), new Vector2(1300f, 140f)), "", 38, TextAnchor.MiddleCenter);
            _resume = UiFactory.Button("Resume", menu, middle, new Vector2(-230f, -120f), new Vector2(400f, 140f), false, out _);
            _resume.Tapped += () => SetPaused(false);
            UiFactory.Button("Start again", menu, middle, new Vector2(230f, -120f), new Vector2(400f, 140f), false, out _)
                .Tapped += () => RestartAsked?.Invoke();
            _menu = menu.gameObject;
            _menu.SetActive(false);
        }

        private void Update()
        {
            if (_mission == null) return;
            // Android's Back button arrives as Escape.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !_mission.Finished)
                SetPaused(!_menu.activeSelf);

            if (_infoTimer > 0f && (_infoTimer -= Time.deltaTime) <= 0f) _infoPanel.SetActive(false);
            if (_runShown != _input.RunOn)
            {
                _runShown = _input.RunOn;
                _runLabel.text = _runShown ? "RUN\nON" : "RUN";
            }
            UpdateMood();
            UpdateStats();
        }

        private void UpdateMood()
        {
            _moodTimer -= Time.deltaTime;
            if (_moodTimer > 0f) return;
            _moodTimer = 0.2f;
            float level = _herd.HighestAwareness();
            string text = _herd.NearestDistance() > 45f ? ""
                : level >= 1f ? "The herd is running!"
                : level >= 0.7f ? "Herd: very nervous. Stop!"
                : level >= 0.4f ? "Herd: looking up"
                : "Herd: calm";
            if (text == _moodText) return;
            _moodText = text;
            _mood.text = text;
        }

        private void UpdateStats()
        {
            if (!_stats.gameObject.activeSelf) return;
            _frames++;
            _worstFrame = Mathf.Max(_worstFrame, Time.unscaledDeltaTime);
            _statsTimer += Time.unscaledDeltaTime;
            if (_statsTimer < 0.5f) return;
            long memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            _stats.text = $"{_frames / _statsTimer:0} FPS  worst {_worstFrame * 1000f:0} ms  {memory} MB";
            _statsTimer = 0f;
            _worstFrame = 0f;
            _frames = 0;
        }

        private void ShowInteraction(IInteractable target)
        {
            _interact.gameObject.SetActive(target != null);
            if (target != null) _interactLabel.text = target.Verb;
        }

        private void ShowStep(MissionStep step)
        {
            switch (step)
            {
                case MissionStep.FindPrint: _objective.text = "Look for hoof prints on the ground ahead"; break;
                case MissionStep.FollowTrail: _objective.text = "Follow the trail to the herd. Do not scare them"; break;
                case MissionStep.Observe: _objective.text = "There they are. Stay still and watch"; break;
                case MissionStep.Succeeded:
                    ShowMenu("You found them", "The herd never knew you were here.", false);
                    break;
                case MissionStep.Failed:
                    ShowMenu("The herd has fled", "They saw or heard you. Move slowly when they are near,\nand keep trees between you.", false);
                    break;
            }
        }

        private void SetPaused(bool paused)
        {
            if (_mission.Finished) return;
            if (paused) ShowMenu("Paused", "Push the stick gently to walk. Push it far to jog.\nDrag on the right to look around.", true);
            else
            {
                _menu.SetActive(false);
                Time.timeScale = 1f;
            }
        }

        private void ShowMenu(string title, string body, bool canResume)
        {
            _stick.Release();
            _look.Release();
            _input.Clear();
            _menuTitle.text = title;
            _menuBody.text = body;
            _resume.gameObject.SetActive(canResume);
            _menu.SetActive(true);
            // After a failure the world keeps moving, so the player sees the herd run.
            if (canResume) Time.timeScale = 0f;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _mission != null) SetPaused(true);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_interactor != null) _interactor.CurrentChanged -= ShowInteraction;
            if (_mission != null) _mission.StepChanged -= ShowStep;
        }
    }
}
