using System;
using System.Collections.Generic;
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

        private readonly int _columns, _rows;
        private readonly float _cell, _west, _north;
        private readonly float[] _heights;
        private readonly List<Vector3> _trail = new List<Vector3>();
        private readonly Dictionary<Vector2Int, List<int>> _trailCells = new Dictionary<Vector2Int, List<int>>();

        /// <summary>Height above the sea of the point (0, 0).</summary>
        public float BaseHeight { get; }

        /// <summary>The main stream from the real drainage, upstream first. x is east, y is north.</summary>
        public Vector2[] Stream { get; }

        /// <summary>Middle line of the animal trail, one point each metre, from south to north.</summary>
        public IReadOnlyList<Vector3> Trail => _trail;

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
            return source + Mathf.Clamp(height - source, -MaxChange, MaxChange);
        }

        public Vector3 Point(float x, float z) => new Vector3(x, Height(x, z), z);

        public Vector3 Normal(float x, float z, float step = 0.5f) => new Vector3(
            Height(x - step, z) - Height(x + step, z), step * 2f, Height(x, z - step) - Height(x, z + step)).normalized;

        /// <summary>Distance to the trail in metres, or a large number when it is not near.</summary>
        public float DistanceToTrail(float x, float z, out float level)
        {
            float best = 100f;
            level = 0f;
            if (!_trailCells.TryGetValue(TrailCell(x, z), out List<int> near)) return best;
            foreach (int i in near)
            {
                Vector3 a = _trail[i], b = _trail[i + 1];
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
            for (int i = 0; i + 1 < _trail.Count; i++)
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                    {
                        Vector2Int key = TrailCell(_trail[i].x, _trail[i].z) + new Vector2Int(a, b);
                        if (!_trailCells.TryGetValue(key, out List<int> list)) _trailCells[key] = list = new List<int>();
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
