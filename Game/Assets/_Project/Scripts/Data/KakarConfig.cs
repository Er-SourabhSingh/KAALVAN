using UnityEngine;

namespace Kaalvan.Data
{
    /// <summary>The barking deer. Distances in metres, rates per second. The numbers are design choices, not measured facts.</summary>
    [CreateAssetMenu(menuName = "KAALVAN/Barking deer")]
    public sealed class KakarConfig : ScriptableObject
    {
        [Header("Movement")]
        public float walkSpeed = 0.7f;   // the speeds the animations were made for
        public float runSpeed = 7f;
        public float fleeDistance = 55f;
        public float homeRadius = 9f;

        [Header("Senses")]
        public float sightRange = 48f;
        public float sightAngle = 290f;
        public float hearingFactor = 3.2f; // times the noise radius
        public float scentRange = 65f;
        public float personalDistance = 7f;

        [Header("Fear: 0 calm, 1 runs")]
        public float alertLevel = 0.3f;
        public float barkLevel = 0.62f;
        public float calmRate = 0.035f;
        public float stillFactor = 0.03f;
        public float slowFactor = 0.22f;
        public float walkFactor = 0.45f;
        public float fastFactor = 1.5f;
        public float lowFactor = 0.45f;   // a crouching person shows less
        public float scentRate = 0.3f;
        public float heardOnce = 0.09f;
        public float tigressFear = 2f;
    }
}
