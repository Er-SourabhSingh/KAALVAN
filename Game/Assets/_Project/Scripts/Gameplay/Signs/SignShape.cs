using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kaalvan.Gameplay.Signs
{
    /// <summary>Collects the points of one sign. Flat parts follow the ground.</summary>
    public sealed class SignShape
    {
        public const float Lift = 0.008f;

        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<Color> _colours = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private readonly Vector3 _origin;
        private readonly Func<float, float, float> _height;

        public SignShape(Vector3 origin, Func<float, float, float> height) { _origin = origin; _height = height; }

        public bool Empty => _triangles.Count == 0;

        private int Point(Vector3 world, Vector2 uv, Color colour)
        {
            _points.Add(world - _origin);
            _uv.Add(uv);
            _colours.Add(colour.linear); // points are not converted by themselves, as pictures are
            return _points.Count - 1;
        }

        private void Four(int a, int b, int c, int d) => _triangles.AddRange(new[] { a, b, c, a, c, d });

        public Vector3 On(Vector2 p, float up = 0f) => new Vector3(p.x, _height(p.x, p.y) + up, p.y);

        /// <summary>A picture laid on the ground. Later ones lie over earlier ones.</summary>
        public void Lay(SignAtlas.Cell cell, Vector2 at, Vector2 ahead, float wide, float deep, Color tint, bool mirrored = false)
        {
            Rect r = SignAtlas.Uv(cell);
            Vector2 side = new Vector2(ahead.y, -ahead.x);
            int nx = Mathf.Clamp(Mathf.CeilToInt(wide / 0.2f), 2, 14), ny = Mathf.Clamp(Mathf.CeilToInt(deep / 0.2f), 2, 20), first = _points.Count;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float s = (float)i / nx, t = (float)j / ny;
                    Vector2 p = at + side * ((s - 0.5f) * wide) + ahead * ((t - 0.5f) * deep);
                    Point(On(p, Lift), new Vector2(Mathf.Lerp(r.xMin, r.xMax, mirrored ? 1f - s : s), Mathf.Lerp(r.yMin, r.yMax, t)), tint);
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = first + j * (nx + 1) + i;
                    Four(a, a + nx + 1, a + nx + 2, a + 1);
                }
        }

        /// <summary>A leaf or blade in the air or on the ground: one cut-out picture.</summary>
        public void Leaf(Vector3 foot, Vector3 along, Vector3 side, Color tint)
        {
            Rect r = SignAtlas.Uv(SignAtlas.Cell.Leaf);
            int a = Point(foot - side, new Vector2(r.xMin, r.yMin), tint), b = Point(foot - side + along, new Vector2(r.xMin, r.yMax), tint);
            int c = Point(foot + side + along, new Vector2(r.xMax, r.yMax), tint), d = Point(foot + side, new Vector2(r.xMax, r.yMin), tint);
            Four(a, b, c, d);
        }

        private static Vector2 Plain => SignAtlas.Uv(SignAtlas.Cell.Plain).center;

        /// <summary>A twig from a to b, with a cap of another colour at its thick end.</summary>
        public void Twig(Vector3 a, Vector3 b, float from, float to, int sides, Color colour, Color cap)
        {
            Vector3 way = (b - a).normalized, x = Vector3.Cross(way, Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right).normalized, y = Vector3.Cross(way, x);
            int first = _points.Count;
            for (int i = 0; i < sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                Vector3 o = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                Point(a + o * from, Plain, colour);
                Point(b + o * to, Plain, colour);
            }
            for (int i = 0; i < sides; i++)
            {
                int p = first + i * 2, q = first + (i + 1) % sides * 2;
                Four(p, p + 1, q + 1, q);
            }
            int middle = Point(a - way * from * 0.4f, Plain, cap), ring = _points.Count;
            for (int i = 0; i < sides; i++) Point(_points[first + i * 2] + _origin, Plain, cap);
            for (int i = 0; i < sides; i++) _triangles.AddRange(new[] { middle, ring + i, ring + (i + 1) % sides });
        }

        /// <summary>A bead or a stone.</summary>
        public void Ball(Vector3 middle, Vector3 size, int around, int up, Color colour, float rough = 0f, int seed = 0)
        {
            int first = _points.Count;
            for (int j = 0; j <= up; j++)
                for (int i = 0; i < around; i++)
                {
                    float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI / up - Mathf.PI / 2f;
                    var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    float far = 1f + rough * (Mathf.PerlinNoise(d.x * 1.6f + seed + 5f, d.y * 1.6f + d.z * 1.9f + 7f) - 0.5f) * 2f;
                    Point(middle + Vector3.Scale(d, size) * far, Plain, colour * (1f - rough * 0.25f * Mathf.PerlinNoise(d.x * 6f + 9f, d.z * 6f + d.y * 5f + 3f)) + new Color(0f, 0f, 0f, 1f));
                }
            for (int j = 0; j < up; j++)
                for (int i = 0; i < around; i++)
                {
                    int p = first + j * around + i, q = first + j * around + (i + 1) % around;
                    Four(p, p + around, q + around, q);
                }
        }

        /// <summary>A sheet whose height over the ground is given for each place, 0 to 1 in both ways.</summary>
        public void Sheet(Vector2 at, Vector2 ahead, float wide, float deep, int n, Func<float, float, float> over, Color colour)
        {
            Vector2 side = new Vector2(ahead.y, -ahead.x);
            int first = _points.Count;
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float s = (float)i / n, t = (float)j / n;
                    float up = over(s, t);
                    Point(On(at + side * ((s - 0.5f) * wide) + ahead * ((t - 0.5f) * deep), up), Plain, colour * (0.75f + 7f * up) + new Color(0f, 0f, 0f, 1f));
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int a = first + j * (n + 1) + i;
                    Four(a, a + n + 1, a + n + 2, a + 1);
                }
        }

        public GameObject Build(string name, Transform parent, Material material, bool flat, out int triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_points);
            mesh.SetUVs(0, _uv);
            mesh.SetColors(_colours);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.position = _origin;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = part.AddComponent<MeshRenderer>();
            draw.sharedMaterial = material;
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            triangles = _triangles.Count / 3;
            return part;
        }
    }
}
