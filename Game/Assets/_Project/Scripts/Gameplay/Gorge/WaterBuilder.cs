using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>Lays the surface of the stream along its bed. Where the land drops, the water turns white.</summary>
    public static class WaterBuilder
    {
        private const int Across = 5;

        public static GameObject Build(Land land, Material material, Transform parent)
        {
            IReadOnlyList<Vector3> line = land.Brook;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var foam = new List<Color>();
            var triangles = new List<int>();
            float along = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                Vector3 before = line[Mathf.Max(0, i - 1)], after = line[Mathf.Min(line.Count - 1, i + 1)], flow = after - before;
                float length = new Vector2(flow.x, flow.z).magnitude;
                Vector3 side = new Vector3(flow.z, 0f, -flow.x) / Mathf.Max(length, 0.01f);
                float fall = Mathf.InverseLerp(0.04f, 0.45f, -flow.y / Mathf.Max(length, 0.01f));
                for (int k = 0; k < Across; k++)
                {
                    float t = k / (Across - 1f) * 2f - 1f;
                    points.Add(line[i] + side * (t * (Land.BrookHalfWidth + 0.75f)));
                    normals.Add(Vector3.Cross(flow.normalized, side).normalized * (Vector3.Cross(flow, side).y < 0f ? -1f : 1f));
                    uv.Add(new Vector2(t * 1.2f, along));
                    foam.Add(new Color(Mathf.Clamp01(fall + (Mathf.Abs(t) > 0.7f ? 0.12f : 0f)), 0f, 0f, 1f));
                }
                along += length * 0.5f;
                if (i == 0) continue;
                int a = (i - 1) * Across, b = i * Across;
                for (int k = 0; k < Across - 1; k++)
                    triangles.AddRange(new[] { a + k, b + k, a + k + 1, a + k + 1, b + k, b + k + 1 });
            }
            var mesh = new Mesh { name = "Stream" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetColors(foam);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            var water = new GameObject("Stream", typeof(MeshFilter), typeof(MeshRenderer));
            water.transform.SetParent(parent, false);
            water.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = water.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return water;
        }
    }
}
