using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>The first screen: what to play, how to play it, and thanks to those whose work is used.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private const string Help =
            "Left side of the screen: walk.   Right side: look around.\n\n" +
            "CROUCH makes you quiet and steadies the gun.\n" +
            "AIM brings the gun to your shoulder. Put the bright bead into the notch and on the target, then FIRE.\n\n" +
            "An animal dies only from a hit in the head or the heart area, just behind and below the shoulder.\n" +
            "This rifle shoots a little high. Aim a little low.\n\n" +
            "In the village: people work only while you guard them. A shot frightens everybody.\n\n" +
            "Your heart moves the sights. Stand still and it slows down.";
        private const string About =
            "After chapter 1 of \"Man-Eaters of Kumaon\" by Jim Corbett, about 1907. Places and events follow the chapter; distances and some details are changed for the game.\n\n" +
            "The game tells of people killed by a tigress, of fear and of hunting. Today tigers are rare and protected.\n\n" +
            "Land heights: Mapzen terrain tiles and their sources.   Map data © OpenStreetMap contributors.\n" +
            "Pictures of ground, bark, rocks and ferns: Poly Haven (CC0).   Human body: MakeHuman (CC0).\n" +
            "Sound recordings: Joseph Sardin, BigSoundBank (CC0); Fantozzi's footsteps, OpenGameArt (CC0).";

        private GameObject _main, _page;
        private Text _pageText;

        public static MainMenu Show(Texture picture, Action village, Action hunt, Action walk)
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

            RectTransform main = UiFactory.Rect("Main", safe, Vector2.zero, Vector2.one);
            menu._main = main.gameObject;
            var left = new Vector2(0f, 1f);
            UiFactory.Label(UiFactory.Box("Title", main, left, new Vector2(110f, -110f), new Vector2(1000f, 130f)), "KAALVAN", 112, TextAnchor.UpperLeft);
            UiFactory.Label(UiFactory.Box("Subtitle", main, left, new Vector2(116f, -240f), new Vector2(1000f, 60f)), "The Champawat Man-Eater, 1907", 40, TextAnchor.UpperLeft);
            menu.Line(main, 0, "Closed doors", () => { menu.Close(); village(); });
            menu.Line(main, 1, "The last hunt", () => { menu.Close(); hunt(); });
            menu.Line(main, 2, "Walk in the gorge", () => { menu.Close(); walk(); });
            menu.Line(main, 3, "How to play", () => menu.Open(Help));
            menu.Line(main, 4, "About and thanks", () => menu.Open(About));

            RectTransform page = UiFactory.Rect("Page", safe, Vector2.zero, Vector2.one);
            UiFactory.Paint(page, new Color(0.02f, 0.025f, 0.02f, 0.86f), false, true);
            menu._page = page.gameObject;
            menu._pageText = UiFactory.Label(UiFactory.Box("Text", page, Vector2.one * 0.5f, new Vector2(0f, 50f), new Vector2(1420f, 760f)), "", 34, TextAnchor.MiddleLeft);
            menu._pageText.lineSpacing = 1.15f;
            UiFactory.Button("Back", page, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(320f, 100f), false, out _).Tapped += () => { menu._page.SetActive(false); menu._main.SetActive(true); };
            menu._page.SetActive(false);
            return menu;
        }

        private void Line(Transform parent, int row, string text, Action tapped) =>
            UiFactory.Button(text, parent, new Vector2(0f, 1f), new Vector2(110f, -340f - row * 122f), new Vector2(520f, 108f), false, out _).Tapped += tapped;

        private void Open(string text)
        {
            _pageText.text = text;
            _main.SetActive(false);
            _page.SetActive(true);
        }

        private void Close() => Destroy(gameObject);
    }
}
