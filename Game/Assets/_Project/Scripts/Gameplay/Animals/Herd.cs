using System;
using System.Collections.Generic;
using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>Creates the deer, passes sounds to them and spreads the alarm.</summary>
    public sealed class Herd : MonoBehaviour
    {
        private readonly List<DeerBrain> _deer = new List<DeerBrain>();
        private IThreat _threat;

        public Vector2 Centre { get; private set; }
        public event Action Fled;

        public void Initialise(DeerConfig config, PlayerMovementConfig playerConfig, ForestMap map,
            IThreat threat, ForestPalette palette)
        {
            _threat = threat;
            Centre = map.HerdCentre;
            for (int i = 0; i < config.herdSize; i++)
            {
                var go = new GameObject("Chital " + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.position = map.GroundPoint(Centre + Random.insideUnitCircle * config.herdRadius);
                var brain = go.AddComponent<DeerBrain>();
                brain.Initialise(config, playerConfig, map, threat, this);
                go.AddComponent<DeerVisual>().Initialise(brain, palette, i == 0);
                _deer.Add(brain);
            }
        }

        public float NearestDistance()
        {
            float best = float.MaxValue;
            for (int i = 0; i < _deer.Count; i++)
                best = Mathf.Min(best, Vector3.Distance(_deer[i].transform.position, _threat.Position));
            return best;
        }

        public float HighestAwareness()
        {
            float best = 0f;
            for (int i = 0; i < _deer.Count; i++) best = Mathf.Max(best, _deer[i].Awareness.Level);
            return best;
        }

        public void MoveCentre(Vector2 centre) => Centre = centre;

        public void SpreadAlarm(DeerBrain source)
        {
            for (int i = 0; i < _deer.Count; i++)
                if (_deer[i] != source) _deer[i].AlarmAfter(Random.Range(0.15f, 1.2f));
            Fled?.Invoke();
        }

        private void OnEnable() => NoiseSystem.Emitted += OnNoise;
        private void OnDisable() => NoiseSystem.Emitted -= OnNoise;

        private void OnNoise(Vector3 position, float radius)
        {
            for (int i = 0; i < _deer.Count; i++) _deer[i].Hear(position, radius);
        }
    }
}
