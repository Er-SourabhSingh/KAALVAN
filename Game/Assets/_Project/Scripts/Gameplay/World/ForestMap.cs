using System.Collections.Generic;
using UnityEngine;

namespace Kaalvan.Gameplay.World
{
    /// <summary>
    /// The shape of the prototype forest: ground height, tracks and important places.
    /// The same seed always gives the same forest.
    /// </summary>
    public sealed class ForestMap
    {
        public const float HalfSize = 150f;
        public const float PlayableHalfSize = 132f;
        public const float Cell = 2f;
        public const int Vertices = 151;

        private static readonly Vector2[] TrailPoints =
        {
            new Vector2(5f, -99f), new Vector2(-22f, -62f), new Vector2(-8f, -25f),
            new Vector2(28f, 0f), new Vector2(14f, 34f), new Vector2(24f, 47f)
        };

        private readonly float[] _heights = new float[Vertices * Vertices];

        public int Seed { get; }
        public Vector2 PlayerStart => new Vector2(0f, -110f);
        public Vector2 HerdCentre => new Vector2(26f, 56f);

        /// <summary>The path the herd took, one point about every 0.5 m.</summary>
        public IReadOnlyList<Vector2> TrailPath { get; }

        public ForestMap(int seed)
        {
            Seed = seed;
            for (int z = 0; z < Vertices; z++)
                for (int x = 0; x < Vertices; x++)
                    _heights[z * Vertices + x] = RawHeight(x * Cell - HalfSize, z * Cell - HalfSize);
            TrailPath = BuildTrail();
        }

        public float VertexHeight(int x, int z) => _heights[z * Vertices + x];

        /// <summary>Exact height of the visible ground, using the same triangles as the mesh.</summary>
        public float HeightAt(float worldX, float worldZ)
        {
            float gx = Mathf.Clamp((worldX + HalfSize) / Cell, 0f, Vertices - 1.001f);
            float gz = Mathf.Clamp((worldZ + HalfSize) / Cell, 0f, Vertices - 1.001f);
            int x = (int)gx, z = (int)gz;
            float fx = gx - x, fz = gz - z;
            float h00 = VertexHeight(x, z), h11 = VertexHeight(x + 1, z + 1);
            if (fx > fz)
            {
                float h10 = VertexHeight(x + 1, z);
                return h00 + fx * (h10 - h00) + fz * (h11 - h10);
            }
            float h01 = VertexHeight(x, z + 1);
            return h00 + fz * (h01 - h00) + fx * (h11 - h01);
        }

        public Vector3 GroundPoint(Vector2 p) => new Vector3(p.x, HeightAt(p.x, p.y), p.y);

        public Vector3 NormalAt(float x, float z)
        {
            const float d = 0.5f;
            return new Vector3(HeightAt(x - d, z) - HeightAt(x + d, z), 2f * d,
                               HeightAt(x, z - d) - HeightAt(x, z + d)).normalized;
        }

        public float DistanceToTrail(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < TrailPath.Count; i++)
                best = Mathf.Min(best, (TrailPath[i] - p).sqrMagnitude);
            return Mathf.Sqrt(best);
        }

        private float RawHeight(float x, float z)
        {
            float o = 500f + Seed * 17.3f;
            float h = Mathf.PerlinNoise(x * 0.012f + o, z * 0.012f + o) * 11f
                    + Mathf.PerlinNoise(x * 0.045f + o, z * 0.045f - o) * 1.6f;
            // Steep rocky rim: the natural reason why the player cannot leave.
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - PlayableHalfSize;
            if (edge > 0f) h += edge * 1.6f;
            return h;
        }

        private static List<Vector2> BuildTrail()
        {
            var path = new List<Vector2>();
            int last = TrailPoints.Length - 1;
            for (int i = 0; i < last; i++)
            {
                Vector2 a = TrailPoints[Mathf.Max(i - 1, 0)], b = TrailPoints[i];
                Vector2 c = TrailPoints[i + 1], d = TrailPoints[Mathf.Min(i + 2, last)];
                int steps = Mathf.CeilToInt(Vector2.Distance(b, c) / 0.5f);
                for (int s = 0; s < steps; s++) path.Add(CatmullRom(a, b, c, d, s / (float)steps));
            }
            path.Add(TrailPoints[last]);
            return path;
        }

        private static Vector2 CatmullRom(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2
                           + (3f * b - a - 3f * c + d) * t3);
        }
    }
}
