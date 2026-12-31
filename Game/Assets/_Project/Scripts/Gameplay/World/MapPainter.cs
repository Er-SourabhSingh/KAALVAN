using System.Collections.Generic;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Village;
using UnityEngine;

namespace Kaalvan.Gameplay.World
{
    /// <summary>Paints a map of the real ground in the way of old survey sheets: light from the north-west, height lines, water, paths, houses.</summary>
    public static class MapPainter
    {
        public const int Size = 384;
        private const float Between = 5f; // metres from line to line

        private static readonly Color Paper = new Color(0.90f, 0.84f, 0.68f), Wood = new Color(0.66f, 0.70f, 0.48f), Line = new Color(0.55f, 0.36f, 0.20f),
            Water = new Color(0.36f, 0.55f, 0.66f), Path = new Color(0.72f, 0.40f, 0.22f), House = new Color(0.50f, 0.13f, 0.09f), Wheat = new Color(0.93f, 0.80f, 0.42f), Yard = new Color(0.80f, 0.74f, 0.62f);

        /// <summary>Fills the texture row by row and tells how much is done.</summary>
        public static IEnumerable<float> Paint(Texture2D map, Land land, Vector2 centre, float half, bool houses)
        {
            float step = half * 2f / Size;
            var heights = new float[Size + 1, Size + 1];
            for (int j = 0; j <= Size; j++)
            {
                for (int i = 0; i <= Size; i++) heights[i, j] = land.SourceHeight(centre.x - half + i * step, centre.y - half + j * step);
                if (j % 4 == 0) yield return j * 0.4f / Size;
            }
            var pixels = new Color[Size * Size];
            for (int j = 0; j < Size; j++)
            {
                for (int i = 0; i < Size; i++)
                {
                    float x = centre.x - half + (i + 0.5f) * step, z = centre.y - half + (j + 0.5f) * step, h = heights[i, j];
                    float dx = (heights[i + 1, j] - h) / step, dz = (heights[i, j + 1] - h) / step;
                    float slope = Mathf.Sqrt(dx * dx + dz * dz), light = 1f + Mathf.Clamp((dx - dz) * 0.45f, -0.30f, 0.16f);
                    float grass = Mathf.Max(Land.Open(x, z), Mathf.InverseLerp(0.45f, 0.68f, Mathf.PerlinNoise(x * 0.027f + 11.2f, z * 0.027f + 91.4f) * 0.75f + Mathf.Clamp01(0.5f + (dx + dz) * 0.6f) * 0.35f)); // the same pattern as GroundCover, without its small parts
                    Color c = Color.Lerp(Wood, Paper, grass) * light;
                    // A height line is where the ground passes a round number of metres; steep ground makes it narrow.
                    float part = Mathf.Abs(Mathf.Repeat(h / Between + 0.5f, 1f) - 0.5f) * Between / Mathf.Max(slope, 0.06f);
                    bool strong = Mathf.RoundToInt(h / Between) % 5 == 0;
                    c = Color.Lerp(c, Line, Mathf.Clamp01((strong ? 1.5f : 0.9f) - part / step * 0.9f) * (strong ? 0.75f : 0.45f));
                    if (land.DistanceToTrail(x, z, out _) < 1f) c = Color.Lerp(c, Path, 0.85f);
                    if (land.DistanceToBrook(x, z, out _) < 2.2f) c = Water;
                    int what = houses ? VillagePlan.OnMap(x, z) : 0;
                    if (what == 1) c = Path; else if (what == 2) c = Yard; else if (what == 3) c = Wheat * light; else if (what == 4) c = House; else if (what == 5) c = Water;
                    c.a = 1f;
                    pixels[j * Size + i] = c;
                }
                if (j % 4 == 0) yield return 0.4f + j * 0.6f / Size;
            }
            map.SetPixels(pixels);
            map.Apply(true, true);
        }
    }
}
