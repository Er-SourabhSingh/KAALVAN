using System;
using Kaalvan.Core;
using UnityEngine;

namespace Kaalvan.Gameplay.Tracking
{
    /// <summary>One readable print. It is plain data; TrailBuilder draws all prints as one mesh.</summary>
    public sealed class Footprint : IInteractable
    {
        public Vector3 Position { get; }
        public Vector3 Direction { get; }
        public string Species { get; }
        public float AgeHours { get; }
        public bool Examined { get; private set; }

        public string Verb => "Examine";
        public event Action<Footprint, bool> WasExamined;

        public Footprint(Vector3 position, Vector3 direction, string species, float ageHours)
        {
            Position = position;
            Direction = direction;
            Species = species;
            AgeHours = ageHours;
        }

        /// <summary>Reading a print again shows the text again, but only the first time counts.</summary>
        public void Interact()
        {
            bool first = !Examined;
            Examined = true;
            WasExamined?.Invoke(this, first);
        }

        public string Describe() =>
            $"{Species}\nMoving {Bearing.NameOf(Direction)}\n{DescribeAge(AgeHours)}";

        public static string DescribeAge(float hours)
        {
            if (hours < 0.5f) return "Very fresh. They are close: walk softly";
            if (hours < 2f) return "Fresh, less than two hours old";
            return $"About {Mathf.RoundToInt(hours)} hours old";
        }
    }
}
