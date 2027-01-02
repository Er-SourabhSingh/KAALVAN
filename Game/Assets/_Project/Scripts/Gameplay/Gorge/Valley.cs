using UnityEngine;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>
    /// The valley of the long shot (SPEC-29): real land with 200 yards of air between a pine and a steep grass slope.
    /// The place is a reconstruction, found by searching the height data. x is east and z is north, in metres.
    /// </summary>
    public static class Valley
    {
        public static readonly Vector2Int Middle = new Vector2Int(-300, -350);
        public static readonly Vector2 Start = new Vector2(-210f, -449f), Pine = new Vector2(-280f, -430f), Grass = new Vector2(-343f, -258f);

        /// <summary>Where he lies: beside the trunk, on the side of the valley.</summary>
        public static readonly Vector2 Rest = Pine + (Grass - Pine).normalized * 0.7f + new Vector2(1.1f, 0.4f);

        /// <summary>The ghooral stand a few metres apart along the slope.</summary>
        public static Vector2 Feeding(int i)
        {
            Vector2 along = new Vector2(Grass.y - Pine.y, Pine.x - Grass.x).normalized;
            return Grass + along * ((i - 1) * 7f) + (Grass - Pine).normalized * (i % 2 * 4f);
        }

        /// <summary>Short grass where he lies, so that no blade stands before the sights.</summary>
        public static bool Trodden(float x, float z)
        {
            var p = new Vector2(x, z) - Pine;
            if (p.sqrMagnitude > 400f) return false;
            Vector2 way = (Grass - Pine).normalized;
            float along = Mathf.Clamp(Vector2.Dot(p, way), 0f, 9f);
            return (p - way * along).sqrMagnitude < 9f;
        }
    }
}
