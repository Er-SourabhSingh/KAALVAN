using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>A short list to choose from: work, or things to buy. The game stands still while it is open.</summary>
    public sealed class ChoicePage : MonoBehaviour
    {
        public sealed class Row
        {
            public string Text, Note;
            /// <summary>Null when it cannot be chosen now.</summary>
            public Action Chosen;
        }

        private const int Most = 4;
        private readonly TapButton[] _buttons = new TapButton[Most];
        private readonly Text[] _texts = new Text[Most], _notes = new Text[Most];
        private Row[] _rows = Array.Empty<Row>();
        private Text _title, _words;

        public bool Open => gameObject.activeSelf;
        public int Count => _rows.Length;

        public static ChoicePage Create()
        {
            RectTransform canvas = UiFactory.Canvas("Choice");
            canvas.GetComponent<Canvas>().sortingOrder = 30;
            var page = canvas.gameObject.AddComponent<ChoicePage>();
            UiFactory.Paint(UiFactory.Rect("Dark", canvas, Vector2.zero, Vector2.one), new Color(0.01f, 0.015f, 0.01f, 0.62f), false, true);
            RectTransform safe = UiFactory.Rect("Safe", canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();
            var middle = Vector2.one * 0.5f;
            page._title = UiFactory.Label(UiFactory.Box("Title", safe, middle, new Vector2(0f, 380f), new Vector2(1200f, 80f)), "", 54, TextAnchor.MiddleCenter);
            page._words = UiFactory.Label(UiFactory.Box("Words", safe, middle, new Vector2(0f, 295f), new Vector2(1200f, 80f)), "", 34, TextAnchor.MiddleCenter);
            for (int i = 0; i < Most; i++)
            {
                int k = i;
                page._buttons[i] = UiFactory.Button("", safe, middle, new Vector2(0f, 165f - i * 130f), new Vector2(1150f, 112f), false, out page._texts[i]);
                page._texts[i].alignment = TextAnchor.MiddleLeft;
                page._texts[i].fontSize = 36;
                page._texts[i].rectTransform.offsetMin = new Vector2(36f, 0f);
                page._notes[i] = UiFactory.Label(UiFactory.Rect("Note", page._buttons[i].transform, new Vector2(0.55f, 0f), new Vector2(0.97f, 1f)), "", 32, TextAnchor.MiddleRight);
                page._buttons[i].Tapped += () => page.Choose(k);
            }
            UiFactory.Button("Leave", safe, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(340f, 105f), false, out _).Tapped += page.Close;
            canvas.gameObject.SetActive(false);
            return page;
        }

        public void Show(string title, string words, params Row[] rows)
        {
            _rows = rows;
            _title.text = title;
            _words.text = words;
            for (int i = 0; i < Most; i++)
            {
                bool used = i < rows.Length;
                _buttons[i].gameObject.SetActive(used);
                if (!used) continue;
                bool can = rows[i].Chosen != null;
                _texts[i].text = rows[i].Text;
                _notes[i].text = rows[i].Note;
                _texts[i].color = new Color(1f, 1f, 1f, can ? 1f : 0.45f);
                _notes[i].color = can ? new Color(1f, 0.85f, 0.6f) : new Color(1f, 1f, 1f, 0.4f);
            }
            gameObject.SetActive(true);
            Time.timeScale = 0f;
        }

        public void Choose(int row)
        {
            if (row < _rows.Length) _rows[row].Chosen?.Invoke();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Time.timeScale = 1f;
        }
    }
}
