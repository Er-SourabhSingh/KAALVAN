using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>What the menu can offer. Given by the game, so the menu knows no missions itself.</summary>
    public sealed class MenuOffer
    {
        public sealed class Chapter
        {
            public string Title, Note;
            /// <summary>Null when it is not built yet.</summary>
            public Action Start;
        }

        /// <summary>Null when nothing is saved.</summary>
        public Action Continue;
        public string ContinueNote = "";
        public Chapter[] Chapters;
        public Action Walk, Roam;
    }

    /// <summary>The first screen: go on, start a mission, settings, help, and thanks to those whose work is used.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private const string Help =
            "Left side of the screen: walk.   Right side: look around.   The small map shows the way; touch it for the large map.\n\n" +
            "The running man, the crouching man and the jumping man do what they show. Crouching makes you quiet and steadies the gun. " +
            "At a tree a climbing man appears; in the tree, push the stick up or down. At a door, a door appears.\n\n" +
            "The cross brings the gun to your shoulder. Put the bright bead into the notch and on the target, then touch the bullet.\n" +
            "An animal dies only from a hit in the head or the heart area, just behind and below the shoulder. This rifle shoots a little high. Aim a little low.\n\n" +
            "In the village people work only while you guard them. A shot frightens everybody, and it kills people and cattle as well.\n" +
            "Free roaming: the headman gives work and pays in annas; the storeman sells cartridges and a second gun.\n\n" +
            "Your heart moves the sights. Stand still and it slows down.";
        private const string About =
            "After chapter 1 of \"Man-Eaters of Kumaon\" by Jim Corbett, about 1907. Places and events follow the chapter; distances and some details are changed for the game.\n\n" +
            "The game tells of people killed by a tigress, of fear and of hunting. Today tigers are rare and protected.\n\n" +
            "Land heights: Mapzen terrain tiles and their sources.   Map data © OpenStreetMap contributors.\n" +
            "Pictures of ground, bark, rocks and ferns: Poly Haven (CC0).   Human body: MakeHuman (CC0).\n" +
            "Sound recordings: Joseph Sardin, BigSoundBank (CC0); Fantozzi's footsteps, OpenGameArt (CC0).";

        private GameObject _main, _page, _chapters, _ask;
        private SettingsPage _settings;
        private Text _pageText;
        private int _row;

        public static MainMenu Show(Texture picture, MenuOffer offer)
        {
            RectTransform canvas = UiFactory.Canvas("Menu");
            canvas.GetComponent<Canvas>().sortingOrder = 50;
            var menu = canvas.gameObject.AddComponent<MainMenu>();
            UiFactory.Paint(UiFactory.Rect("Dark", canvas, Vector2.zero, Vector2.one), new Color(0.03f, 0.04f, 0.03f, 1f), false, true);
            if (picture != null)
            {
                RectTransform back = UiFactory.Rect("Picture", canvas, Vector2.zero, Vector2.one);
                var image = back.gameObject.AddComponent<RawImage>();
                image.texture = picture;
                image.color = new Color(0.62f, 0.60f, 0.56f);
                image.raycastTarget = false;
                var fit = back.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = picture.width / (float)picture.height;
            }
            RectTransform safe = UiFactory.Rect("Safe", canvas, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();
            menu.BuildMain(safe, offer);
            menu.BuildChapters(safe, offer);
            menu._settings = SettingsPage.Build(safe, () => menu.Back());

            RectTransform page = UiFactory.Rect("Page", safe, Vector2.zero, Vector2.one);
            UiFactory.Paint(page, new Color(0.02f, 0.025f, 0.02f, 0.86f), false, true);
            menu._page = page.gameObject;
            menu._pageText = UiFactory.Label(UiFactory.Box("Text", page, Vector2.one * 0.5f, new Vector2(0f, 50f), new Vector2(1420f, 760f)), "", 34, TextAnchor.MiddleLeft);
            menu._pageText.lineSpacing = 1.12f;
            UiFactory.Button("Back", page, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(320f, 100f), false, out _).Tapped += menu.Back;
            menu._page.SetActive(false);
            return menu;
        }

        private void BuildMain(Transform safe, MenuOffer offer)
        {
            RectTransform main = UiFactory.Rect("Main", safe, Vector2.zero, Vector2.one);
            _main = main.gameObject;
            var left = new Vector2(0f, 1f);
            UiFactory.Label(UiFactory.Box("Title", main, left, new Vector2(110f, -80f), new Vector2(1000f, 130f)), "KAALVAN", 112, TextAnchor.UpperLeft);
            UiFactory.Label(UiFactory.Box("Subtitle", main, left, new Vector2(116f, -210f), new Vector2(1000f, 60f)), "The Champawat Man-Eater, 1907", 40, TextAnchor.UpperLeft);
            if (offer.Continue != null)
            {
                Line(main, "Continue", () => { Close(); offer.Continue(); });
                UiFactory.Label(UiFactory.Box("Saved", main, left, new Vector2(660f, -300f), new Vector2(900f, 92f)), offer.ContinueNote, 32, TextAnchor.MiddleLeft);
            }
            Line(main, "New game", () => Turn(_chapters));
            Line(main, "Free roaming", () => { Close(); offer.Roam(); });
            Line(main, "Walk in the gorge", () => { Close(); offer.Walk(); });
            Line(main, "Settings", () => { _main.SetActive(false); _settings.Show(true); });
            Line(main, "How to play", () => Open(Help));
            Line(main, "About and thanks", () => Open(About));
        }

        private void BuildChapters(Transform safe, MenuOffer offer)
        {
            RectTransform page = UiFactory.Rect("Chapters", safe, Vector2.zero, Vector2.one);
            UiFactory.Paint(page, new Color(0.02f, 0.025f, 0.02f, 0.86f), false, true);
            _chapters = page.gameObject;
            UiFactory.Label(UiFactory.Box("Title", page, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1200f, 80f)), "Choose a mission", 54, TextAnchor.UpperCenter);

            RectTransform ask = UiFactory.Box("Ask", page, Vector2.one * 0.5f, Vector2.zero, new Vector2(1000f, 420f));
            for (int i = 0; i < offer.Chapters.Length; i++)
            {
                MenuOffer.Chapter c = offer.Chapters[i];
                var at = new Vector2((i % 2 == 0 ? -1f : 1f) * 425f, -145f - i / 2 * 108f);
                TapButton b = UiFactory.Button(c.Title, page, new Vector2(0.5f, 1f), at, new Vector2(820f, 98f), false, out Text label);
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(30f, 0f);
                label.fontSize = 32;
                UiFactory.Label(UiFactory.Rect("Note", b.transform, new Vector2(0.62f, 0f), new Vector2(0.97f, 1f)), c.Note, 26, TextAnchor.MiddleRight).color = c.Start == null ? new Color(1f, 1f, 1f, 0.4f) : new Color(1f, 0.85f, 0.6f);
                if (c.Start == null) { label.color = new Color(1f, 1f, 1f, 0.45f); continue; }
                b.Tapped += () =>
                {
                    if (offer.Continue == null) { Close(); c.Start(); return; }
                    _start = c.Start;
                    _ask.SetActive(true);
                };
            }
            UiFactory.Button("Back", page, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(320f, 95f), false, out _).Tapped += Back;

            ask.SetAsLastSibling();
            UiFactory.Paint(ask, new Color(0.05f, 0.06f, 0.05f, 0.98f), false, true);
            UiFactory.Label(UiFactory.Box("Text", ask, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(880f, 160f)), "A new start replaces your saved place.\nBegin?", 38, TextAnchor.MiddleCenter);
            UiFactory.Button("Begin", ask, new Vector2(0f, 0f), new Vector2(90f, 60f), new Vector2(370f, 110f), false, out _).Tapped += () => { Close(); _start(); };
            UiFactory.Button("No", ask, new Vector2(1f, 0f), new Vector2(-90f, 60f), new Vector2(370f, 110f), false, out _).Tapped += () => _ask.SetActive(false);
            _ask = ask.gameObject;
            _ask.SetActive(false);
            _chapters.SetActive(false);
        }

        private Action _start;

        private void Line(Transform parent, string text, Action tapped) =>
            UiFactory.Button(text, parent, new Vector2(0f, 1f), new Vector2(110f, -300f - _row++ * 102f), new Vector2(520f, 92f), false, out _).Tapped += tapped;

        private void Open(string text)
        {
            _pageText.text = text;
            Turn(_page);
        }

        private void Turn(GameObject to)
        {
            _main.SetActive(false);
            to.SetActive(true);
        }

        /// <summary>For the automatic check: shows the list of missions.</summary>
        public void ShowChapters() => Turn(_chapters);
        public void ShowSettings() { Turn(_settings.gameObject); _settings.Show(true); }

        public void Back()
        {
            _page.SetActive(false);
            _chapters.SetActive(false);
            _ask.SetActive(false);
            _settings.Show(false);
            _main.SetActive(true);
        }

        private void Close() => Destroy(gameObject);
    }
}
