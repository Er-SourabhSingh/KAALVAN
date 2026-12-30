using UnityEngine;

namespace Kaalvan.Data
{
    [CreateAssetMenu(menuName = "KAALVAN/Player Movement")]
    public sealed class PlayerMovementConfig : ScriptableObject
    {
        [Header("Speed (metres per second)")]
        public float crouchSpeed = 0.9f;
        public float walkSpeed = 1.8f;
        public float jogSpeed = 3.5f;
        public float runSpeed = 5.5f;
        public float acceleration = 16f;
        public float deceleration = 22f;
        [Range(0f, 1f)] public float airControl = 0.35f;
        public float turnSpeed = 540f;

        [Header("Joystick (0 to 1)")]
        public float deadZone = 0.12f;
        public float jogThreshold = 0.6f;

        [Header("Jump")]
        public float jumpHeight = 1f;
        public float gravity = -20f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.1f;

        [Header("Noise radius (metres)")]
        public float crouchNoise = 3f;
        public float walkNoise = 8f;
        public float jogNoise = 14f;
        public float runNoise = 20f;
        public float noiseInterval = 0.4f;

        public float SpeedFor(float stick, bool run, bool crouch = false)
        {
            if (stick < deadZone) return 0f;
            if (crouch) return crouchSpeed;
            if (run) return runSpeed;
            return stick < jogThreshold ? walkSpeed : jogSpeed;
        }

        public float NoiseFor(float speed, bool crouch = false)
        {
            if (speed < 0.3f) return 0f;
            if (crouch) return crouchNoise;
            if (speed <= walkSpeed + 0.3f) return walkNoise;
            return speed <= jogSpeed + 0.3f ? jogNoise : runNoise;
        }
    }
}
