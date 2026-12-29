using UnityEngine;
using UnityEngine.Rendering;

namespace Kaalvan.Data
{
    /// <summary>What one quality level draws. It must never change a game rule.</summary>
    [CreateAssetMenu(menuName = "KAALVAN/Quality Profile")]
    public sealed class QualityProfile : ScriptableObject
    {
        public RenderPipelineAsset pipeline;
        public int framesPerSecond = 30;

        [Header("Plants")]
        [Range(0f, 1f)] public float grassDensity = 0.4f;
        public float grassDistance = 25f;
        [Tooltip("Metres where trees change to simpler shapes, and then to pictures")]
        public float treeNear = 14f;
        public float treeMiddle = 40f;
        public float treeFar = 220f;

        [Header("Looks")]
        [Range(0, 12)] public int furLayers;
        public bool groundBumps;
        [Tooltip("0 full size textures, 1 half size")]
        public int textureDrop = 1;
        public float groundDetail = 0.6f;
    }
}
