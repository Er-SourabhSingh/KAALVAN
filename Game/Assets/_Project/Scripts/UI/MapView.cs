using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>A small round map in the corner and a large map: where he is, which way he looks, and where to go. North is up.</summary>
    public sealed class MapView : MonoBehaviour
    {
        public struct Place { public Vector2 At; public string Name; }

        private const float SmallReach = 55f, SmallSize = 230f, LargeSize = 940f;

        private Vector2 _centre;
        private float _half;
        private RawImage _small;
        private RectTransform _smallYou, _smallGoal, _largeYou, _largeGoal;
        private Text _goalFar;
        private GameObject _large, _corner;
        private Transform _player, _view;

        /// <summary>Where to go now, or null.</summary>
        public Func<Vector3?> Goal { get; set; }
        public bool LargeOpen => _large.activeSelf;

        /// <summary>centre and half are the land that the picture shows, in metres.</summary>
        public void Initialise(Texture picture, Vector2 centre, float half, IEnumerable<Place> places, Transform player, Transform view)
        {
            _centre = centre;
            _half = half;
            _player = player;
            _view = view;
            RectTransform canvas = UiFactory.Canvas("Map canvas");
            canvas.SetParent(transform, false);
            canvas.GetComponent<Canvas>().sortingOrder = 4;
            RectTransform safe = UiFactory.Rect("Safe", canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();

            RectTransform corner = UiFactory.Box("Small map", safe, new Vector2(0f, 1f), new Vector2(34f, -66f), Vector2.one * (SmallSize + 10f));
            _corner = corner.gameObject;
            Image frame = UiFactory.Paint(corner, new Color(0.10f, 0.08f, 0.05f, 0.85f), true, true);
            corner.gameObject.AddComponent<TapButton>().Initialise(frame);
            corner.GetComponent<TapButton>().Tapped += () => ShowLarge(true);
            RectTransform glass = UiFactory.Box("Glass", corner, Vector2.one * 0.5f, Vector2.zero, Vector2.one * SmallSize);
            UiFactory.Paint(glass, Color.white, true);
            glass.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform land = UiFactory.Rect("Land", glass, Vector2.zero, Vector2.one);
            _small = land.gameObject.AddComponent<RawImage>();
            _small.texture = picture;
            _small.raycastTarget = false;
            _smallGoal = Sign(corner, "goal", 46f, new Color(1f, 0.42f, 0.16f));
            _smallYou = Sign(corner, "you", 40f, new Color(0.15f, 0.35f, 0.75f));
            RectTransform north = Sign(corner, "north", 26f, new Color(0.98f, 0.94f, 0.82f));
            north.anchoredPosition = new Vector2(0f, SmallSize * 0.5f - 12f);
            _goalFar = UiFactory.Label(UiFactory.Box("Far", corner, new Vector2(0.5f, 0f), new Vector2(0f, -40f), new Vector2(240f, 40f)), "", 28, TextAnchor.UpperCenter);

            RectTransform full = UiFactory.Rect("Large map", canvas, Vector2.zero, Vector2.one);
            UiFactory.Paint(full, new Color(0.02f, 0.02f, 0.015f, 0.88f), false, true);
            _large = full.gameObject;
            RectTransform sheet = UiFactory.Box("Sheet", full, Vector2.one * 0.5f, new Vector2(-120f, 0f), Vector2.one * LargeSize);
            var image = sheet.gameObject.AddComponent<RawImage>();
            image.texture = picture;
            image.raycastTarget = false;
            foreach (Place p in places)
            {
                RectTransform dot = Sign(sheet, null, 12f, new Color(0.35f, 0.08f, 0.05f));
                dot.anchoredPosition = OnSheet(p.At, LargeSize);
                Text name = UiFactory.Label(UiFactory.Box(p.Name, sheet, Vector2.one * 0.5f, dot.anchoredPosition + new Vector2(0f, 24f), new Vector2(330f, 40f)), p.Name, 26, TextAnchor.MiddleCenter);
                name.color = new Color(0.20f, 0.11f, 0.05f);
                name.fontStyle = FontStyle.BoldAndItalic;
                var edge = name.GetComponent<Outline>();
                edge.effectColor = new Color(0.95f, 0.90f, 0.75f, 0.9f);
            }
            _largeGoal = Sign(sheet, "goal", 60f, new Color(0.85f, 0.25f, 0.08f));
            _largeYou = Sign(sheet, "you", 52f, new Color(0.10f, 0.28f, 0.68f));
            RectTransform up = Sign(sheet, "north", 44f, new Color(0.25f, 0.14f, 0.07f));
            up.anchoredPosition = new Vector2(LargeSize * 0.5f - 50f, LargeSize * 0.5f - 90f);
            RectTransform needle = Sign(sheet, "you", 46f, new Color(0.25f, 0.14f, 0.07f));
            needle.anchoredPosition = new Vector2(LargeSize * 0.5f - 50f, LargeSize * 0.5f - 42f);
            float metres = 50f / (half * 2f) * LargeSize;
            RectTransform bar = UiFactory.Box("Scale", sheet, Vector2.zero, new Vector2(40f, 40f), new Vector2(metres, 8f));
            UiFactory.Paint(bar, new Color(0.25f, 0.14f, 0.07f));
            UiFactory.Label(UiFactory.Box("Scale text", sheet, Vector2.zero, new Vector2(40f, 54f), new Vector2(200f, 36f)), "50 m", 26, TextAnchor.LowerLeft);
            Key(full, 0, "you", new Color(0.35f, 0.55f, 0.95f), "You. The point shows where you look");
            Key(full, 1, "goal", new Color(1f, 0.42f, 0.16f), "Where to go");
            UiFactory.Button("Close", full, new Vector2(1f, 0f), new Vector2(-60f, 60f), new Vector2(300f, 110f), false, out _).Tapped += () => ShowLarge(false);
            _large.SetActive(false);
        }

        private static void Key(Transform full, int row, string icon, Color colour, string text)
        {
            RectTransform s = Sign(full, icon, 50f, colour);
            s.anchorMin = s.anchorMax = new Vector2(1f, 1f);
            s.anchoredPosition = new Vector2(-370f, -110f - row * 120f);
            UiFactory.Label(UiFactory.Box("Key", full, new Vector2(1f, 1f), new Vector2(-30f, -60f - row * 120f), new Vector2(290f, 100f)), text, 28, TextAnchor.MiddleLeft);
        }

        private static RectTransform Sign(Transform parent, string icon, float size, Color colour)
        {
            RectTransform r = UiFactory.Box(icon ?? "dot", parent, Vector2.one * 0.5f, Vector2.zero, Vector2.one * size);
            Image i = UiFactory.Paint(r, colour, icon == null);
            if (icon != null) i.sprite = Icons.Get(icon);
            var edge = r.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 0.97f, 0.88f, 0.75f);
            edge.effectDistance = new Vector2(2f, -2f);
            return r;
        }

        private Vector2 OnSheet(Vector2 at, float size) => (at - _centre) / (_half * 2f) * size;

        /// <summary>A place on the round map, in parts of its radius. Far goals stay on the rim, in the right direction.</summary>
        public static Vector2 OnRim(Vector2 gap, float reach) => gap.magnitude <= reach * 0.9f ? gap / reach : gap.normalized * 0.9f;

        public void ShowLarge(bool on)
        {
            _large.SetActive(on);
            Time.timeScale = on ? 0f : 1f;
        }

        public void Hide(bool hidden) => _corner.SetActive(!hidden);

        private void Update()
        {
            if (_player == null) return;
            var me = new Vector2(_player.position.x, _player.position.z);
            float size = SmallReach / _half;
            Vector2 low = (me - _centre) / (_half * 2f) + Vector2.one * 0.5f - Vector2.one * size * 0.5f;
            _small.uvRect = new Rect(low, Vector2.one * size);
            Quaternion turn = Quaternion.Euler(0f, 0f, -_view.eulerAngles.y);
            _smallYou.localRotation = _largeYou.localRotation = turn;
            _largeYou.anchoredPosition = OnSheet(me, LargeSize);
            Vector3? goal = Goal?.Invoke();
            _smallGoal.gameObject.SetActive(goal != null);
            _largeGoal.gameObject.SetActive(goal != null);
            _goalFar.text = "";
            if (goal == null) return;
            var at = new Vector2(goal.Value.x, goal.Value.z);
            _smallGoal.anchoredPosition = OnRim(at - me, SmallReach) * SmallSize * 0.5f + new Vector2(0f, 14f);
            Vector2 on = OnSheet(at, LargeSize);
            _largeGoal.anchoredPosition = Vector2.Max(Vector2.Min(on, Vector2.one * LargeSize * 0.48f), -Vector2.one * LargeSize * 0.48f) + new Vector2(0f, 24f);
            _goalFar.text = $"{Vector2.Distance(at, me):0} m";
        }
    }
}
