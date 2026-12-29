using UnityEngine;

namespace Kaalvan.Data
{
    [CreateAssetMenu(menuName = "KAALVAN/Deer")]
    public sealed class DeerConfig : ScriptableObject
    {
        [Header("Movement")]
        public float walkSpeed = 1.2f;
        public float fleeSpeed = 11f;
        public float fleeDistance = 80f;
        public float herdRadius = 9f;
        public int herdSize = 5;

        [Header("Senses")]
        public float sightRange = 35f;
        public float sightAngle = 300f;
        public float hearingFactor = 2f;

        [Header("Awareness: 0 calm, 1 flees. Values are per second")]
        public float stillFactor = 0.08f;
        public float walkFactor = 0.4f;
        public float jogFactor = 1.1f;
        public float runFactor = 2f;
        public float calmRate = 0.12f;
        public float alertLevel = 0.4f;
        public float heardBase = 0.1f;
        public float heardByDistance = 0.25f;
        public float personalDistance = 6f;
        public float recoverSeconds = 12f;
    }
}
