using System.Collections.Generic;
using UnityEngine;

namespace Kaalvan.Gameplay.World
{
    /// <summary>A tree that can be climbed: its real middle line and thickness, taken from the mesh.</summary>
    public sealed class Trunk
    {
        public const float Step = 0.4f;
        public Vector3 Foot;
        public float Radius, Perch;
        public Vector3[] Line; // the middle at 0, 0.4, 0.8 ... metres above the foot
        public float[] Thick;

        public Vector3 Middle(float height)
        {
            float t = Mathf.Clamp(height / Step, 0f, Line.Length - 1.001f);
            int i = (int)t;
            return Vector3.Lerp(Line[i], Line[i + 1], t - i);
        }

        public float RadiusAt(float height)
        {
            float t = Mathf.Clamp(height / Step, 0f, Thick.Length - 1.001f);
            int i = (int)t;
            return Mathf.Lerp(Thick[i], Thick[i + 1], t - i);
        }
    }

    /// <summary>Everything round that stands in the way of people and animals that have no body for the physics: trees, big rocks, and each other.</summary>
    public static class Obstacles
    {
        private const float Cell = 6f;
        private static readonly Dictionary<Vector2Int, List<(Vector2 at, float radius)>> Fixed = new Dictionary<Vector2Int, List<(Vector2, float)>>();
        private static readonly List<Trunk> Trunks = new List<Trunk>();
        /// <summary>Whoever moves: the player, people, animals.</summary>
        public static readonly List<Transform> Movers = new List<Transform>();
        private static readonly Dictionary<Mesh, (Vector3[] line, float[] thick)> Known = new Dictionary<Mesh, (Vector3[], float[])>();

        public static int Count { get; private set; }

        /// <summary>For a new scene.</summary>
        public static void Clear()
        {
            Fixed.Clear();
            Trunks.Clear();
            Movers.Clear();
            Known.Clear();
            Count = 0;
        }

        private static Vector2Int Key(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));

        public static void Add(Vector2 at, float radius)
        {
            Vector2Int key = Key(at.x, at.y);
            if (!Fixed.TryGetValue(key, out List<(Vector2, float)> list)) Fixed[key] = list = new List<(Vector2, float)>();
            list.Add((at, radius));
            Count++;
        }

