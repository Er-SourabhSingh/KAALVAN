using System;
using Kaalvan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>The settings, used by the main menu and by the pause menu.</summary>
    public sealed class SettingsPage : MonoBehaviour
    {
        private static readonly string[] Levels = { "Automatic", "Low", "Medium", "High" };
        private Action _refresh;

        internal static SettingsPage Build(Transform parent, Action back)
        {
            RectTransform page = UiFactory.Rect("Settings", parent, Vector2.zero, Vector2.one);
            UiFactory.Paint(page, new Color(0.02f, 0.025f, 0.02f, 0.9f), false, true);
            var s = page.gameObject.AddComponent<SettingsPage>();
            UiFactory.Label(UiFactory.Box("Title", page, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(900f, 90f)), "Settings", 60, TextAnchor.UpperCenter);
            s.Row(page, 0, "Picture quality", () => Levels[GameSettings.Quality + 1], d => GameSettings.Quality = (GameSettings.Quality + 1 + d + 4) % 4 - 1);
            s.Row(page, 1, "Look speed", () => $"{GameSettings.Look * 100f:0} %", d => GameSettings.Look = Mathf.Round((GameSettings.Look + d * 0.1f) * 10f) / 10f);
            s.Row(page, 2, "Sound", () => GameSettings.Sound < 0.01f ? "Off" : $"{GameSettings.Sound * 100f:0} %", d => GameSettings.Sound = Mathf.Round((GameSettings.Sound + d * 0.1f) * 10f) / 10f);
            s.Row(page, 3, "Test numbers", () => GameSettings.Numbers ? "Shown" : "Hidden", _ => GameSettings.Numbers = !GameSettings.Numbers);
            UiFactory.Label(UiFactory.Box("Note", page, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(1300f, 60f)), "The game saves by itself at every step of a mission.", 28, TextAnchor.MiddleCenter);
            UiFactory.Button("Back", page, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(320f, 100f), false, out _).Tapped += back;
            page.gameObject.SetActive(false);
            return s;
        }

        private void Row(Transform page, int row, string name, Func<string> value, Action<int> change)
        {
            float y = -210f - row * 125f;
            var top = new Vector2(0.5f, 1f);
            UiFactory.Label(UiFactory.Box(name, page, top, new Vector2(-360f, y - 24f), new Vector2(560f, 60f)), name, 38, TextAnchor.MiddleLeft);
            Text shown = UiFactory.Label(UiFactory.Box("Value", page, top, new Vector2(300f, y - 24f), new Vector2(360f, 60f)), "", 38, TextAnchor.MiddleCenter);
            UiFactory.Button("<", page, top, new Vector2(60f, y), new Vector2(110f, 105f), false, out _).Tapped += () => { change(-1); Refresh(); };
            UiFactory.Button(">", page, top, new Vector2(540f, y), new Vector2(110f, 105f), false, out _).Tapped += () => { change(1); Refresh(); };
            _refresh += () => shown.text = value();
        }

        private void Refresh() => _refresh?.Invoke();
        public void Show(bool on) { gameObject.SetActive(on); if (on) Refresh(); }
    }
}
