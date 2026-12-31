using System;
using UnityEngine;

namespace Kaalvan.UI
{
    /// <summary>Stops the game: go on, settings, or save and leave.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        private GameObject _first;
        private SettingsPage _settings;

        public bool Open => gameObject.activeSelf;

        public static PauseMenu Create(Action leave)
        {
            RectTransform canvas = UiFactory.Canvas("Pause");
            canvas.GetComponent<Canvas>().sortingOrder = 40;
            var menu = canvas.gameObject.AddComponent<PauseMenu>();
            UiFactory.Paint(UiFactory.Rect("Dark", canvas, Vector2.zero, Vector2.one), new Color(0.01f, 0.015f, 0.01f, 0.72f), false, true);
            RectTransform safe = UiFactory.Rect("Safe", canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();
            RectTransform first = UiFactory.Rect("First", safe, Vector2.zero, Vector2.one);
            menu._first = first.gameObject;
            var middle = Vector2.one * 0.5f;
            UiFactory.Label(UiFactory.Box("Title", first, middle, new Vector2(0f, 270f), new Vector2(900f, 100f)), "Pause", 64, TextAnchor.MiddleCenter);
            void Line(int row, string text, Action what) => UiFactory.Button(text, first, middle, new Vector2(0f, 120f - row * 135f), new Vector2(560f, 115f), false, out _).Tapped += what;
            Line(0, "Go on", () => menu.Show(false));
            Line(1, "Settings", () => { menu._first.SetActive(false); menu._settings.Show(true); });
            Line(2, "Save and leave", leave);
            menu._settings = SettingsPage.Build(safe, () => { menu._settings.Show(false); menu._first.SetActive(true); });
            canvas.gameObject.SetActive(false);
            return menu;
        }

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            _first.SetActive(true);
            _settings.Show(false);
            Time.timeScale = on ? 0f : 1f;
        }
    }
}
