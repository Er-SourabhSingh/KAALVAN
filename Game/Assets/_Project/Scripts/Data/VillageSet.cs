using UnityEngine;

namespace Kaalvan.Data
{
    /// <summary>Shapes and materials of the village (SPEC-23). The material lists follow the parts of each mesh.</summary>
    [CreateAssetMenu(menuName = "KAALVAN/Village")]
    public sealed class VillageSet : ScriptableObject
    {
        [System.Serializable]
        public struct Thing
        {
            public Mesh[] meshes; // best first
            public Material[] materials;
        }

        public Thing houseA, houseB, doorLeaf, gothLeaf, spring, straw, pot, hearth, sickle, sheaf, wheat, stubble;
        public Material wall, paving, fire;
        public GameObject cowModel;
        public AnimationClip[] cowMoves; // in the order of YardCow.Moves
        public Material cow;
    }
}
