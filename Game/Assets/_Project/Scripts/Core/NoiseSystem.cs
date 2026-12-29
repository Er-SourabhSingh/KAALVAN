using System;
using UnityEngine;

namespace Kaalvan.Core
{
    /// <summary>Anything loud calls Emit. Animals listen, so they never have to search for sounds.</summary>
    public static class NoiseSystem
    {
        public static event Action<Vector3, float> Emitted;

        public static void Emit(Vector3 position, float radius)
        {
            if (radius > 0f) Emitted?.Invoke(position, radius);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetListeners() => Emitted = null;
    }
}
