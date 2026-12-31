using System;
using Kaalvan.Core;
using Kaalvan.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Touch controls for walking, with pictures on the buttons, and small numbers for testing.</summary>
    public sealed class GorgeHud : MonoBehaviour
    {
        private PlayerInputReader _input;
        private TouchStick _stick;
        private TouchLook _look;
        private TapButton _run, _crouch, _jump, _place;
        private Text _numbers, _notice;
        private string _offered;
        private float _timer, _worst, _noticeFor;
        private int _frames;

        public event Action PauseAsked, PlaceTapped;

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
            _run = UiFactory.IconButton("run", safe, new Vector2(1f, 0f), new Vector2(-60f, 60f), 170f);
            _run.Tapped += input.ToggleRun;
            _crouch = UiFactory.IconButton("crouch", safe, new Vector2(1f, 0f), new Vector2(-255f, 60f), 170f);
            _crouch.Tapped += input.ToggleCrouch;
            _jump = UiFactory.IconButton("jump", safe, new Vector2(1f, 0f), new Vector2(-450f, 60f), 170f);
            _jump.Tapped += input.PressJump;
            _place = UiFactory.IconButton("climb", safe, new Vector2(0.5f, 0f), new Vector2(95f, 225f), 160f);
            _place.Lit = true;
            _place.Tapped += () => PlaceTapped?.Invoke();
            _place.gameObject.SetActive(false);
            UiFactory.IconButton("pause", safe, Vector2.one, new Vector2(-40f, -30f), 110f).Tapped += () => PauseAsked?.Invoke();
            _numbers = UiFactory.Label(UiFactory.Box("Numbers", safe, new Vector2(0f, 1f), new Vector2(30f, -14f), new Vector2(900f, 40f)), "", 26, TextAnchor.UpperLeft);
            _notice = UiFactory.Label(UiFactory.Box("Notice", safe, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1000f, 60f)), "", 34, TextAnchor.MiddleCenter);
            GameSettings.Changed += Apply;
            Apply();
        }

        private void Apply()
        {
            _look.Sensitivity = GameSettings.Look;
            _numbers.enabled = GameSettings.Numbers;
        }

        private void OnDestroy() => GameSettings.Changed -= Apply;

        /// <summary>What can be done at this place: climb, down or door. Null hides the button.</summary>
        public void OfferPlace(string icon)
        {
            if (_offered == icon) return;
            _offered = icon;
            _place.gameObject.SetActive(icon != null);
            if (icon != null) _place.Icon = icon;
        }

        public void Notice(string text)
        {
            _notice.text = text;
            _noticeFor = 1.5f;
        }

        /// <summary>Both hands are on the bark: no running, no jumping.</summary>
        public void OnTree(bool on)
        {
            if (_run.gameObject.activeSelf == !on) return;
            _run.gameObject.SetActive(!on);
            _crouch.gameObject.SetActive(!on);
            _jump.gameObject.SetActive(!on);
        }

        private void Update()
        {
            if (_input == null) return;
            if (_run.Lit != _input.RunOn) _run.Lit = _input.RunOn;
            if (_crouch.Lit != _input.CrouchOn) _crouch.Lit = _input.CrouchOn;
            if (_noticeFor > 0f && (_noticeFor -= Time.deltaTime) <= 0f) _notice.text = "";
            _frames++;
            _worst = Mathf.Max(_worst, Time.unscaledDeltaTime);
            _timer += Time.unscaledDeltaTime;
            if (_timer < 0.5f) return;
            long memory = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            _numbers.text = $"{_frames / _timer:0} FPS  worst {_worst * 1000f:0} ms  {memory} MB  {MoreNumbers?.Invoke()}";
            _timer = _worst = 0f;
            _frames = 0;
        }

        /// <summary>Lets go of every finger, when the game stops.</summary>
        public void Release()
        {
            _stick.Release();
            _look.Release();
            _input.Clear();
        }
    }
}
