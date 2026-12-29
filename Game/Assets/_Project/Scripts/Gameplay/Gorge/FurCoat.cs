using System.Collections.Generic;
using UnityEngine;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>Draws the coat again in thin layers above the skin. With 0 layers only the painted skin is left.</summary>
    public sealed class FurCoat : MonoBehaviour
    {
        private static readonly int LayerId = Shader.PropertyToID("_Layer");

        private SkinnedMeshRenderer _renderer;
        private Material _skin, _face, _fur;
        private readonly List<Material> _layers = new List<Material>();

        public void Initialise(SkinnedMeshRenderer body, Material skin, Material face, Material fur)
        {
            _renderer = body;
            _skin = skin;
            _face = face;
            _fur = fur;
            // Unity repeats only the last part of a mesh for extra materials, so the coat must come last.
            Mesh mesh = Instantiate(body.sharedMesh);
            int[] coat = mesh.GetTriangles(0), face_ = mesh.GetTriangles(1);
            mesh.SetTriangles(face_, 0);
            mesh.SetTriangles(coat, 1);
            body.sharedMesh = mesh;
            SetLayers(0);
        }

        public void SetLayers(int count)
        {
            var materials = new List<Material> { _face, _skin };
            for (int i = 1; i <= count; i++)
            {
                if (_layers.Count < i) _layers.Add(new Material(_fur));
                _layers[i - 1].SetFloat(LayerId, i / (float)count);
                materials.Add(_layers[i - 1]);
            }
            _renderer.sharedMaterials = materials.ToArray();
        }

        private void OnDestroy()
        {
            foreach (Material layer in _layers) Destroy(layer);
        }
    }
}
