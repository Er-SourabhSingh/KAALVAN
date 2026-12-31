using System.Collections.Generic;
using UnityEngine;

namespace Kaalvan.UI
{
    /// <summary>Button pictures from Resources/Icons, made by icons.py.</summary>
    internal static class Icons
    {
        private static readonly Dictionary<string, Sprite> Loaded = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (Loaded.TryGetValue(name, out Sprite s) && s != null) return s;
            var picture = Resources.Load<Texture2D>("Icons/" + name);
            if (picture == null) { Debug.LogError("Missing button picture: " + name); return null; }
            return Loaded[name] = Sprite.Create(picture, new Rect(0f, 0f, picture.width, picture.height), Vector2.one * 0.5f);
        }
    }
}