        /// <summary>A tree. Its bark is the first part of its mesh.</summary>
        public static void AddTree(Mesh mesh, Matrix4x4 place, float perch)
        {
            if (!Known.TryGetValue(mesh, out (Vector3[] line, float[] thick) shape)) Known[mesh] = shape = Measure(mesh);
            float size = place.lossyScale.y;
            var trunk = new Trunk { Foot = place.MultiplyPoint3x4(Vector3.zero), Radius = shape.thick[2] * size, Perch = perch * size };
            int n = Mathf.Max(3, Mathf.CeilToInt((trunk.Perch + 1f) / Trunk.Step) + 1);
            trunk.Line = new Vector3[n];
            trunk.Thick = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Min(i / size, shape.line.Length - 1.001f);
                int k = (int)t;
                trunk.Line[i] = place.MultiplyPoint3x4(Vector3.Lerp(shape.line[k], shape.line[k + 1], t - k));
                trunk.Thick[i] = Mathf.Lerp(shape.thick[k], shape.thick[k + 1], t - k) * size;
            }
            Trunks.Add(trunk);
            Add(new Vector2(trunk.Middle(0.8f).x, trunk.Middle(0.8f).z), trunk.Radius);
        }

        /// <summary>Follows the trunk upwards ring by ring; branches lie outside and are left out.</summary>
        private static (Vector3[], float[]) Measure(Mesh mesh)
        {
            Vector3[] all = mesh.vertices;
            var bark = new HashSet<int>(mesh.GetTriangles(0));
            var points = new List<Vector3>();
            foreach (int i in bark) points.Add(all[i]);
            int[] triangles = mesh.GetTriangles(0);
            const int n = 16;
            var line = new Vector3[n];
            var thick = new float[n];
            Vector3 middle = Vector3.zero;
            float last = 0.36f;
            for (int i = 0; i < n; i++)
            {
                float y = i * Trunk.Step;
                // Where the bark crosses this height, near the last middle.
                Vector3 sum = Vector3.zero;
                var ring = new List<Vector3>();
                for (int t = 0; t < triangles.Length; t += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        Vector3 a = all[triangles[t + e]], b = all[triangles[t + (e + 1) % 3]];
                        if (a.y > y == b.y > y) continue;
                        Vector3 p = Vector3.Lerp(a, b, (y - a.y) / (b.y - a.y));
                        if (new Vector2(p.x - middle.x, p.z - middle.z).magnitude > last * 1.45f + 0.08f) continue;
                        ring.Add(p);
                        sum += p;
                    }
                if (ring.Count >= 4)
                {
                    middle = sum / ring.Count;
                    float r = 0f;
                    foreach (Vector3 p in ring) r += new Vector2(p.x - middle.x, p.z - middle.z).magnitude;
                    last = Mathf.Clamp(r / ring.Count, 0.12f, last * 1.05f);
                }
                line[i] = new Vector3(middle.x, y, middle.z);
                thick[i] = last;
            }
            return (line, thick);
        }

        /// <summary>The nearest tree within reach of a hand.</summary>
        public static Trunk TreeNear(Vector3 place, float reach)
        {
            Trunk best = null;
            foreach (Trunk t in Trunks)
            {
                Vector3 m = t.Middle(0.8f);
                float d = new Vector2(m.x - place.x, m.z - place.z).magnitude - t.Radius;
                if (d > reach || Mathf.Abs(t.Foot.y - place.y) > 1.6f) continue;
                reach = d;
                best = t;
            }
            return best;
        }

        /// <summary>Moves a point out of trees and rocks. Going on along the old way then leads round them.</summary>
        public static Vector3 OutOfTrees(Vector3 p, float body)
        {
            Vector2Int key = Key(p.x, p.z);
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                {
                    if (!Fixed.TryGetValue(key + new Vector2Int(a, b), out List<(Vector2 at, float radius)> list)) continue;
                    foreach ((Vector2 at, float radius) in list) p = Out(p, at, radius + body, 0f, 0f);
                }
            return p;
        }

        /// <summary>For checks: is this place inside a trunk or a rock?</summary>
        public static bool Within(Vector3 p, float body)
        {
            Vector2Int key = Key(p.x, p.z);
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                    if (Fixed.TryGetValue(key + new Vector2Int(a, b), out List<(Vector2 at, float radius)> list) && list.Exists(o => (o.at - new Vector2(p.x, p.z)).magnitude < o.radius + body)) return true;
            return false;
        }

        private static Vector3 Out(Vector3 p, Vector2 at, float reach, float wayX, float wayZ)
        {
            float x = p.x - at.x, z = p.z - at.y, d = Mathf.Sqrt(x * x + z * z);
            if (d >= reach) return p;
            if (d < 0.01f) { x = 0.01f; z = 0f; d = 0.01f; }
            float push = (reach - d) / d;
            // A little to the side as well: whoever walks straight at the middle must not stand still.
            return new Vector3(p.x + x * push - z * push * 0.25f, p.y, p.z + z * push + x * push * 0.25f);
        }

        /// <summary>How far others push this one aside in one moment.</summary>
        public static Vector3 FromOthers(Transform me, Vector3 p, float reach)
        {
            Vector3 from = p;
            foreach (Transform t in Movers)
            {
                if (t == null || t == me || !t.gameObject.activeInHierarchy) continue;
                Vector3 o = t.position;
                if (Mathf.Abs(o.y - p.y) > 1.8f) continue;
                p = Out(p, new Vector2(o.x, o.z), reach, 0f, 0f);
            }
            return p - from;
        }
    }
}
