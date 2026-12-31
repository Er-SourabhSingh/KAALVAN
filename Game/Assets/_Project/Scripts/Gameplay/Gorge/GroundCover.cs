using Kaalvan.Gameplay.Village;
using UnityEngine;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>Decides what lies on the ground at a place. Ground colours and plants use the same answer, so they agree.</summary>
    public static class GroundCover
    {
        /// <summary>x leaf litter, y dry grass, z bare soil, w mossy rock. They add up to 1.</summary>
        public static Vector4 At(Land land, float x, float z)
        {
            Vector3 normal = land.Normal(x, z, 1.5f);
            float steep = Mathf.Acos(Mathf.Clamp01(normal.y)) * Mathf.Rad2Deg;
            float large = Mathf.PerlinNoise(x * 0.027f + 11.2f, z * 0.027f + 91.4f);
            float small = Mathf.PerlinNoise(x * 0.17f + 33.3f, z * 0.17f + 8.8f);

            // West and south faces get the sun and dry out; north and east faces keep oak and leaf litter.
            float sunny = Mathf.Clamp01(0.5f - normal.x * 0.7f - normal.z * 0.7f);
            float rock = Smooth(31f, 42f, steep + (small - 0.5f) * 14f);
            float grass = Smooth(0.45f, 0.68f, large * 0.75f + sunny * 0.35f + (small - 0.5f) * 0.25f);
            grass = Mathf.Max(grass, Land.Open(x, z));
            float soil = Smooth(1.5f, 0.5f, land.DistanceToTrail(x, z, out _) + (small - 0.5f) * 0.8f);

            var cover = new Vector4((1f - grass) * (1f - soil), grass * (1f - soil), soil, 0f) * (1f - rock);
            cover.w = rock;
            Vector4 village = VillagePlan.Cover(x, z, small, out float counts);
            if (counts > 0f) cover = Vector4.Lerp(cover, village, counts);
            // Water washes the stones of the bed and the banks clean.
            float brook = Smooth(4.2f, 2.2f, land.DistanceToBrook(x, z, out _) + (small - 0.5f) * 2f);
            return Vector4.Lerp(cover, new Vector4(0f, 0f, 0.35f, 0.65f), brook);
        }

        private static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    }
}
