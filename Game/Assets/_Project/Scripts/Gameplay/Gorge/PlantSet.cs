using System;
using UnityEngine;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>All plants and rocks of the gorge: their shapes and how they are spread.</summary>
    [CreateAssetMenu(menuName = "KAALVAN/Plant Set")]
    public sealed class PlantSet : ScriptableObject
    {
        public enum Kind { Tree, Grass, Small, Rock }

        [Serializable]
        public struct Level
        {
            public Mesh mesh;
            public Material[] materials;
        }

        [Serializable]
        public sealed class Plant
        {
            public string name;
            public Kind kind;
            [Tooltip("Best first")] public Level[] levels;
            [Tooltip("How many on each 100 square metres of the right ground")] public float per100;
            [Tooltip("Wish for litter, grass, soil and rock ground, 0 to 1")] public Vector4 likes;
            public Vector2 scale = Vector2.one;
            [Tooltip("0 stands upright, 1 leans with the ground")] public float lean;
            public float sink;
            [Tooltip("High enough to hide a crouching man")] public bool tall;
            [Tooltip("Radius of what stops a walker. 0 for none")] public float solid;
        }

        public Plant[] plants;
    }
}
