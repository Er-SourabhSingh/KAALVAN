using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kaalvan.Gameplay.Village
{
    /// <summary>The two wings of a house door. They turn inwards on their hinges.</summary>
    public sealed class HouseDoor : MonoBehaviour
    {
        private Transform _left, _right;
        private Collider[] _wood;
        private float _now, _wanted;

        public float Wanted { get => _wanted; set => _wanted = value; }
        /// <summary>Wide enough to walk through.</summary>
        public bool Passable => _now > 62f;

        public static float Angle(DoorState state) => state == DoorState.Barred ? 0f : state == DoorState.Crack ? 17f : state == DoorState.Half ? 42f : 96f;

        public void Initialise(Transform left, Transform right) 
        {
            _left = left;
            _right = right;
            _wood = new Collider[2];
            for (int i = 0; i < 2; i++)
            {
                Transform leaf = i == 0 ? left : right;
                Bounds b = leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
                var box = leaf.gameObject.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = new Vector3(b.size.x, b.size.y, 0.09f);
                _wood[i] = box;
            }
        }

        private void Update()
        {
            _now = Mathf.MoveTowards(_now, _wanted, 55f * Time.deltaTime);
            _left.localRotation = Quaternion.Euler(0f, -_now, 0f);
            _right.localRotation = Quaternion.Euler(0f, _now * 0.93f, 0f);
            foreach (Collider c in _wood) c.enabled = !Passable; // an open wing never holds anybody fast in the narrow way
        }
    }

    /// <summary>Puts up houses, walls and all things of the village.</summary>
    public static class VillageBuilder
    {
        public sealed class Result
        {
            public HouseDoor[] Doors;
            public HearthFire Fire, RoomFire;
        }

        public static Result Build(Land land, VillageSet set, PlantSet plants, Material smoke, Transform parent)
        {
            var root = new GameObject("Village").transform;
            root.SetParent(parent, false);
            Quaternion down = Quaternion.Euler(0f, VillagePlan.Down, 0f);
            var doors = new HouseDoor[VillagePlan.Houses.Length];
            for (int i = 0; i < doors.Length; i++)
            {
                VillagePlan.House h = VillagePlan.Houses[i];
                Vector2 at = VillagePlan.World(h.U, h.Front);
                VillageSet.Thing look = h.Wide ? set.houseB : set.houseA;
                Transform house = Detail($"House {i}", look, root, new Vector3(at.x, h.Floor, at.y), down, 0.16f);
                house.localScale = new Vector3(1f, h.Height, 1f);
                // The last mesh is the simple shape for walkers: walls, floor, ceiling and the open door.
                house.gameObject.AddComponent<MeshCollider>().sharedMesh = look.meshes[look.meshes.Length - 1];
                doors[i] = house.gameObject.AddComponent<HouseDoor>();
                Transform left = Single("Door left", set.doorLeaf, house, new Vector3(0.44f, 0.13f, -0.12f)), right = Single("Door right", set.doorLeaf, house, new Vector3(-0.44f, 0.13f, -0.12f));
                right.localScale = new Vector3(-1f, 1f, 1f);
                doors[i].Initialise(left, right);
                for (int s = -1; s <= 1; s += 2) Single("Byre door", set.gothLeaf, house, new Vector3(s * 2.45f + 0.39f, 0.07f, -0.14f));
            }
            foreach (VillagePlan.Wall w in VillagePlan.Walls()) Raise(land, w, set.wall, root);
            Pave(land, set.paving, root);

            void Put(string name, VillageSet.Thing thing, Vector2 p, float turn, float size, bool solid, float lift = 0f)
            {
                Vector2 w = VillagePlan.World(p);
                Transform t = Single(name, thing, root, land.Point(w.x, w.y) + Vector3.up * lift);
                t.localRotation = Quaternion.Euler(0f, VillagePlan.Down + turn, 0f);
                t.localScale = Vector3.one * size;
                if (solid) t.gameObject.AddComponent<MeshCollider>().sharedMesh = thing.meshes[0];
            }
            Put("Spring", set.spring, VillagePlan.SpringPlace, 0f, 1f, true, 0.1f);
            Put("Hearth", set.hearth, VillagePlan.Hearth, 0f, 1f, false, 0.03f);
            foreach (Vector2 p in new[] { new Vector2(12.2f, 5.35f), new Vector2(12.6f, 5.5f), new Vector2(31.2f, 5.4f), new Vector2(-35.9f, 4.4f), new Vector2(20.4f, 34.9f) }) Put("Pot", set.pot, p, p.x * 40f, 1f, false, 0.03f);
            Tree(land, plants, VillagePlan.StrawTree, 0.85f, 40f, root, false);
            Put("Straw", set.straw, VillagePlan.StrawTree, 0f, 1f, false, 1.7f);
            Tree(land, plants, new Vector2(-24f, -9.5f), 0.9f, 200f, root);
            Tree(land, plants, new Vector2(-50f, 9f), 1.05f, 300f, root);
            Tree(land, plants, new Vector2(54.5f, -20f), 0.95f, 90f, root);
            Tree(land, plants, new Vector2(4f, 40f), 1.1f, 10f, root);
            Tree(land, plants, new Vector2(-14f, 24f), 0.95f, 150f, root);

            Cow(land, set, new Vector2(45.0f, 2.9f), 68f, 5f, root);
            Cow(land, set, new Vector2(38.4f, 31.2f), 30f, 0f, root);

            var fire = new GameObject("Fire").AddComponent<HearthFire>();
            Vector2 hearth = VillagePlan.World(VillagePlan.Hearth);
            Obstacles.Add(hearth, 0.45f);
            fire.transform.SetParent(root, false);
            fire.transform.position = land.Point(hearth.x, hearth.y) + Vector3.up * 0.06f;
            fire.Initialise(set.fire, smoke);
            var small = new GameObject("Fire in a room").AddComponent<HearthFire>();
            small.transform.SetParent(root, false);
            small.transform.localScale = Vector3.one * 0.55f;
            small.Initialise(set.fire, smoke);
            return new Result { Doors = doors, Fire = fire, RoomFire = small };
        }

        /// <summary>Turn is measured from the way down the slope.</summary>
        private static void Cow(Land land, VillageSet set, Vector2 p, float turn, float start, Transform root)
        {
            Vector2 w = VillagePlan.World(p);
            GameObject cow = Object.Instantiate(set.cowModel, land.Point(w.x, w.y), Quaternion.Euler(0f, VillagePlan.Down + turn, 0f), root);
            cow.name = "Cow";
            cow.transform.localScale *= YardCow.Size;
            SkinnedMeshRenderer full = null, low = null;
            foreach (SkinnedMeshRenderer r in cow.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterial = set.cow;
                if (r.name.EndsWith("Low")) low = r; else full = r;
            }
            var group = cow.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.22f, new Renderer[] { full }), new LOD(0.012f, new Renderer[] { low }) });
            var body = new GameObject("Body").AddComponent<BoxCollider>();
            body.transform.SetParent(root, false);
            body.transform.SetPositionAndRotation(cow.transform.position + Vector3.up * 0.75f, cow.transform.rotation);
            body.size = new Vector3(0.52f, 0.75f, 1.75f);
            Vector3 ahead = cow.transform.forward, peg = cow.transform.position + ahead * 1.9f + cow.transform.right * 0.5f; // the rope is tied in front of her
            for (int i = -1; i <= 1; i++) Obstacles.Add(w + new Vector2(ahead.x, ahead.z) * (i * 0.62f), 0.42f);
            cow.AddComponent<YardCow>().Initialise(set.cowMoves, land.Point(peg.x, peg.z) + Vector3.up * 0.06f, set.doorLeaf.materials[0], start);
        }

        /// <summary>One oak that the people have left standing.</summary>
        private static void Tree(Land land, PlantSet plants, Vector2 p, float size, float turn, Transform root, bool climbed = true)
        {
            PlantSet.Plant oak = System.Array.Find(plants.plants, q => q.kind == PlantSet.Kind.Tree);
            Vector2 w = VillagePlan.World(p);
            var tree = new GameObject("Oak");
            tree.transform.SetParent(root, false);
            tree.transform.SetPositionAndRotation(land.Point(w.x, w.y) - Vector3.up * 0.2f, Quaternion.Euler(0f, turn, 0f));
            tree.transform.localScale = Vector3.one * size;
            var levels = new LOD[oak.levels.Length];
            for (int i = 0; i < levels.Length; i++)
                levels[i] = new LOD(i == 0 ? 0.55f : i == 1 ? 0.12f : 0.01f, new Renderer[] { Draw("Level " + i, oak.levels[i].mesh, oak.levels[i].materials, tree.transform) });
            var group = tree.AddComponent<LODGroup>();
            group.SetLODs(levels);
            group.RecalculateBounds();
            var trunk = tree.AddComponent<CapsuleCollider>();
            trunk.radius = 0.34f;
            trunk.height = 8f;
            trunk.center = Vector3.up * 3.5f;
            if (climbed) Obstacles.AddTree(oak.levels[1].mesh, tree.transform.localToWorldMatrix, 3.3f);
            else Obstacles.Add(w, 0.36f);
        }

        private static MeshRenderer Draw(string name, Mesh mesh, Material[] materials, Transform parent)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = part.GetComponent<MeshRenderer>();
            r.sharedMaterials = materials;
            return r;
        }

        private static Transform Single(string name, VillageSet.Thing thing, Transform parent, Vector3 place)
        {
            Transform t = Draw(name, thing.meshes[0], thing.materials, parent).transform;
            t.localPosition = place;
            return t;
        }

        /// <summary>A shape with a simple version for far away.</summary>
        private static Transform Detail(string name, VillageSet.Thing thing, Transform parent, Vector3 place, Quaternion turn, float simple)
        {
            var whole = new GameObject(name);
            whole.transform.SetParent(parent, false);
            whole.transform.SetPositionAndRotation(place, turn);
            var group = whole.AddComponent<LODGroup>();
            Mesh full = thing.meshes[0], low = thing.meshes[1];
            Material[] few = new Material[low.subMeshCount];
            System.Array.Copy(thing.materials, few, few.Length); // stone, slate, wood come first in both
            group.SetLODs(new[] { new LOD(simple, new Renderer[] { Draw("Full", full, thing.materials, whole.transform) }), new LOD(0.004f, new Renderer[] { Draw("Simple", low, few, whole.transform) }) });
            group.RecalculateBounds();
            return whole.transform;
        }

        /// <summary>A dry stone wall along a line: it holds the higher ground and follows both levels.</summary>
        private static void Raise(Land land, VillagePlan.Wall wall, Material material, Transform root)
        {
            const float half = 0.36f;
            float length = Vector2.Distance(wall.From, wall.To);
            int n = Mathf.Max(2, Mathf.CeilToInt(length / 0.8f));
            Vector2 along = (wall.To - wall.From) / length, side = new Vector2(-along.y, along.x);
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colours = new List<Color>();
            var triangles = new List<int>();
            var low = new float[2, n + 1];
            var top = new float[n + 1];
            var random = new System.Random((int)(wall.From.x * 31f + wall.From.y * 17f));
            float Ground(Vector2 p) { Vector2 w = VillagePlan.World(p); return land.Height(w.x, w.y); }
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = wall.From + along * (length * i / n);
                low[0, i] = Ground(p - side * 0.75f);
                low[1, i] = Ground(p + side * 0.75f);
                top[i] = Mathf.Max(low[0, i], low[1, i]) + 0.10f + wall.Parapet + ((float)random.NextDouble() - 0.5f) * 0.09f;
            }
            float start = (float)random.NextDouble();
            void Quad(Vector2 a, Vector2 b, float a0, float b0, float a1, float b1, float s0, float s1, Vector2 face)
            {
                int k = points.Count;
                Vector2 wa = VillagePlan.World(a), wb = VillagePlan.World(b), wf = (VillagePlan.World(face) - VillagePlan.World(Vector2.zero)).normalized;
                points.Add(new Vector3(wa.x, a0, wa.y)); points.Add(new Vector3(wb.x, b0, wb.y)); points.Add(new Vector3(wb.x, b1, wb.y)); points.Add(new Vector3(wa.x, a1, wa.y));
                for (int q = 0; q < 4; q++) { normals.Add(new Vector3(wf.x, 0f, wf.y)); colours.Add(new Color(0f, q < 2 ? 0.35f : 1f, 1f)); }
                uvs.Add(new Vector2(s0 / 2.2f + start, a0 / 2.2f)); uvs.Add(new Vector2(s1 / 2.2f + start, b0 / 2.2f)); uvs.Add(new Vector2(s1 / 2.2f + start, b1 / 2.2f)); uvs.Add(new Vector2(s0 / 2.2f + start, a1 / 2.2f));
                triangles.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            for (int i = 0; i < n; i++)
            {
                float s0 = length * i / n, s1 = length * (i + 1) / n;
                Vector2 a = wall.From + along * s0, b = wall.From + along * s1;
                Quad(a - side * half, b - side * half, low[0, i] - 0.5f, low[0, i + 1] - 0.5f, top[i], top[i + 1], s0, s1, -side);
                Quad(b + side * half, a + side * half, low[1, i + 1] - 0.5f, low[1, i] - 0.5f, top[i + 1], top[i], s1, s0, side);
                int k = points.Count; // the top
                Vector2[] corner = { a - side * half, b - side * half, b + side * half, a + side * half };
                for (int q = 0; q < 4; q++)
                {
                    Vector2 w = VillagePlan.World(corner[q]);
                    points.Add(new Vector3(w.x, q == 0 || q == 3 ? top[i] : top[i + 1], w.y));
                    normals.Add(Vector3.up);
                    colours.Add(new Color(0f, 1f, 1f));
                    uvs.Add(new Vector2((q == 0 || q == 3 ? s0 : s1) / 2.2f + start, (q < 2 ? 0f : half * 2f) / 2.2f + 0.37f));
                }
                triangles.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            for (int e = 0; e < 2; e++)
            {
                Vector2 p = e == 0 ? wall.From : wall.To, out2 = e == 0 ? -along : along;
                int i = e == 0 ? 0 : n;
                float b0 = Mathf.Min(low[0, i], low[1, i]) - 0.5f;
                Vector2 a = p + (e == 0 ? side : -side) * half, b = p + (e == 0 ? -side : side) * half;
                Quad(a, b, b0, b0, top[i], top[i], 0f, half * 2f, out2);
            }
            var mesh = new Mesh { name = "Wall" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            MeshRenderer r = Draw("Wall", mesh, new[] { material }, root);
            r.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Flat stones in front of the houses.</summary>
        private static void Pave(Land land, Material material, Transform root)
        {
            foreach (Rect r in new[] { Rect.MinMaxRect(6.3f, -4.7f, 49.7f, 6.1f), Rect.MinMaxRect(12.3f, 27.3f, 41.7f, 35.6f) })
            {
                float level = r.yMin < 20f ? VillagePlan.Lower.Level : VillagePlan.Upper.Level;
                Vector2[] corner = { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
                var mesh = new Mesh { name = "Paving" };
                mesh.vertices = System.Array.ConvertAll(corner, c => { Vector2 w = VillagePlan.World(c); return new Vector3(w.x, level + 0.025f, w.y); });
                mesh.uv = System.Array.ConvertAll(corner, c => c / 2.6f);
                mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
                mesh.colors = new[] { new Color(0, 1, 1), new Color(0, 1, 1), new Color(0, 0.7f, 1), new Color(0, 0.7f, 1) };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateTangents();
                Draw("Paving", mesh, new[] { material }, root).shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
