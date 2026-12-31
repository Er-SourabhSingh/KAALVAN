using System.Collections.Generic;
using UnityEngine;

namespace Kaalvan.Gameplay.Village
{
    /// <summary>Pieces of meat on a stick over the fire. They turn slowly and get brown.</summary>
    public sealed class Roast : MonoBehaviour
    {
        public const float Takes = 14f;
        private static readonly Color RawMeat = new Color(0.40f, 0.17f, 0.14f, 0.3f), Done = new Color(0.20f, 0.10f, 0.05f, 0.4f);
        private Transform _spit;
        private Texture2D _colour;
        private Material _meat;
        private float _time;

        public bool Ready => _time >= Takes;

        public static Roast Over(Vector3 fire, float yaw, Material wood, Material skin)
        {
            var r = new GameObject("Roast").AddComponent<Roast>();
            r.transform.SetPositionAndRotation(fire, Quaternion.Euler(0f, yaw, 0f));
            r.Build(wood, skin);
            return r;
        }

        private void Build(Material wood, Material skin)
        {
            _colour = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            _meat = new Material(skin);
            _meat.SetTexture("_BaseMap", _colour);
            Paint(0f);
            foreach (int side in new[] { -1, 1 }) Part("Post", transform, new[] { new Vector2(-0.05f, 0.016f), new Vector2(0.72f, 0.013f) }, wood, new Vector3(side * 0.62f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f - side * 4f));
            _spit = new GameObject("Spit").transform;
            _spit.SetParent(transform, false);
            _spit.localPosition = Vector3.up * 0.68f;
            Part("Stick", _spit, new[] { new Vector2(-0.8f, 0.010f), new Vector2(0.8f, 0.010f) }, wood, Vector3.zero, Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                float a = 0.052f + 0.008f * (i % 2), l = 0.075f + 0.012f * ((i + 1) % 2);
                var lump = new[] { new Vector2(-l, 0.004f), new Vector2(-l * 0.8f, a * 0.62f), new Vector2(-l * 0.25f, a), new Vector2(l * 0.35f, a * 0.92f), new Vector2(l * 0.85f, a * 0.55f), new Vector2(l, 0.004f) };
                // Flat uneven cuts, not balls.
                Part("Meat", _spit, lump, _meat, new Vector3(-0.29f + i * 0.17f, 0f, 0f), Quaternion.Euler(i * 23f, 0f, 9f - i * 7f)).localScale = new Vector3(1f, 1.35f - 0.12f * (i % 3), 0.62f + 0.1f * (i % 2));
            }
        }

        private void Paint(float done)
        {
            Color c = Color.Lerp(RawMeat, Done, Mathf.SmoothStep(0f, 1f, done));
            for (int i = 0; i < 4; i++) _colour.SetPixel(i % 2, i / 2, c * (i % 3 == 0 ? 1f : 0.86f));
            _colour.Apply();
        }

        /// <summary>A round body along x; each point gives the place and the thickness.</summary>
        private static Transform Part(string name, Transform parent, Vector2[] line, Material material, Vector3 at, Quaternion turn)
        {
            const int Sides = 9;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            for (int i = 0; i < line.Length; i++)
                for (int k = 0; k <= Sides; k++)
                {
                    float a = k * Mathf.PI * 2f / Sides, bump = 1f + (line.Length > 2 ? 0.16f : 0f) * Mathf.Sin(k * 2.3f + i * 1.7f) * (k == Sides ? 0f : k == 0 ? 0f : 1f);
                    points.Add(new Vector3(line[i].x, Mathf.Cos(a) * line[i].y * bump, Mathf.Sin(a) * line[i].y * bump));
                    uv.Add(new Vector2(k / (float)Sides, line[i].x * 2f));
                    if (i == 0 || k == Sides) continue;
                    int p = (i - 1) * (Sides + 1) + k, q = p + Sides + 1;
                    faces.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q });
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localRotation = turn;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            _spit.localRotation = Quaternion.Euler(_time * 38f, 0f, 0f);
            Paint(Mathf.Clamp01(_time / Takes));
        }

        private void OnDestroy()
        {
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>()) Destroy(f.sharedMesh);
            Destroy(_colour);
            Destroy(_meat);
        }
    }
}
