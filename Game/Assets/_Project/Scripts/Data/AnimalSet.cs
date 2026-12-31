using System;
using UnityEngine;

namespace Kaalvan.Data
{
    /// <summary>One kind of village or wild animal: model, coats and movements.</summary>
    [Serializable]
    public sealed class AnimalKind
    {
        public string name;
        public GameObject model;
        public Material[] coats;
        public AnimationClip[] moves; // in the order of BeastMove
        /// <summary>The models are made in the size of a barking deer; this makes them life-size.</summary>
        public float size = 1f;
        public float walkMade, runMade; // metres per second of the model, before the size
        /// <summary>For the rules of hits; the tigress is 1.</summary>
        public float thick = 0.6f;
        public bool bird;
        public AudioClip[] calls = { };
    }

    [CreateAssetMenu(menuName = "KAALVAN/Animals")]
    public sealed class AnimalSet : ScriptableObject
    {
        public AnimalKind[] kinds;
        public AnimalKind Find(string kind) => Array.Find(kinds, k => k.name == kind);
    }
}
