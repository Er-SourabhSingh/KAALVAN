using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kaalvan.Gameplay.World
{
    /// <summary>Collects simple shapes into one mesh. Submesh 0 and 1 can use different materials.</summary>
    public sealed class MeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int>[] _triangles = { new List<int>(), new List<int>() };

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, int submesh = 0)
        {
            int i = _vertices.Count;
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
            _triangles[submesh].Add(i); _triangles[submesh].Add(i + 1); _triangles[submesh].Add(i + 2);
        }

        /// <summary>A vertical tube. Use a top radius of 0 for a cone.</summary>
        public void Tube(Vector3 bottom, float bottomRadius, float topRadius, float height, int sides, int submesh)
        {
            Vector3 up = Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                Vector3 d0 = OnCircle(i, sides), d1 = OnCircle(i + 1, sides);
                Vector3 a = bottom + d0 * bottomRadius, b = bottom + d1 * bottomRadius;
                Vector3 c = bottom + up + d0 * topRadius, d = bottom + up + d1 * topRadius;
                Triangle(a, c, b, submesh);
                if (topRadius > 0f) Triangle(b, c, d, submesh);
                if (submesh == 1) Triangle(a, b, bottom, submesh);
            }
        }

        /// <summary>A lumpy ball, used for leaf clusters and rocks.</summary>
        public void Blob(Vector3 centre, Vector3 radius, int rings, int sides, float roughness, System.Random random, int submesh)
        {
            var points = new Vector3[rings + 1, sides];
            for (int r = 0; r <= rings; r++)
            {
                float v = Mathf.PI * r / rings;
                bool pole = r == 0 || r == rings;
                for (int s = 0; s < sides; s++)
                {
                    float bump = pole ? 1f : 1f - roughness * (float)random.NextDouble();
                    Vector3 dir = OnCircle(s, sides) * Mathf.Sin(v) + Vector3.up * Mathf.Cos(v);
                    points[r, s] = centre + Vector3.Scale(dir, radius) * bump;
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    if (r > 0) Triangle(points[r, s], points[r, n], points[r + 1, s], submesh);
                    if (r < rings - 1) Triangle(points[r, n], points[r + 1, n], points[r + 1, s], submesh);
                }
        }

        public Mesh Build(string name, bool twoMaterials = false)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.subMeshCount = twoMaterials ? 2 : 1;
            mesh.SetTriangles(_triangles[0], 0);
            if (twoMaterials) mesh.SetTriangles(_triangles[1], 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 OnCircle(int i, int count)
        {
            float a = 2f * Mathf.PI * (i % count) / count;
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }
    }
}
