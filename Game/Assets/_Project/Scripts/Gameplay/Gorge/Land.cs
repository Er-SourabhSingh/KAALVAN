using System;
using System.Collections.Generic;
using Kaalvan.Gameplay.Village;
using UnityEngine;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>
    /// The real 5 x 5 km land. x is east and z is north, in metres from the gorge; heights are metres above it.
    /// The data has one height every 25 m. Small bumps and a narrow animal trail are added, always less than 1 m.
    /// </summary>
    public sealed class Land
    {
        public const float TrailHalfWidth = 0.8f;
        private const float TrailShoulder = 1.6f;
        private const float MaxChange = 0.9f;
        public const float BrookHalfWidth = 1.7f;
        private const float BrookBank = 2.4f, BrookDepth = 0.8f, WaterBelow = 0.45f;

        /// <summary>Open grass where the last hunt is played: x, z of both ends and the half width, in metres.</summary>
        private static readonly float[][] Glades =
        {
            new[] { 112f, -168f, 140f, -128f, 24f }, new[] { 128f, -150f, 205f, -98f, 15f },
            new[] { 112f, -168f, 96f, -132f, 12f }, new[] { 62f, -198f, 112f, -168f, 7f }, new[] { 140f, -128f, 160f, -78f, 7f },
            new[] { 128f, -158f, 226f, -122f, 15f }, // here the beaters can be seen
            // The long shot over the valley (SPEC-29): the line of the bullet, the slope of the ghooral, and the way down to the pine.
            new[] { -280f, -430f, -343f, -258f, 15f }, new[] { -368f, -262f, -316f, -250f, 20f }, new[] { -210f, -449f, -280f, -430f, 7f }
        };

        private readonly int _columns, _rows;
        private readonly float _cell, _west, _north;
        private readonly float[] _heights;
        private readonly List<Vector3> _trail = new List<Vector3>();
        private readonly Dictionary<Vector2Int, List<int>> _trailCells = new Dictionary<Vector2Int, List<int>>();
        private readonly List<Vector3> _brook = new List<Vector3>();
        private readonly Dictionary<Vector2Int, List<int>> _brookCells = new Dictionary<Vector2Int, List<int>>();

        /// <summary>Height above the sea of the point (0, 0).</summary>
        public float BaseHeight { get; }

        /// <summary>The main stream from the real drainage, upstream first. x is east, y is north.</summary>
        public Vector2[] Stream { get; }

        /// <summary>Middle line of the animal trail, one point each metre, from south to north.</summary>
        public IReadOnlyList<Vector3> Trail => _trail;

        /// <summary>Middle of the water surface near the gorge, one point every 2 m, upstream first.</summary>
        public IReadOnlyList<Vector3> Brook => _brook;

        public Land(byte[] data)
        {
            int at = 0;
            int Int() { int v = BitConverter.ToInt32(data, at); at += 4; return v; }
            float Float() { float v = BitConverter.ToSingle(data, at); at += 4; return v; }
            _columns = Int();
            _rows = Int();
            _cell = Float();
            _west = Float();
            _north = Float();
            BaseHeight = Float();
            _heights = new float[_columns * _rows];
            for (int i = 0; i < _heights.Length; i++) _heights[i] = Float();
            Stream = new Vector2[Int()];
            for (int i = 0; i < Stream.Length; i++) Stream[i] = new Vector2(Float(), Float());
            TraceTrail(110);
            TraceBrook(300f);
        }

        /// <summary>The measured land only, as a smooth surface through the data points.</summary>
        public float SourceHeight(float x, float z)
        {
            float u = Mathf.Clamp((x - _west) / _cell, 0f, _columns - 1.001f);
            float v = Mathf.Clamp((_north - z) / _cell, 0f, _rows - 1.001f);
            int i = (int)u, j = (int)v;
            float a = u - i, b = v - j;
            return Cubic(Row(i, j - 1, a), Row(i, j, a), Row(i, j + 1, a), Row(i, j + 2, a), b);
        }

        /// <summary>The ground the player walks on.</summary>
        public float Height(float x, float z)
        {
            float source = SourceHeight(x, z);
            float bumps = (Mathf.PerlinNoise(x * 0.11f + 71.3f, z * 0.11f + 13.7f) - 0.5f) * 0.9f
                        + (Mathf.PerlinNoise(x * 0.43f + 5.1f, z * 0.43f + 47.9f) - 0.5f) * 0.22f;
            float height = source + bumps;
            float distance = DistanceToTrail(x, z, out float level);
            if (distance < TrailHalfWidth + TrailShoulder)
                height = Mathf.Lerp(level, height, Mathf.SmoothStep(0f, 1f, (distance - TrailHalfWidth) / TrailShoulder));
            height = source + Mathf.Clamp(height - source, -MaxChange, MaxChange);
            distance = DistanceToBrook(x, z, out level);
            if (distance > 8f) return VillagePlan.Shape(this, x, z, height);
            // Where the stream data was corrected, the banks reach further out.
            float bed = level + WaterBelow - BrookDepth, bank = Mathf.Min(6.5f, BrookBank + Mathf.Max(0f, Mathf.Abs(bed - source) - 1f) * 2.5f);
            return Mathf.Lerp(bed, height, Mathf.SmoothStep(0f, 1f, (distance - BrookHalfWidth * 0.6f) / bank));
        }

        public Vector3 Point(float x, float z) => new Vector3(x, Height(x, z), z);

        public Vector3 Normal(float x, float z, float step = 0.5f) => new Vector3(
            Height(x - step, z) - Height(x + step, z), step * 2f, Height(x, z - step) - Height(x, z + step)).normalized;

        /// <summary>Distance to the trail in metres, or a large number when it is not near.</summary>
        public float DistanceToTrail(float x, float z, out float level) => Distance(_trail, _trailCells, x, z, out level);

        /// <summary>Distance to the middle of the stream and the height of its water there.</summary>
        public float DistanceToBrook(float x, float z, out float level) => Distance(_brook, _brookCells, x, z, out level);

        /// <summary>1 in the middle of an open place, 0 in the forest.</summary>
        public static float Open(float x, float z)
        {
            float open = VillagePlan.Open(x, z);
            foreach (float[] g in Glades)
            {
                float dx = g[2] - g[0], dz = g[3] - g[1], t = Mathf.Clamp01(((x - g[0]) * dx + (z - g[1]) * dz) / (dx * dx + dz * dz));
                float ex = g[0] + dx * t - x, ez = g[1] + dz * t - z;
                open = Mathf.Max(open, Mathf.InverseLerp(g[4] + 5f, g[4] - 2f, Mathf.Sqrt(ex * ex + ez * ez)));
            }
            return open;
        }

        private static float Distance(List<Vector3> line, Dictionary<Vector2Int, List<int>> cells, float x, float z, out float level)
        {
            float best = 100f;
            level = 0f;
            if (!cells.TryGetValue(TrailCell(x, z), out List<int> near)) return best;
            foreach (int i in near)
            {
                Vector3 a = line[i], b = line[i + 1];
                float dx = b.x - a.x, dz = b.z - a.z;
                float t = Mathf.Clamp01(((x - a.x) * dx + (z - a.z) * dz) / (dx * dx + dz * dz));
                float ex = a.x + dx * t - x, ez = a.z + dz * t - z;
                float distance = Mathf.Sqrt(ex * ex + ez * ez);
                if (distance >= best) continue;
                best = distance;
                level = Mathf.Lerp(a.y, b.y, t);
            }
            return best;
        }

        /// <summary>Animals cross a steep side along one level, so the trail follows the height of the middle point.</summary>
        private void TraceTrail(int metresEachWay)
        {
            float level = SourceHeight(0f, 0f);
            for (int way = -1; way <= 1; way += 2)
            {
                var part = new List<Vector3>();
                Vector2 p = Vector2.zero, heading = Vector2.up * way;
                for (int i = 0; i < metresEachWay; i++)
                {
                    const float d = 6f;
                    var up = new Vector2(SourceHeight(p.x + d, p.y) - SourceHeight(p.x - d, p.y),
                                         SourceHeight(p.x, p.y + d) - SourceHeight(p.x, p.y - d)) / (2f * d);
                    float steep = Mathf.Max(up.magnitude, 0.05f);
                    var along = new Vector2(-up.y, up.x) / steep;
                    if (Vector2.Dot(along, heading) < 0f) along = -along;
                    Vector2 back = up / steep * Mathf.Clamp((level - SourceHeight(p.x, p.y)) / steep, -1f, 1f) * 0.3f;
                    heading = Vector2.Lerp(heading, (along + back).normalized, 0.35f).normalized;
                    p += heading;
                    part.Add(new Vector3(p.x, SourceHeight(p.x, p.y), p.y));
                }
                if (way < 0) { part.Reverse(); _trail.AddRange(part); _trail.Add(new Vector3(0f, level, 0f)); }
                else _trail.AddRange(part);
            }
            Sort(_trail, _trailCells, 1);
        }

        /// <summary>The measured stream line, cut into short steps. Its level is an average, because 25 m data makes small false steps.</summary>
        private void TraceBrook(float reach)
        {
            var line = new List<Vector2>();
            for (int i = 0; i + 1 < Stream.Length; i++)
            {
                if (Stream[i].magnitude > reach) continue;
                int steps = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(Stream[i], Stream[i + 1]) / 2f));
                for (int k = 0; k < steps; k++) line.Add(Vector2.Lerp(Stream[i], Stream[i + 1], k / (float)steps));
            }
            // Water never runs uphill, but 25 m data has false pits and sills. The level lies half way between filling the pits and cutting the sills.
            int n = line.Count;
            var smooth = new float[n];
            var filled = new float[n];
            for (int i = 0; i < n; i++)
                for (int k = -3; k <= 3; k++) smooth[i] += SourceHeight(line[Mathf.Clamp(i + k, 0, n - 1)].x, line[Mathf.Clamp(i + k, 0, n - 1)].y) / 7f;
            for (int i = n - 1; i >= 0; i--) filled[i] = i == n - 1 ? smooth[i] : Mathf.Max(smooth[i], filled[i + 1]);
            float cut = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                cut = Mathf.Min(cut, smooth[i]);
                _brook.Add(new Vector3(line[i].x, (filled[i] + cut) / 2f - WaterBelow, line[i].y));
            }
            Sort(_brook, _brookCells, 2);
        }

        private static void Sort(List<Vector3> line, Dictionary<Vector2Int, List<int>> cells, int reach)
        {
            for (int i = 0; i + 1 < line.Count; i++)
                for (int a = -reach; a <= reach; a++)
                    for (int b = -reach; b <= reach; b++)
                    {
                        Vector2Int key = TrailCell(line[i].x, line[i].z) + new Vector2Int(a, b);
                        if (!cells.TryGetValue(key, out List<int> list)) cells[key] = list = new List<int>();
                        list.Add(i);
                    }
        }

        private static Vector2Int TrailCell(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / 4f), Mathf.FloorToInt(z / 4f));

        private float Row(int i, int j, float t) => Cubic(Data(i - 1, j), Data(i, j), Data(i + 1, j), Data(i + 2, j), t);

        private float Data(int i, int j) =>
            _heights[Mathf.Clamp(j, 0, _rows - 1) * _columns + Mathf.Clamp(i, 0, _columns - 1)];

        private static float Cubic(float a, float b, float c, float d, float t) =>
            b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
    }
}
