using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Food and water as two small bars under the map, and the bag.</summary>
    public sealed class NeedsBars : MonoBehaviour
    {
        private readonly RectTransform[] _bars = new RectTransform[2];
        private readonly Image[] _paint = new Image[2];
        private static readonly Color Food = new Color(0.93f, 0.66f, 0.30f), Water = new Color(0.45f, 0.70f, 0.90f), Bad = new Color(0.95f, 0.25f, 0.15f);

        public event Action BagTapped;

        public static NeedsBars Create()
        {
            RectTransform canvas = UiFactory.Canvas("Needs");
            canvas.GetComponent<Canvas>().sortingOrder = 3;
            var n = canvas.gameObject.AddComponent<NeedsBars>();
            RectTransform safe = UiFactory.Rect("Safe", canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();
            for (int i = 0; i < 2; i++)
            {
                RectTransform sign = UiFactory.Box("Sign", safe, new Vector2(0f, 1f), new Vector2(40f, -362f - i * 52f), Vector2.one * 42f);
                Image s = UiFactory.Paint(sign, Color.white);
                s.sprite = Icons.Get(i == 0 ? "meat" : "drink");
                RectTransform back = UiFactory.Box("Back", safe, new Vector2(0f, 1f), new Vector2(92f, -376f - i * 52f), new Vector2(170f, 14f));
                UiFactory.Paint(back, new Color(0f, 0f, 0f, 0.45f));
                n._bars[i] = UiFactory.Rect("Bar", back, Vector2.zero, Vector2.one);
                n._paint[i] = UiFactory.Paint(n._bars[i], i == 0 ? Food : Water);
            }
            UiFactory.IconButton("bag", safe, Vector2.one, new Vector2(-175f, -30f), 110f).Tapped += () => n.BagTapped?.Invoke();
            return n;
        }

        public void Show(float food, float water, float low)
        {
            for (int i = 0; i < 2; i++)
            {
                float v = i == 0 ? food : water;
                _bars[i].anchorMax = new Vector2(Mathf.Clamp01(v / 100f), 1f);
                _bars[i].offsetMin = _bars[i].offsetMax = Vector2.zero;
                _paint[i].color = v > low ? i == 0 ? Food : Water : Color.Lerp(Bad, Bad * 0.45f, Mathf.PingPong(Time.unscaledTime * 1.6f, 1f));
            }
        }
    }
}
