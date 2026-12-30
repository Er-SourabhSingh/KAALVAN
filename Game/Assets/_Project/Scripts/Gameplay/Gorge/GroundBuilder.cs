using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>Builds the ground meshes: near pieces with three detail levels, and one far mesh to the horizon.</summary>
    public static class GroundBuilder
    {
        public const int PieceSize = 50;
        public const int PiecesEachWay = 5; // from the middle, so the near ground is 500 x 500 m
        public const float Skirt = 1.5f;
        public static readonly int[] Steps = { 1, 2, 5 };
        private static readonly float[] ScreenSizes = { 0.75f, 0.3f, 0f };

        /// <summary>Works in small parts and gives back how much is done, 0 to 1, after each. The middle of the near ground must be a multiple of 50 m.</summary>
        public static IEnumerable<float> Build(Land land, Material material, Transform parent, Vector2Int middle)
        {
            var root = new GameObject("Ground").transform;
            root.SetParent(parent, false);
            for (int j = -PiecesEachWay; j < PiecesEachWay; j++)
                for (int i = -PiecesEachWay; i < PiecesEachWay; i++)
                {
                    Piece(land, material, root, middle, middle.x + i * PieceSize, middle.y + j * PieceSize);
                    yield return ((j + PiecesEachWay) * 2f * PiecesEachWay + i + PiecesEachWay + 1) / (4f * PiecesEachWay * PiecesEachWay);
                }
            Far(land, material, root, middle);
        }

        private static void Piece(Land land, Material material, Transform root, Vector2Int middle, float west, float south)
        {
            var piece = new GameObject($"Piece {west} {south}");
            piece.transform.SetParent(root, false);
            piece.transform.position = new Vector3(west, 0f, south);
            var levels = new LOD[Steps.Length];
            for (int l = 0; l < Steps.Length; l++)
            {
                Mesh mesh = PieceMesh(land, west, south, Steps[l], Skirt);
                levels[l] = new LOD(ScreenSizes[l], new Renderer[] { Draw(mesh, material, piece.transform, $"Level {l}", l == 0) });
            }
            // Feet need the exact shape only where people walk.
            bool walked = Mathf.Abs(west - middle.x + PieceSize / 2f) < 150f && Mathf.Abs(south - middle.y + PieceSize / 2f) < 150f;
            piece.AddComponent<MeshCollider>().sharedMesh = PieceMesh(land, west, south, walked ? 1 : 5, 0f);
            var group = piece.AddComponent<LODGroup>();
            group.SetLODs(levels);
            group.RecalculateBounds();
        }

        /// <summary>One square of ground. The skirt hangs down at the edges and hides cracks between detail levels.</summary>
        public static Mesh PieceMesh(Land land, float west, float south, int step, float skirt)
        {
            int n = PieceSize / step, pad = skirt > 0f ? 1 : 0, w = n + 1 + pad * 2;
            var points = new Vector3[w * w];
            var normals = new Vector3[w * w];
            var cover = new Color[w * w];
            for (int j = 0; j < w; j++)
                for (int i = 0; i < w; i++)
                {
                    int a = Mathf.Clamp(i - pad, 0, n) * step, b = Mathf.Clamp(j - pad, 0, n) * step, k = j * w + i;
                    bool edge = i - pad != Mathf.Clamp(i - pad, 0, n) || j - pad != Mathf.Clamp(j - pad, 0, n);
                    float x = west + a, z = south + b;
                    points[k] = new Vector3(a, land.Height(x, z) - (edge ? skirt : 0f), b);
                    if (pad == 0) continue; // colliders need no looks
                    normals[k] = land.Normal(x, z);
                    cover[k] = GroundCover.At(land, x, z);
                }
            return Grid(points, normals, cover, w, null);
        }

        /// <summary>The whole measured land with a hole for the near pieces. The hole is a little small, and its edge is lower.</summary>
        private static void Far(Land land, Material material, Transform root, Vector2Int middle)
        {
            const int step = 50, n = 96;
            const float west = -2400f, south = -2400f, inside = PiecesEachWay * PieceSize;
            int w = n + 1;
            var points = new Vector3[w * w];
            var normals = new Vector3[w * w];
            var cover = new Color[w * w];
            var open = new bool[w * w];
            for (int j = 0; j < w; j++)
                for (int i = 0; i < w; i++)
                {
                    float x = west + i * step, z = south + j * step;
                    int k = j * w + i;
                    float reach = Mathf.Max(Mathf.Abs(x - middle.x), Mathf.Abs(z - middle.y));
                    open[k] = reach < inside - 1f;
                    points[k] = new Vector3(x, land.SourceHeight(x, z) - (reach < inside + 1f ? 2f : 0f), z);
                    var slope = new Vector3(land.SourceHeight(x - 25f, z) - land.SourceHeight(x + 25f, z), 50f,
                                            land.SourceHeight(x, z - 25f) - land.SourceHeight(x, z + 25f));
                    normals[k] = slope.normalized;
                    // From far away a slope shows its tree tops, not the ground between the trees.
                    float dry = Mathf.Clamp01(-0.05f - normals[k].x * 0.7f - normals[k].z * 0.7f) * Mathf.PerlinNoise(x * 0.004f + 40f, z * 0.004f + 40f);
                    cover[k] = new Color(0f, dry, 0f, 0f);
                }
            Draw(Grid(points, normals, cover, w, open), material, root, "Far land", false);
        }

        private static Mesh Grid(Vector3[] points, Vector3[] normals, Color[] cover, int w, bool[] open)
        {
            var triangles = new int[(w - 1) * (w - 1) * 6];
            int t = 0;
            for (int j = 0; j < w - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = j * w + i, b = a + 1, c = a + w, d = c + 1;
                    if (open != null && (open[a] || open[b] || open[c] || open[d])) continue;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = d;
                    triangles[t++] = a; triangles[t++] = d; triangles[t++] = b;
                }
            System.Array.Resize(ref triangles, t);
            var mesh = new Mesh { indexFormat = points.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.colors = cover;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Renderer Draw(Mesh mesh, Material material, Transform parent, string name, bool shadows)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return renderer;
        }
    }
}
