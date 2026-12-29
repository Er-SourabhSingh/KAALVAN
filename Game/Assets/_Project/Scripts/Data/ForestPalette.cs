using UnityEngine;

namespace Kaalvan.Data
{
    /// <summary>Materials used by the placeholder world. Referencing them here keeps their shaders in the build.</summary>
    [CreateAssetMenu(menuName = "KAALVAN/Forest Palette")]
    public sealed class ForestPalette : ScriptableObject
    {
        public Material ground;
        public Material bark;
        public Material leafDark;
        public Material leafOlive;
        public Material rock;
        public Material grass;
        public Material print;
        public Material deerCoat;
        public Material deerPale;
        public Material dark;
        public Material jacket;
        public Material trousers;
        public Material skin;
    }
}
