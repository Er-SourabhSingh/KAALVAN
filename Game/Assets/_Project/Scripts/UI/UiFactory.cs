using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Creates simple UI parts in code, so the prototype needs no manual Editor work.</summary>
    internal static class UiFactory
    {
        private static Font _font;
        private static Sprite _circle;

        private static Font Font => _font != null ? _font : _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Canvas(string name)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem));
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            return (RectTransform)go.transform;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        /// <summary>Fixed-size part. The anchor is also its pivot, and offset is measured from it.</summary>
        public static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            RectTransform rect = Rect(name, parent, anchor, anchor);
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return rect;
        }

        public static Image Paint(RectTransform rect, Color colour, bool round = false, bool touchable = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = touchable;
            if (round) image.sprite = Circle;
            return image;
        }

        public static Text Label(RectTransform rect, string text, int size, TextAnchor align)
        {
            var label = rect.gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return label;
        }

        public static TapButton Button(string text, Transform parent, Vector2 anchor, Vector2 offset, Vector2 size, bool round, out Text label)
        {
            RectTransform rect = Box(text, parent, anchor, offset, size);
            Image image = Paint(rect, new Color(0.08f, 0.1f, 0.08f, 0.55f), round, true);
            label = Label(Rect("Label", rect, Vector2.zero, Vector2.one), text, 34, TextAnchor.MiddleCenter);
            var button = rect.gameObject.AddComponent<TapButton>();
            button.Initialise(image);
            return button;
        }

        /// <summary>A round button with a picture instead of a word.</summary>
        public static TapButton IconButton(string icon, Transform parent, Vector2 anchor, Vector2 offset, float size)
        {
            RectTransform rect = Box(icon, parent, anchor, offset, Vector2.one * size);
            Image image = Paint(rect, new Color(0.08f, 0.1f, 0.08f, 0.55f), true, true);
            RectTransform inner = Box("Picture", rect, Vector2.one * 0.5f, Vector2.zero, Vector2.one * size * 0.58f);
            Image picture = Paint(inner, new Color(1f, 0.98f, 0.92f, 0.95f));
            picture.sprite = Icons.Get(icon);
            var button = rect.gameObject.AddComponent<TapButton>();
            button.Initialise(image, picture);
            return button;
        }

        private static Sprite Circle
        {
            get
            {
                if (_circle != null) return _circle;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size * 0.5f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(size * 0.5f - 1f - d));
                    }
                texture.SetPixels(pixels);
                texture.Apply();
                return _circle = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
            }
        }
    }
}
