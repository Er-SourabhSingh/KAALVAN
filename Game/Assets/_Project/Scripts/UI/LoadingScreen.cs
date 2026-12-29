using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Covers the screen while the land is built.</summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        private RectTransform _bar;

        public static LoadingScreen Show()
        {
            RectTransform canvas = UiFactory.Canvas("Loading");
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            UiFactory.Paint(UiFactory.Rect("Dark", canvas, Vector2.zero, Vector2.one), new Color(0.05f, 0.06f, 0.05f, 1f), false, true);
            var middle = Vector2.one * 0.5f;
            UiFactory.Label(UiFactory.Box("Title", canvas, middle, new Vector2(0f, 60f), new Vector2(1200f, 110f)), "KAALVAN", 80, TextAnchor.MiddleCenter);
            RectTransform line = UiFactory.Box("Line", canvas, middle, new Vector2(0f, -60f), new Vector2(700f, 8f));
            UiFactory.Paint(line, new Color(1f, 1f, 1f, 0.15f));
            RectTransform bar = UiFactory.Rect("Bar", line, Vector2.zero, new Vector2(0f, 1f));
            UiFactory.Paint(bar, new Color(0.85f, 0.55f, 0.25f));
            var screen = canvas.gameObject.AddComponent<LoadingScreen>();
            screen._bar = bar;
            return screen;
        }

        public void Report(float part) => _bar.anchorMax = new Vector2(Mathf.Clamp01(part), 1f);

        public void Close() => Destroy(gameObject);
    }
}
