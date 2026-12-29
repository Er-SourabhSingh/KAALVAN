using UnityEngine;

namespace Kaalvan.Data
{
    [CreateAssetMenu(menuName = "KAALVAN/Herd Mission")]
    public sealed class MissionConfig : ScriptableObject
    {
        public float observeDistance = 22f;
        public float observeSeconds = 3f;
        public float interactRange = 2.5f;
    }
}
