using System;
using Kaalvan.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Touch controls for the gorge, with a button for the quality level and small numbers for testing.</summary>
    public sealed class GorgeHud : MonoBehaviour
    {
        private PlayerInputReader _input;
        private TouchStick _stick;
        private TouchLook _look;
        private Text _runLabel, _crouchLabel, _qualityLabel, _numbers;
        private bool _runShown, _crouchShown;
        private float _timer, _worst;
        private int _frames;

        public event Action QualityAsked, MenuAsked;

        /// <summary>Extra text for the test numbers, such as the heart rate.</summary>
        public Func<string> MoreNumbers { get; set; }

        public void Initialise(PlayerInputReader input)
        {
            _input = input;
            RectTransform canvas = UiFactory.Canvas("Gorge canvas");
            canvas.SetParent(transform, false);
            RectTransform safe = UiFactory.Rect("Safe", canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();

            RectTransform lookArea = UiFactory.Rect("LookArea", safe, new Vector2(0.4f, 0f), Vector2.one);
            UiFactory.Paint(lookArea, Color.clear, false, true);
            _look = lookArea.gameObject.AddComponent<TouchLook>();
            _look.Initialise(input);

            RectTransform stickArea = UiFactory.Rect("StickArea", safe, Vector2.zero, new Vector2(0.4f, 1f));
            UiFactory.Paint(stickArea, Color.clear, false, true);
            RectTransform ring = UiFactory.Box("Ring", stickArea, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 280f);
            UiFactory.Paint(ring, new Color(1f, 1f, 1f, 0.12f), true);
            RectTransform knob = UiFactory.Box("Knob", ring, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 110f);
            UiFactory.Paint(knob, new Color(1f, 1f, 1f, 0.45f), true);
            _stick = stickArea.gameObject.AddComponent<TouchStick>();
            _stick.Initialise(input, ring, knob, 140f);

            UiFactory.Button("RUN", safe, new Vector2(1f, 0f), new Vector2(-60f, 60f), Vector2.one * 170f, true, out _runLabel)
                .Tapped += input.ToggleRun;
            UiFactory.Button("CROUCH", safe, new Vector2(1f, 0f), new Vector2(-255f, 60f), Vector2.one * 170f, true, out _crouchLabel)
                .Tapped += input.ToggleCrouch;
            UiFactory.Button("Quality", safe, Vector2.one, new Vector2(-40f, -30f), new Vector2(260f, 90f), false, out _qualityLabel)
                .Tapped += () => QualityAsked?.Invoke();
            UiFactory.Button("Menu", safe, Vector2.one, new Vector2(-320f, -30f), new Vector2(180f, 90f), false, out _)
                .Tapped += () => MenuAsked?.Invoke();
            _numbers = UiFactory.Label(UiFactory.Box("Numbers", safe, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(900f, 40f)), "", 26, TextAnchor.UpperLeft);
        }

        public void ShowQuality(string level) => _qualityLabel.text = level;

        private void Update()
        {
            if (_input == null) return;
            if (_runShown != _input.RunOn)
            {
                _runShown = _input.RunOn;
                _runLabel.text = _runShown ? "RUN\nON" : "RUN";
            }
            if (_crouchShown != _input.CrouchOn)
            {
                _crouchShown = _input.CrouchOn;
                _crouchLabel.text = _crouchShown ? "CROUCH\nON" : "CROUCH";
            }
            _frames++;
            _worst = Mathf.Max(_worst, Time.unscaledDeltaTime);
            _timer += Time.unscaledDeltaTime;
            if (_timer < 0.5f) return;
            long memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            _numbers.text = $"{_frames / _timer:0} FPS  worst {_worst * 1000f:0} ms  {memory} MB  {MoreNumbers?.Invoke()}";
            _timer = _worst = 0f;
            _frames = 0;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused || _input == null) return;
            _stick.Release();
            _look.Release();
            _input.Clear();
        }
    }
}
