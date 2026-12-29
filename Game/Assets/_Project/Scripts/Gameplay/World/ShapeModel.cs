using UnityEngine;

namespace Kaalvan.Gameplay.World
{
    /// <summary>Helpers for placeholder characters made from Unity's basic shapes.</summary>
    public static class ShapeModel
    {
        public static Transform Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 euler,
            Vector3 scale, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        /// <summary>A limb that swings from its top. Returns the pivot to rotate.</summary>
        public static Transform Limb(Transform parent, Vector3 joint, float length, float width, Material material)
        {
            var pivot = new GameObject("Limb").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = joint;
            Part(PrimitiveType.Capsule, pivot, Vector3.down * length * 0.5f, Vector3.zero,
                 new Vector3(width, length * 0.5f, width), material);
            return pivot;
        }
    }
}
