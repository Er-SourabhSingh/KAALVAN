using UnityEngine;

namespace Kaalvan.Data
{
    /// <summary>How fear moves the heart. Fear runs from 0 (calm) to 1 (terror).</summary>
    [CreateAssetMenu(menuName = "KAALVAN/Fear")]
    public sealed class FearConfig : ScriptableObject
    {
        [Header("Heart, beats per minute")]
        public float calmBeats = 65f;
        public float terrorBeats = 150f;
        [Tooltip("How fast the heart itself can change, in beats per minute each second")]
        public float heartRise = 45f;
        public float heartFall = 9f;

        [Header("Fear per second")]
        public float riseRate = 0.8f;
        public float calmRate = 0.06f;
        [Tooltip("Calming is this many times faster when the player stands still")]
        public float stillFactor = 2f;

        [Header("Effects")]
        [Tooltip("Below this fear the heart is not heard")]
        public float audibleFrom = 0.15f;
        [Tooltip("Rifle movement in degrees when calm and in terror")]
        public float calmSway = 0.15f;
        public float terrorSway = 1.6f;
    }
}
