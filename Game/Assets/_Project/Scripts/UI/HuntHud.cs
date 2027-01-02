using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>What the hunter needs: the task, the cartridges he has, buttons for the gun, and a black curtain.</summary>
    public sealed class HuntHud : MonoBehaviour
    {
        private Text _task, _words, _cartridges, _mark;
        private TapButton _aim, _fire, _load, _again, _act, _swap;
        private string _offered;
        private RectTransform _canvas, _markBox;
        private Image _curtain;
        private Text _story;
        private Text _speech;
        private RectTransform _speechBox;
        private Transform _speaker;
        private float _speakerUp, _speechFor;
        private bool _toPlayer;
        private float _wordsFor, _curtainWanted, _curtainSpeed = 1f, _curtainNow;

        public event Action AimTapped, FireTapped, LoadTapped, StoryTapped, ActTapped, SwapTapped;
        /// <summary>One of the offered sentences was tapped.</summary>
        public event Action<int> Chosen;
        private RectTransform _choices;
        public bool Black => _curtainNow > 0.98f;
        public string TaskText => _task.text;
        /// <summary>The marked place, also for the map.</summary>
        public Vector3? Goal { get; private set; }

        public void Initialise()
        {
            _canvas = UiFactory.Canvas("Hunt canvas");
            _canvas.SetParent(transform, false);
            _canvas.GetComponent<Canvas>().sortingOrder = 5;
            RectTransform safe = UiFactory.Rect("Safe", _canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();
            _task = UiFactory.Label(UiFactory.Box("Task", safe, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(1000f, 90f)), "", 34, TextAnchor.UpperCenter);
            _words = UiFactory.Label(UiFactory.Box("Words", safe, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1000f, 130f)), "", 36, TextAnchor.LowerCenter);
            _words.fontStyle = FontStyle.Italic;
            _cartridges = UiFactory.Label(UiFactory.Box("Cartridges", safe, new Vector2(1f, 0f), new Vector2(-70f, 620f), new Vector2(520f, 90f)), "", 32, TextAnchor.LowerRight);
            _aim = UiFactory.IconButton("aim", safe, new Vector2(1f, 0f), new Vector2(-60f, 255f), 170f);
            _aim.Tapped += () => AimTapped?.Invoke();
            _fire = UiFactory.IconButton("fire", safe, new Vector2(1f, 0f), new Vector2(-255f, 255f), 170f);
            _fire.Lit = true;
            _fire.Tapped += () => FireTapped?.Invoke();
            _load = UiFactory.IconButton("load", safe, new Vector2(1f, 0f), new Vector2(-75f, 450f), 140f);
            _load.Tapped += () => LoadTapped?.Invoke();
            _swap = UiFactory.IconButton("swap", safe, new Vector2(1f, 0f), new Vector2(-255f, 450f), 140f);
            _swap.Tapped += () => SwapTapped?.Invoke();
            _swap.gameObject.SetActive(false);
            _act = UiFactory.IconButton("talk", safe, new Vector2(0.5f, 0f), new Vector2(-95f, 225f), 160f);
            _act.Lit = true;
            _act.Tapped += () => ActTapped?.Invoke();
            _act.gameObject.SetActive(false);
            _choices = UiFactory.Box("Choices", safe, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(820f, 620f));
            _markBox = UiFactory.Box("Mark", _canvas, Vector2.zero, Vector2.zero, new Vector2(160f, 70f));
            _markBox.pivot = Vector2.one * 0.5f;
            _mark = UiFactory.Label(_markBox, "", 28, TextAnchor.MiddleCenter);
            _mark.color = new Color(1f, 0.93f, 0.75f, 0.9f);

            _speechBox = UiFactory.Box("Speech", _canvas, Vector2.zero, Vector2.zero, new Vector2(620f, 190f));
            _speechBox.pivot = new Vector2(0.5f, 0f);
            _speech = UiFactory.Label(_speechBox, "", 32, TextAnchor.LowerCenter);
            _speech.supportRichText = true;

            RectTransform dark = UiFactory.Rect("Curtain", _canvas, Vector2.zero, Vector2.one);
            _curtain = UiFactory.Paint(dark, Color.clear);
            _story = UiFactory.Label(UiFactory.Box("Story", dark, Vector2.one * 0.5f, new Vector2(0f, 40f), new Vector2(1250f, 640f)), "", 40, TextAnchor.MiddleCenter);
            _story.lineSpacing = 1.15f;
            _again = UiFactory.Button("Continue", dark, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(360f, 100f), false, out _);
            _again.Tapped += () => StoryTapped?.Invoke();
            _again.gameObject.SetActive(false);
            ShowGun(false, false, false, "");
        }

        public void Task(string text) => _task.text = text;

        /// <summary>A short list of sentences to choose from. Null takes it away.</summary>
        public void Choose(List<int> which, List<string> words)
        {
            foreach (Transform old in _choices) Destroy(old.gameObject);
            for (int i = 0; which != null && i < which.Count; i++)
            {
                int number = which[i];
                UiFactory.Button(words[i], _choices, new Vector2(0.5f, 1f), new Vector2(0f, -i * 94f), new Vector2(820f, 84f), false, out _).Tapped += () => Chosen?.Invoke(number);
            }
        }

        /// <summary>Words above the head of the one who speaks. Words for the player are also read when the speaker is out of the picture.</summary>
        public void Speak(Transform who, float up, string text, float seconds, bool toPlayer)
        {
            _speaker = who;
            _speakerUp = up;
            _speech.text = text;
            _speechFor = seconds;
            _toPlayer = toPlayer;
            _speech.color = Color.clear;
        }

        public void Hush() => _speechFor = Mathf.Min(_speechFor, 0.2f);

        private void PlaceSpeech()
        {
            _speechFor -= Time.deltaTime;
            Camera view = _speechFor > 0f && _speaker != null ? Camera.main : null;
            if (view == null || _curtainNow > 0.3f) { _speech.color = Color.clear; return; }
            Vector3 p = view.WorldToViewportPoint(_speaker.position + Vector3.up * _speakerUp);
            bool seen = p.z > 0f && p.x > 0f && p.x < 1f && p.y > 0f && p.y < 1f;
            if (!seen && !_toPlayer) { _speech.color = Color.clear; return; }
            if (!seen) p = new Vector3(0.5f, 0.62f, 1f);
            Vector2 size = _canvas.rect.size;
            _speechBox.anchoredPosition = new Vector2(Mathf.Clamp(p.x, 0.2f, 0.8f) * size.x, Mathf.Clamp(p.y, 0.34f, 0.80f) * size.y);
            float far = _toPlayer ? 0f : Mathf.InverseLerp(9f, 16f, Vector3.Distance(view.transform.position, _speaker.position));
            _speech.color = new Color(1f, 0.97f, 0.88f, Mathf.Clamp01(_speechFor * 2.5f) * (1f - far));
        }

        public void Say(string text, float seconds = 5f)
        {
            _words.text = text;
            _wordsFor = seconds;
        }

        /// <summary>One thing that can be done here, such as LIGHT or TALK. Null hides the button.</summary>
        public void OfferAct(string what)
        {
            if (_act.gameObject.activeSelf != (what != null)) _act.gameObject.SetActive(what != null);
            if (what == null || _offered == what) return;
            _offered = what;
            _act.Icon = what.ToLowerInvariant();
        }

        /// <summary>Only when he owns a second gun.</summary>
        public void OfferSwap(bool on) { if (_swap.gameObject.activeSelf != on) _swap.gameObject.SetActive(on); }

        public void ShowGun(bool aiming, bool canFire, bool canLoad, string cartridges)
        {
            _aim.Lit = aiming;
            _fire.gameObject.SetActive(canFire);
            _load.gameObject.SetActive(canLoad);
            _cartridges.text = cartridges;
        }

        /// <summary>A quiet mark at a place in the world, with the distance. At the edge of the picture when it is behind.</summary>
        public void Mark(Camera view, Vector3? place)
        {
            Goal = _curtainNow > 0.5f ? null : place;
            if (place == null || _curtainNow > 0.5f) { _mark.text = ""; return; }
            Vector3 p = view.WorldToViewportPoint(place.Value);
            if (p.z < 0f) { p.x = p.x > 0.5f ? 0f : 1f; p.y = 0.5f; }
            Vector2 size = _canvas.rect.size;
            _markBox.anchoredPosition = new Vector2(Mathf.Clamp(p.x, 0.05f, 0.95f) * size.x, Mathf.Clamp(p.y, 0.2f, 0.82f) * size.y);
            _mark.text = $"◆\n{Vector3.Distance(view.transform.position, place.Value):0} m";
        }

        public void Curtain(bool closed, float seconds, string story = "", bool button = false)
        {
            _curtainWanted = closed ? 1f : 0f;
            _curtainSpeed = 1f / Mathf.Max(0.05f, seconds);
            if (closed) _story.text = story;
            _again.gameObject.SetActive(closed && button);
        }

        private void Update()
        {
            if (_curtain == null) return;
            PlaceSpeech();
            _curtainNow = Mathf.MoveTowards(_curtainNow, _curtainWanted, _curtainSpeed * Time.unscaledDeltaTime);
            _curtain.color = new Color(0.01f, 0.012f, 0.01f, _curtainNow);
            _story.color = new Color(0.93f, 0.91f, 0.85f, Mathf.InverseLerp(0.6f, 1f, _curtainNow));
            _wordsFor -= Time.deltaTime;
            Color c = _words.color;
            c.a = Mathf.Clamp01(_wordsFor);
            _words.color = c;
        }
    }
}
