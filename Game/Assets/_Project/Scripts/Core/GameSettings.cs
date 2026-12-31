using System;
using UnityEngine;

namespace Kaalvan.Core
{
    /// <summary>What the player has chosen. Kept on the phone.</summary>
    public static class GameSettings
    {
        private const string Q = "kaalvan.quality", L = "kaalvan.look", S = "kaalvan.sound", N = "kaalvan.numbers";

        public static event Action Changed;

        /// <summary>-1 lets the game choose by the memory of the phone; 0 Low, 1 Medium, 2 High.</summary>
        public static int Quality { get => Mathf.Clamp(PlayerPrefs.GetInt(Q, -1), -1, 2); set { PlayerPrefs.SetInt(Q, Mathf.Clamp(value, -1, 2)); Tell(); } }
        /// <summary>How fast a finger turns the view, 0.4 to 2.</summary>
        public static float Look { get => Mathf.Clamp(PlayerPrefs.GetFloat(L, 1f), 0.4f, 2f); set { PlayerPrefs.SetFloat(L, Mathf.Clamp(value, 0.4f, 2f)); Tell(); } }
        public static float Sound { get => Mathf.Clamp01(PlayerPrefs.GetFloat(S, 1f)); set { PlayerPrefs.SetFloat(S, Mathf.Clamp01(value)); Tell(); } }
        /// <summary>Frames per second and memory, for testing.</summary>
        public static bool Numbers { get => PlayerPrefs.GetInt(N, 1) == 1; set { PlayerPrefs.SetInt(N, value ? 1 : 0); Tell(); } }

        private static void Tell()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
