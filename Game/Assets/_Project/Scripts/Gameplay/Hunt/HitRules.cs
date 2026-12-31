using UnityEngine;

namespace Kaalvan.Gameplay.Hunt
{
    public enum Hit { Miss, Wound, Deadly }
    public enum BodyPart { None, Limb, Trunk, Heart, Head }

    /// <summary>Where the body is at the moment of the shot. All points in the world.</summary>
    public struct BodyPose
    {
        public Vector3 Head, Neck, Heart, Chest, Hips;
        public Vector3 LeftElbow, RightElbow, LeftKnee, RightKnee;
        public Vector3 LeftHand, RightHand, LeftFoot, RightFoot;
    }

    /// <summary>
    /// D-18: an animal dies only from a hit in the head, the upper neck or the heart area. Anything else wounds.
    /// A heavy bullet goes through, so only its line counts, not what it touches first.
    /// </summary>
    public static class HitRules
    {
        public const float HeadSize = 0.14f, NeckSize = 0.11f, HeartSize = 0.17f, TrunkSize = 0.23f, LimbSize = 0.07f;

        public static Hit Judge(Vector3 from, Vector3 way, BodyPose b)
        {
            BodyPart part = Part(from, way, b, 1f);
            return part == BodyPart.None ? Hit.Miss : part >= BodyPart.Heart ? Hit.Deadly : Hit.Wound;
        }

        /// <param name="size">How thick the body is; the tigress is 1.</param>
        public static BodyPart Part(Vector3 from, Vector3 way, BodyPose b, float size)
        {
            way.Normalize();
            if (Near(from, way, b.Head, b.Head) < HeadSize * size || Near(from, way, b.Neck, b.Head) < NeckSize * size) return BodyPart.Head;
            if (Near(from, way, b.Heart, b.Heart) < HeartSize * size) return BodyPart.Heart;
            if (Near(from, way, b.Hips, b.Chest) < TrunkSize * size || Near(from, way, b.Chest, b.Neck) < TrunkSize * 0.8f * size) return BodyPart.Trunk;
            float thin = LimbSize * size;
            bool limb = Near(from, way, b.Chest, b.LeftElbow) < thin || Near(from, way, b.LeftElbow, b.LeftHand) < thin
                     || Near(from, way, b.Chest, b.RightElbow) < thin || Near(from, way, b.RightElbow, b.RightHand) < thin
                     || Near(from, way, b.Hips, b.LeftKnee) < thin || Near(from, way, b.LeftKnee, b.LeftFoot) < thin
                     || Near(from, way, b.Hips, b.RightKnee) < thin || Near(from, way, b.RightKnee, b.RightFoot) < thin;
            return limb ? BodyPart.Limb : BodyPart.None;
        }

        /// <summary>Smallest distance between the bullet's line and a part of the body from a to b.</summary>
        public static float Near(Vector3 from, Vector3 way, Vector3 a, Vector3 b)
        {
            Vector3 part = b - a, gap = a - from;
            float pp = part.sqrMagnitude, pw = Vector3.Dot(part, way), pg = Vector3.Dot(part, gap), wg = Vector3.Dot(way, gap);
            float below = pp - pw * pw, t = below > 1e-6f ? Mathf.Clamp01((pw * wg - pg) / below) : 0f;
            Vector3 point = a + part * t;
            float along = Mathf.Max(0f, Vector3.Dot(point - from, way));
            return Vector3.Distance(point, from + way * along);
        }
    }
}
