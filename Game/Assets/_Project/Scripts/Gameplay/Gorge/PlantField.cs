using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Village;
using Kaalvan.Gameplay.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>
    /// Draws thousands of plants without one object for each. The land is cut into cells;
    /// a cell far away uses simpler shapes, and a cell behind the camera is skipped.
    /// </summary>
    public sealed class PlantField : MonoBehaviour
    {
        private const float CellSize = 20f;
        private const int BatchLimit = 500;

        private sealed class Cell
        {
            public Vector3 centre;
            public Bounds bounds;
            public List<Matrix4x4>[] places; // for each plant
        }

        private readonly List<Cell> _cells = new List<Cell>();
        private readonly Plane[] _view = new Plane[6];
        private readonly Matrix4x4[] _batch = new Matrix4x4[BatchLimit];
        private PlantSet _set;
        private QualityProfile _quality;
        private Camera _camera;
        private List<Cell>[,] _wanted;

        public int DrawnLastFrame { get; private set; }

        /// <summary>Works in small parts and gives back how much is done, 0 to 1, after each.</summary>
        public IEnumerable<float> Initialise(Land land, PlantSet set, QualityProfile quality, Camera view, float reach, int seed, Vector2Int middle)
        {
            _set = set;
            _camera = view;
            _wanted = new List<Cell>[set.plants.Length, 3];
            for (int p = 0; p < set.plants.Length; p++)
                for (int l = 0; l < 3; l++) _wanted[p, l] = new List<Cell>();
            int count = Mathf.CeilToInt(reach / CellSize);
            int east = Mathf.RoundToInt(middle.x / CellSize), north = Mathf.RoundToInt(middle.y / CellSize);
            for (int j = -count; j < count; j++)
                for (int i = -count; i < count; i++)
                {
                    bool walked = Mathf.Max(Mathf.Abs(i + 0.5f), Mathf.Abs(j + 0.5f)) * CellSize < 151f; // a little further than the player may go
                    _cells.Add(Fill(land, i + east, j + north, seed, walked));
                    yield return _cells.Count / (4f * count * count);
                }
            SetQuality(quality);
        }

        public void SetQuality(QualityProfile quality) => _quality = quality;

        /// <summary>Takes grass and small plants away, so that a sign on the ground can be seen (SPEC-30).</summary>
        public void ClearAround(Vector2 at, float radius)
        {
            foreach (Cell cell in _cells)
            {
                if (Mathf.Abs(cell.centre.x - at.x) > CellSize / 2f + radius || Mathf.Abs(cell.centre.z - at.y) > CellSize / 2f + radius) continue;
                for (int p = 0; p < _set.plants.Length; p++)
                {
                    if (_set.plants[p].kind != PlantSet.Kind.Grass && _set.plants[p].kind != PlantSet.Kind.Small) continue;
                    cell.places[p].RemoveAll(m => (new Vector2(m.m03, m.m23) - at).sqrMagnitude < radius * radius);
                }
            }
        }

        /// <summary>The same seed always gives the same forest, on every quality level.</summary>
        private Cell Fill(Land land, int i, int j, int seed, bool walked)
        {
            var random = new System.Random(seed * 73856093 ^ i * 19349663 ^ j * 83492791);
            float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();
            float west = i * CellSize, south = j * CellSize;
            var cell = new Cell { places = new List<Matrix4x4>[_set.plants.Length] };
            float middleX = west + CellSize / 2f, middleZ = south + CellSize / 2f;
            cell.centre = land.Point(middleX, middleZ);
            float low = float.MaxValue, high = float.MinValue;

            for (int p = 0; p < _set.plants.Length; p++)
            {
                PlantSet.Plant plant = _set.plants[p];
                var list = cell.places[p] = new List<Matrix4x4>();
                // Far cells need only what can be seen from far away.
                if (plant.kind != PlantSet.Kind.Tree && !walked) continue;
                float expected = plant.per100 * CellSize * CellSize / 100f;
                int tries = Mathf.FloorToInt(expected + (float)random.NextDouble());
                for (int n = 0; n < tries; n++)
                {
                    float x = west + Range(0f, CellSize), z = south + Range(0f, CellSize);
                    float chance = Range(0f, 1f), turn = Range(0f, 360f), size = Range(plant.scale.x, plant.scale.y);
                    if (chance > Vector4.Dot(GroundCover.At(land, x, z), plant.likes)) continue;
                    if (VillagePlan.Bare(x, z, plant.kind == PlantSet.Kind.Grass)) continue;
                    if (Valley.Trodden(x, z)) continue;
                    float free = plant.kind == PlantSet.Kind.Grass ? 0.55f : plant.kind == PlantSet.Kind.Small ? 0.9f : 1.7f + plant.solid;
                    if (land.DistanceToTrail(x, z, out _) < free) continue;
                    if ((plant.kind == PlantSet.Kind.Tree || plant.kind == PlantSet.Kind.Grass) && land.DistanceToBrook(x, z, out _) < Land.BrookHalfWidth + 1f) continue;
                    if ((plant.solid > 0f || plant.tall) && Land.Open(x, z) > 0.1f) continue;
                    Vector3 point = land.Point(x, z);
                    Vector3 up = Vector3.Slerp(Vector3.up, land.Normal(x, z), plant.lean);
                    Quaternion rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, turn, 0f);
                    list.Add(Matrix4x4.TRS(point - up * plant.sink * size, rotation, Vector3.one * size));
                    low = Mathf.Min(low, point.y);
                    high = Mathf.Max(high, point.y);
                    if (walked && plant.solid > 0f) Block(plant, point, rotation, size);
                }
            }
            PlantTheOne(land, cell, i, j, ref low, ref high);
            if (low > high) low = high = cell.centre.y;
            cell.bounds = new Bounds(new Vector3(middleX, (low + high) / 2f + 9f, middleZ), new Vector3(CellSize + 10f, high - low + 26f, CellSize + 10f));
            return cell;
        }

        /// <summary>The pine of the long shot. It is part of the story, so it always stands at the same place.</summary>
        private void PlantTheOne(Land land, Cell cell, int i, int j, ref float low, ref float high)
        {
            Vector2 at = Valley.Pine;
            if (Mathf.FloorToInt(at.x / CellSize) != i || Mathf.FloorToInt(at.y / CellSize) != j) return;
            int p = System.Array.FindIndex(_set.plants, q => q.name.StartsWith("Pine"));
            if (p < 0) return;
            PlantSet.Plant pine = _set.plants[p];
            Vector3 point = land.Point(at.x, at.y);
            cell.places[p].Add(Matrix4x4.TRS(point - Vector3.up * pine.sink, Quaternion.identity, Vector3.one));
            low = Mathf.Min(low, point.y);
            high = Mathf.Max(high, point.y);
            Block(pine, point, Quaternion.identity, 1f);
        }

        private void Block(PlantSet.Plant plant, Vector3 point, Quaternion rotation, float size)
        {
            var body = new GameObject(plant.name);
            body.transform.SetParent(transform, false);
            body.transform.SetPositionAndRotation(point, rotation);
            if (plant.kind == PlantSet.Kind.Tree)
            {
                var trunk = body.AddComponent<CapsuleCollider>();
                trunk.radius = plant.solid * size;
                trunk.height = 8f;
                trunk.center = Vector3.up * 3.5f;
                Obstacles.AddTree(plant.levels[1].mesh, Matrix4x4.TRS(point - rotation * Vector3.up * plant.sink * size, rotation, Vector3.one * size), plant.name.StartsWith("Oak") ? 3.3f : 4.6f);
                return;
            }
            body.transform.position = point - rotation * Vector3.up * plant.sink * size;
            body.transform.localScale = Vector3.one * size;
            var rock = body.AddComponent<MeshCollider>();
            rock.sharedMesh = plant.levels[plant.levels.Length - 1].mesh;
            Vector3 wide = rock.sharedMesh.bounds.extents * size;
            Obstacles.Add(new Vector2(point.x, point.z), Mathf.Min(wide.x, wide.z) * 0.9f);
        }

        private void LateUpdate()
        {
            if (_quality == null) return;
            foreach (List<Cell> list in _wanted) list.Clear();
            GeometryUtility.CalculateFrustumPlanes(_camera, _view);
            Vector3 eye = _camera.transform.position;
            foreach (Cell cell in _cells)
            {
                Vector3 gap = cell.centre - eye;
                gap.y = 0f;
                float distance = Mathf.Max(0f, gap.magnitude - CellSize * 0.5f);
                if (distance > _quality.treeFar) continue;
                bool seen = GeometryUtility.TestPlanesAABB(_view, cell.bounds);
                // A tree behind the player still throws its shadow in front.
                if (!seen && distance > 12f) continue;
                for (int p = 0; p < _set.plants.Length; p++)
                {
                    if (cell.places[p].Count == 0) continue;
                    int level = LevelFor(_set.plants[p], distance);
                    if (level >= 0) _wanted[p, level].Add(cell);
                }
            }
            DrawnLastFrame = 0;
            for (int p = 0; p < _set.plants.Length; p++)
                for (int l = 0; l < _set.plants[p].levels.Length; l++) Draw(_set.plants[p], l, _wanted[p, l], eye);
        }

        private int LevelFor(PlantSet.Plant plant, float distance)
        {
            int last = plant.levels.Length - 1;
            switch (plant.kind)
            {
                case PlantSet.Kind.Tree:
                    return Mathf.Min(last, distance < _quality.treeNear ? 0 : distance < _quality.treeMiddle ? 1 : 2);
                case PlantSet.Kind.Grass:
                    return distance < _quality.grassDistance ? 0 : -1;
                case PlantSet.Kind.Small:
                    return distance < 8f ? 0 : distance < _quality.grassDistance * 1.3f ? last : -1;
                default:
                    return distance < 18f ? 0 : distance < 120f ? last : -1;
            }
        }

        private void Draw(PlantSet.Plant plant, int level, List<Cell> cells, Vector3 eye)
        {
            if (cells.Count == 0) return;
            PlantSet.Level shape = plant.levels[level];
            bool grass = plant.kind == PlantSet.Kind.Grass;
            int p = System.Array.IndexOf(_set.plants, plant), used = 0;
            foreach (Cell cell in cells)
            {
                List<Matrix4x4> places = cell.places[p];
                int count = grass ? Mathf.CeilToInt(places.Count * _quality.grassDensity) : places.Count;
                for (int i = 0; i < count; i++)
                {
                    _batch[used++] = places[i];
                    if (used < BatchLimit) continue;
                    Send(shape, used, eye, grass || level == 2);
                    used = 0;
                }
            }
            if (used > 0) Send(shape, used, eye, grass || level == 2);
        }

        private void Send(PlantSet.Level shape, int count, Vector3 eye, bool noShadow)
        {
            DrawnLastFrame += count;
            for (int m = 0; m < shape.materials.Length; m++)
            {
                var how = new RenderParams(shape.materials[m])
                {
                    worldBounds = new Bounds(eye, Vector3.one * 1000f),
                    shadowCastingMode = noShadow ? ShadowCastingMode.Off : ShadowCastingMode.On,
                    receiveShadows = true
                };
                Graphics.RenderMeshInstanced(how, shape.mesh, m, _batch, count);
            }
        }
    }
}
