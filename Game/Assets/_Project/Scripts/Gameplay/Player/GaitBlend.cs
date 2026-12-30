using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>
    /// How much of each movement clip to show at a given speed. All moving clips share one stride position,
    /// and the stride goes forward by distance, so planted feet stay on their spot at every speed.
    /// </summary>
    public static class GaitBlend
    {
        public static readonly string[] Names = { "Idle", "Walk", "Jog", "Run", "CrouchIdle", "Crouch" };

        /// <summary>Speed each clip was made for, in metres per second. The same numbers are in corbett_moves.py.</summary>
        public static readonly float[] Speeds = { 0f, 1.8f, 3.5f, 5.5f, 0f, 0.9f };

        /// <summary>Metres covered by one full stride (two steps).</summary>
        public static readonly float[] Strides = { 0f, 1.8f * 29f / 30f, 3.5f * 22f / 30f, 5.5f * 19f / 30f, 0f, 0.9f * 36f / 30f };

        /// <summary>Fills weights (one per clip, together 1). crouch is 0 standing to 1 crouched.</summary>
        public static void Weigh(float speed, float crouch, float[] weights)
        {
            speed = Mathf.Max(0f, speed);
            crouch = Mathf.Clamp01(crouch);
            for (int i = 0; i < weights.Length; i++) weights[i] = 0f;
            int from = speed < Speeds[1] ? 0 : speed < Speeds[2] ? 1 : 2;
            float part = Mathf.InverseLerp(Speeds[from], Speeds[from + 1], speed);
            weights[from] = (1f - part) * (1f - crouch);
            weights[from + 1] = part * (1f - crouch);
            float low = Mathf.InverseLerp(0f, Speeds[5], speed);
            weights[4] = (1f - low) * crouch;
            weights[5] = low * crouch;
        }

        /// <summary>Share of a stride per second. Zero when nothing moves.</summary>
        public static float StridesPerSecond(float speed, float[] weights)
        {
            float stride = 0f;
            for (int i = 0; i < weights.Length; i++) stride += weights[i] * Strides[i];
            return stride < 0.001f ? 0f : speed / stride;
        }
    }
}
