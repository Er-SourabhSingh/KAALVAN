using Kaalvan.Data;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace Kaalvan.Gameplay.World
{
    /// <summary>Builds the placeholder forest from simple shapes when the game starts.</summary>
    public static class ForestBuilder
    {
        public static void Build(ForestMap map, ForestPalette palette, Transform parent)
        {
            var random = new Random(map.Seed);
            BuildGround(map, palette, parent);
            BuildTrees(map, palette, parent, random);
            BuildRocks(map, palette, parent, random);
            BuildGrass(map, palette, parent, random);
            BuildWalls(parent);
        }

        private static void BuildGround(ForestMap map, ForestPalette palette, Transform parent)
        {
            const int n = ForestMap.Vertices;
            var vertices = new Vector3[n * n];
            var uv = new Vector2[n * n];
            var triangles = new int[(n - 1) * (n - 1) * 6];
            int t = 0;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    vertices[i] = new Vector3(x * ForestMap.Cell - ForestMap.HalfSize, map.VertexHeight(x, z),
                                              z * ForestMap.Cell - ForestMap.HalfSize);
                    uv[i] = new Vector2(x / (float)(n - 1), z / (float)(n - 1));
                    if (x == n - 1 || z == n - 1) continue;
                    // The diagonal runs from (x,z) to (x+1,z+1), as ForestMap.HeightAt expects.
                    triangles[t++] = i; triangles[t++] = i + n + 1; triangles[t++] = i + 1;
                    triangles[t++] = i; triangles[t++] = i + n; triangles[t++] = i + n + 1;
                }

            var mesh = new Mesh { name = "Ground", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var material = new Material(palette.ground) { mainTexture = GroundTexture(map) };
            material.SetTexture("_BaseMap", material.mainTexture);
            GameObject ground = Place("Ground", mesh, parent, Vector3.zero, Quaternion.identity, 1f, material);
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static Texture2D GroundTexture(ForestMap map)
        {
            const int size = 512;
            var earth = new Color(0.34f, 0.27f, 0.18f);
            var moss = new Color(0.30f, 0.35f, 0.20f);
            var straw = new Color(0.52f, 0.46f, 0.30f);
            var stone = new Color(0.42f, 0.41f, 0.39f);
            var random = new Random(map.Seed + 1);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float wx = (x + 0.5f) / size * 2f * ForestMap.HalfSize - ForestMap.HalfSize;
                    float wz = (y + 0.5f) / size * 2f * ForestMap.HalfSize - ForestMap.HalfSize;
                    Color c = Color.Lerp(earth, moss, Mathf.PerlinNoise(wx * 0.05f + 90f, wz * 0.05f + 90f));
                    c = Color.Lerp(c, straw, Mathf.PerlinNoise(wx * 0.11f + 40f, wz * 0.11f + 70f) * 0.6f);
                    float edge = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) - ForestMap.PlayableHalfSize;
                    c = Color.Lerp(c, stone, Mathf.Clamp01(edge / 4f + 0.5f));
                    c *= 0.9f + 0.2f * (float)random.NextDouble();
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            // Soft, darker earth along the trail, so prints are easy to read.
            foreach (Vector2 p in map.TrailPath)
            {
                int cx = (int)((p.x + ForestMap.HalfSize) / (2f * ForestMap.HalfSize) * size);
                int cy = (int)((p.y + ForestMap.HalfSize) / (2f * ForestMap.HalfSize) * size);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int i = (cy + dy) * size + cx + dx;
                        pixels[i] = Color.Lerp(pixels[i], new Color(0.40f, 0.31f, 0.21f), 0.35f);
                    }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "GroundColour", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static void BuildTrees(ForestMap map, ForestPalette palette, Transform parent, Random random)
        {
            var meshes = new[] { Pine(random), Pine(random), Broadleaf(random), Broadleaf(random) };
            Transform group = Group("Trees", parent);
            const float spacing = 8f;
            for (float z = -128f; z <= 128f; z += spacing)
                for (float x = -128f; x <= 128f; x += spacing)
                {
                    var p = new Vector2(x + Range(random, -3f, 3f), z + Range(random, -3f, 3f));
                    float density = Mathf.PerlinNoise(p.x * 0.02f + 200f, p.y * 0.02f + 200f);
                    if (random.NextDouble() > 0.2f + density * 0.7f) continue;
                    if (Vector2.Distance(p, map.PlayerStart) < 7f) continue;
                    if (Vector2.Distance(p, map.HerdCentre) < 16f) continue;
                    if (map.DistanceToTrail(p) < 2.5f) continue;

                    int kind = random.Next(meshes.Length);
                    float scale = Range(random, 0.8f, 1.35f);
                    Vector3 position = map.GroundPoint(p) + Vector3.down * 0.25f;
                    GameObject tree = Place("Tree", meshes[kind], group, position,
                        Quaternion.Euler(0f, Range(random, 0f, 360f), 0f), scale,
                        palette.bark, kind < 2 ? palette.leafDark : palette.leafOlive);
                    var trunk = tree.AddComponent<CapsuleCollider>();
                    trunk.radius = 0.35f;
                    trunk.height = 7f;
                    trunk.center = Vector3.up * 3f;
                }
        }

        private static Mesh Pine(Random random)
        {
            var b = new MeshBuilder();
            float height = Range(random, 10f, 13f);
            b.Tube(Vector3.zero, 0.32f, 0.1f, height * 0.9f, 6, 0);
            for (int i = 0; i < 5; i++)
            {
                float k = i / 5f;
                b.Tube(Vector3.up * height * (0.32f + k * 0.58f), Mathf.Lerp(2.5f, 0.8f, k), 0f, height * 0.27f, 8, 1);
            }
            return b.Build("Pine", true);
        }

        private static Mesh Broadleaf(Random random)
        {
            var b = new MeshBuilder();
            float height = Range(random, 6f, 8f);
            b.Tube(Vector3.zero, 0.36f, 0.18f, height * 0.85f, 6, 0);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f;
                var offset = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (i == 3 ? 0f : 1.4f);
                float r = Range(random, 1.7f, 2.3f);
                b.Blob(offset + Vector3.up * (height + (i == 3 ? 1.2f : 0f)), new Vector3(r, r * 0.75f, r), 5, 7, 0.3f, random, 1);
            }
            return b.Build("Broadleaf", true);
        }

        private static void BuildRocks(ForestMap map, ForestPalette palette, Transform parent, Random random)
        {
            var meshes = new Mesh[3];
            for (int i = 0; i < meshes.Length; i++)
            {
                var b = new MeshBuilder();
                b.Blob(Vector3.zero, new Vector3(1f, 0.7f, 0.85f), 4, 7, 0.35f, random, 0);
                meshes[i] = b.Build("Rock");
            }
            Transform group = Group("Rocks", parent);
            for (int i = 0; i < 90; i++)
            {
                var p = new Vector2(Range(random, -128f, 128f), Range(random, -128f, 128f));
                if (Vector2.Distance(p, map.PlayerStart) < 8f || Vector2.Distance(p, map.HerdCentre) < 14f) continue;
                if (map.DistanceToTrail(p) < 3.5f) continue;
                Mesh mesh = meshes[random.Next(meshes.Length)];
                GameObject rock = Place("Rock", mesh, group, map.GroundPoint(p),
                    Quaternion.Euler(0f, Range(random, 0f, 360f), 0f), Range(random, 0.4f, 1.9f), palette.rock);
                var collider = rock.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = true;
            }
        }

        private static void BuildGrass(ForestMap map, ForestPalette palette, Transform parent, Random random)
        {
            Transform group = Group("Grass", parent);
            const int chunks = 8;
            const float size = 2f * 128f / chunks;
            for (int cz = 0; cz < chunks; cz++)
                for (int cx = 0; cx < chunks; cx++)
                {
                    var b = new MeshBuilder();
                    for (int i = 0; i < 170; i++)
                    {
                        var p = new Vector2(-128f + (cx + (float)random.NextDouble()) * size,
                                            -128f + (cz + (float)random.NextDouble()) * size);
                        if (map.DistanceToTrail(p) < 1f) continue;
                        Vector3 root = map.GroundPoint(p) + Vector3.down * 0.03f;
                        for (int blade = 0; blade < 5; blade++)
                        {
                            float a = Range(random, 0f, Mathf.PI * 2f);
                            var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                            var lean = new Vector3(-side.z, 0f, side.x) * Range(random, 0.05f, 0.25f);
                            Vector3 foot = root + side * Range(random, 0f, 0.2f);
                            b.Triangle(foot - side * 0.035f, foot + lean + Vector3.up * Range(random, 0.3f, 0.75f),
                                       foot + side * 0.035f);
                        }
                    }
                    GameObject chunk = Place("Grass", b.Build("Grass"), group, Vector3.zero, Quaternion.identity, 1f, palette.grass);
                    chunk.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
        }

        /// <summary>Safety net behind the steep rim.</summary>
        private static void BuildWalls(Transform parent)
        {
            Transform group = Group("Walls", parent);
            for (int i = 0; i < 4; i++)
            {
                var wall = new GameObject("Wall");
                wall.transform.SetParent(group, false);
                wall.transform.rotation = Quaternion.Euler(0f, i * 90f, 0f);
                var box = wall.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 20f, 145f);
                box.size = new Vector3(300f, 120f, 4f);
            }
        }

        private static GameObject Place(string name, Mesh mesh, Transform parent, Vector3 position,
            Quaternion rotation, float scale, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go;
        }

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static float Range(Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);
    }
}
