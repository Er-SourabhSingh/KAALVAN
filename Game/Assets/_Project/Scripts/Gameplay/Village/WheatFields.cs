using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kaalvan.Gameplay.Village
{
    /// <summary>Five fields of ripe wheat, drawn in squares of one metre. A cut square shows stubble.</summary>
    public sealed class WheatFields : MonoBehaviour
    {
        private const int Block = 6;

        private sealed class Part
        {
            public int field;
            public Bounds bounds;
            public readonly List<Vector2> places = new List<Vector2>();
            public readonly List<Matrix4x4> standing = new List<Matrix4x4>(), cut = new List<Matrix4x4>();
        }

        private readonly List<Part> _parts = new List<Part>();
        private readonly List<Matrix4x4> _near = new List<Matrix4x4>(), _far = new List<Matrix4x4>(), _low = new List<Matrix4x4>(), _sheaves = new List<Matrix4x4>();
        private readonly Plane[] _planes = new Plane[6];
        private readonly int[] _whole = new int[VillagePlan.Fields];
        private VillageSet _set;
        private Camera _view;
        private Land _land;
        private float _nearest = 14f, _farthest = 120f;

        public void Initialise(Land land, VillageSet set, Camera view)
        {
            _land = land;
            _set = set;
            _view = view;
            var random = new System.Random(1907);
            for (int k = 0; k < VillagePlan.Fields; k++)
                for (int b = 0; VillagePlan.WheatFrom + b * Block < VillagePlan.WheatTo; b++)
                {
                    var part = new Part { field = k };
                    float v0 = VillagePlan.FieldMiddle(k) - VillagePlan.FieldDeep / 2f + 1.1f;
                    for (int i = 0; i < Block; i++)
                        for (int j = 0; j < 6; j++)
                        {
                            var p = new Vector2(VillagePlan.WheatFrom + b * Block + i + 0.5f, v0 + j + 0.5f);
                            if (p.x > VillagePlan.WheatTo) continue;
                            Vector2 w = VillagePlan.World(p);
                            part.places.Add(p);
                            part.standing.Add(Matrix4x4.TRS(land.Point(w.x, w.y), Quaternion.Euler(0f, random.Next(4) * 90f + 12f, 0f), new Vector3(1.04f, 0.92f + 0.16f * (float)random.NextDouble(), 1.04f)));
                        }
                    Vector2 m = VillagePlan.World(VillagePlan.WheatFrom + (b + 0.5f) * Block, VillagePlan.FieldMiddle(k));
                    part.bounds = new Bounds(land.Point(m.x, m.y) + Vector3.up * 0.5f, new Vector3(10f, 4f, 10f));
                    _whole[k] += part.standing.Count;
                    _parts.Add(part);
                }
        }

        public void SetLevel(int level)
        {
            _nearest = level == 0 ? 6f : level == 1 ? 11f : 18f;
            _farthest = level == 0 ? 80f : 140f;
        }

        /// <summary>How much of a field still stands, 0 to 1.</summary>
        public float Standing(int field)
        {
            int left = 0;
            foreach (Part p in _parts) if (p.field == field) left += p.standing.Count;
            return left / (float)_whole[field];
        }

        /// <summary>Cuts a share of the squares near a reaper: one after the other, the nearest first.</summary>
        public void Cut(Vector2 place, float half, float share)
        {
            int field = VillagePlan.FieldAt(place);
            foreach (Part p in _parts)
            {
                if (p.field != field || Mathf.Abs(p.places.Count > 0 ? p.places[0].x + Block / 2f - place.x : 99f) > half + Block) continue;
                for (int i = p.places.Count - 1; i >= 0; i--)
                {
                    Vector2 gap = p.places[i] - place;
                    if (Mathf.Abs(gap.x) > half || Mathf.Abs(gap.y) > half || gap.magnitude > half * 1.5f * share + 0.3f) continue;
                    p.cut.Add(p.standing[i]);
                    p.places.RemoveAt(i);
                    p.standing.RemoveAt(i);
                }
            }
        }

        public bool StandsNear(Vector2 place, float half)
        {
            foreach (Part p in _parts)
                foreach (Vector2 q in p.places)
                    if (Mathf.Abs(q.x - place.x) < half && Mathf.Abs(q.y - place.y) < half) return true;
            return false;
        }

        /// <summary>Everything that was missed between the groups.</summary>
        public void Finish(int field)
        {
            foreach (Part p in _parts)
            {
                if (p.field != field) continue;
                p.cut.AddRange(p.standing);
                p.standing.Clear();
                p.places.Clear();
            }
        }

        public void LaySheaf(Vector2 place, float turn)
        {
            Vector2 w = VillagePlan.World(place);
            _sheaves.Add(Matrix4x4.TRS(_land.Point(w.x, w.y), Quaternion.Euler(0f, turn, 0f), Vector3.one));
        }

        private void LateUpdate()
        {
            if (_set == null) return;
            _near.Clear();
            _far.Clear();
            _low.Clear();
            GeometryUtility.CalculateFrustumPlanes(_view, _planes);
            Vector3 eye = _view.transform.position;
            foreach (Part p in _parts)
            {
                float away = Vector3.Distance(p.bounds.center, eye) - 4f;
                if (away > _farthest || !GeometryUtility.TestPlanesAABB(_planes, p.bounds)) continue;
                (away < _nearest ? _near : _far).AddRange(p.standing);
                if (away < _farthest * 0.6f) _low.AddRange(p.cut);
            }
            Draw(_set.wheat.meshes[0], _set.wheat.materials[0], _near);
            Draw(_set.wheat.meshes[1], _set.wheat.materials[0], _far);
            Draw(_set.stubble.meshes[0], _set.stubble.materials[0], _low);
            Draw(_set.sheaf.meshes[0], _set.sheaf.materials[0], _sheaves);
        }

        private void Draw(Mesh mesh, Material material, List<Matrix4x4> places)
        {
            var how = new RenderParams(material) { worldBounds = new Bounds(_view.transform.position, Vector3.one * 600f), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
            for (int i = 0; i < places.Count; i += 500) Graphics.RenderMeshInstanced(how, mesh, 0, places, Mathf.Min(500, places.Count - i), i);
        }
    }
}
