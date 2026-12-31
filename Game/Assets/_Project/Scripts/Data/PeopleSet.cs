using System;
using UnityEngine;

namespace Kaalvan.Data
{
    /// <summary>One kind of villager: body, clothes and movements.</summary>
    [Serializable]
    public sealed class PersonKind
    {
        public string name;
        public bool woman;
        public GameObject model;
        public Material body, hair;
        public AnimationClip[] moves; // in the order of PersonMove
    }

    /// <summary>All people except Corbett (SPEC-21).</summary>
    [CreateAssetMenu(menuName = "KAALVAN/People")]
    public sealed class PeopleSet : ScriptableObject
    {
        public PersonKind[] kinds;
        public GameObject drum;
        public Material drumSkin;

        public PersonKind Find(string kind) => Array.Find(kinds, k => k.name == kind);
    }
}
