using UnityEngine;

namespace Kaalvan.Core
{
    public static class Bearing
    {
        private static readonly string[] Names =
            { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };

        /// <summary>World +Z is north and +X is east.</summary>
        public static string NameOf(Vector3 direction)
        {
            float degrees = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            return Names[Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / 45f) % 8];
        }
    }
}
