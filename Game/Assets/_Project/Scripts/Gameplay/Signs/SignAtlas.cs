using UnityEngine;

namespace Kaalvan.Gameplay.Signs
{
    /// <summary>One small picture that holds all flat signs, drawn by calculation (SPEC-30).</summary>
    public static class SignAtlas
    {
        public const int Size = 512, Across = 4;
        public enum Cell { Print, OldPrint, Blood, Drag, Earth, Pressed, Leaf, Plain }

        private static Texture2D _picture;

        public static Texture2D Picture => _picture != null ? _picture : _picture = Draw();

        /// <summary>The part of the picture that holds a cell, a little smaller, so that neighbours never show.</summary>
        public static Rect Uv(Cell c)
        {
            const float side = 1f / Across, edge = 2f / Size;
            int i = (int)c;
            return new Rect(i % Across * side + edge, i / Across * side + edge, side - 2f * edge, side - 2f * edge);
        }

        private static Texture2D Draw()
        {
            const int part = Size / Across;
            var pixels = new Color32[Size * Size];
            for (int c = 0; c <= (int)Cell.Plain; c++)
                for (int y = 0; y < part; y++)
                    for (int x = 0; x < part; x++)
                    {
                        float u = (x + 0.5f) / part * 2f - 1f, v = (y + 0.5f) / part * 2f - 1f;
                        pixels[(c / Across * part + y) * Size + c % Across * part + x] = At((Cell)c, u, v);
                    }
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "Signs", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels32(pixels);
            t.Apply(true, true);
            return t;
        }

        private static float Noise(float x, float y) => Mathf.PerlinNoise(x + 37.2f, y + 11.7f);
        private static Color Ink(float r, float g, float b, float a) => new Color(r, g, b, Mathf.Clamp01(a));

        /// <param name="u">-1 left to 1 right.</param>
        /// <param name="v">-1 back to 1 front.</param>
        private static Color At(Cell c, float u, float v)
        {
            float round = Mathf.Sqrt(u * u + v * v);
            switch (c)
            {
                case Cell.Print: return Print(u, v, 0.07f, 0.95f);
                case Cell.OldPrint: return Print(u + (Noise(u * 3f, v * 3f) - 0.5f) * 0.12f, v + (Noise(u * 3f + 9f, v * 3f) - 0.5f) * 0.12f, 0.22f, 0.7f);
                case Cell.Blood:
                {
                    float edge = 0.42f + 0.38f * Noise(u * 2.3f, v * 2.3f);
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(edge - 0.06f, edge + 0.02f, round));
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 drop = new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f)) * (0.72f + 0.04f * i);
                        a = Mathf.Max(a, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.03f, 0.03f + 0.012f * i + 0.03f, (new Vector2(u, v) - drop).magnitude)));
                    }
                    return Ink(0.13f, 0.018f, 0.014f, a * 0.92f);
                }
                case Cell.Drag:
                {
                    float streak = Noise(u * 9f, v * 0.6f), a = Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(u)) * 2.2f) * Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(v) + 0.15f * streak - 0.1f) * 4f) * (0.35f + 0.65f * streak);
                    return Ink(0.14f, 0.095f, 0.06f, a * 0.85f);
                }
                case Cell.Earth:
                {
                    float fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.45f, 0.85f, round + (Noise(u * 3f, v * 3f) - 0.5f) * 0.45f));
                    float grain = 0.85f + 0.3f * Noise(u * 22f, v * 22f);
                    return Ink(0.44f * grain, 0.335f * grain, 0.23f * grain, fade * 0.94f);
                }
                case Cell.Pressed:
                {
                    float fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.6f, 0.95f, round + (Noise(u * 4f, v * 4f) - 0.5f) * 0.3f));
                    float blade = Noise(u * 4f + v * 3f, v * 26f - u * 12f);
                    return Ink(0.30f + 0.28f * blade, 0.28f + 0.23f * blade, 0.13f + 0.11f * blade, fade * 0.9f);
                }
                case Cell.Leaf:
                {
                    float wide = 0.42f * Mathf.Sqrt(Mathf.Clamp01(1f - v * v)) * (1f - 0.25f * v) + 0.03f * Mathf.Sin(v * 30f);
                    float vein = Mathf.Abs(u) < 0.03f ? 1.25f : 0.92f + 0.16f * Mathf.Abs(Mathf.Sin((v - Mathf.Abs(u)) * 14f));
                    return Ink(0.72f * vein, 0.72f * vein, 0.72f * vein, Mathf.Abs(u) < wide ? 1f : 0f);
                }
                default: return Color.white;
            }
        }

        /// <summary>A cat's print: a broad pad with three lobes behind, four toes, no claws. The second toe from the inside stands furthest forward.</summary>
        private static Color Print(float u, float v, float soft, float strength)
        {
            float Oval(float x, float y, float wide, float tall, float turn)
            {
                float a = turn * Mathf.Deg2Rad, dx = u - x, dy = v - y, p = (dx * Mathf.Cos(a) + dy * Mathf.Sin(a)) / wide, q = (dy * Mathf.Cos(a) - dx * Mathf.Sin(a)) / tall;
                return 1f - Mathf.Sqrt(p * p + q * q); // above 0 is inside
            }
            float pad = Mathf.Max(Oval(0f, -0.24f, 0.40f, 0.27f, 0f), Mathf.Max(Oval(-0.25f, -0.40f, 0.20f, 0.19f, 0f), Mathf.Max(Oval(0.25f, -0.40f, 0.20f, 0.19f, 0f), Oval(0f, -0.42f, 0.19f, 0.18f, 0f))));
            float toes = Mathf.Max(Mathf.Max(Oval(-0.57f, 0.10f, 0.145f, 0.20f, 18f), Oval(-0.21f, 0.45f, 0.15f, 0.21f, 6f)), Mathf.Max(Oval(0.20f, 0.52f, 0.15f, 0.21f, -5f), Oval(0.56f, 0.20f, 0.145f, 0.20f, -18f)));
            float deep = Mathf.Max(pad * 1.6f, toes), inside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-soft, soft, deep));
            float rim = Mathf.Clamp01(1f - Mathf.Abs(deep + 0.16f) / 0.15f) * (1f - inside);
            Color floor = Color.Lerp(new Color(0.115f, 0.08f, 0.052f), new Color(0.16f, 0.115f, 0.075f), Mathf.Clamp01(deep)), wall = new Color(0.46f, 0.35f, 0.24f);
            Color c = Color.Lerp(wall, floor, inside);
            c.a = Mathf.Max(inside, rim * 0.5f) * strength;
            return c;
        }
    }
}
