using Kaalvan.Data;
using UnityEngine;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>How suspicious one deer is: 0 is calm and 1 means it runs. Pure rules, no scene objects.</summary>
    public sealed class Awareness
    {
        private readonly DeerConfig _config;
        private readonly float _walkLimit;
        private readonly float _jogLimit;

        public float Level { get; private set; }
        public bool Alarmed => Level >= 1f;

        public Awareness(DeerConfig config, PlayerMovementConfig player)
        {
            _config = config;
            _walkLimit = player.walkSpeed + 0.3f;
            _jogLimit = player.jogSpeed + 0.3f;
        }

        public void Look(float seconds, float distance, bool visible, float threatSpeed)
        {
            if (visible && distance <= _config.personalDistance)
            {
                Level = 1f;
                return;
            }
            if (visible && distance < _config.sightRange)
                Add((1f - distance / _config.sightRange) * MovementFactor(threatSpeed) * seconds);
            else
                Level = Mathf.Max(0f, Level - _config.calmRate * seconds);
        }

        public void Hear(float distance, float radius)
        {
            float range = radius * _config.hearingFactor;
            if (distance < range) Add(_config.heardBase + _config.heardByDistance * (1f - distance / range));
        }

        public void Alarm() => Level = 1f;
        public void Calm() => Level = 0f;

        private void Add(float amount) => Level = Mathf.Min(1f, Level + amount);

        private float MovementFactor(float speed)
        {
            if (speed < 0.3f) return _config.stillFactor;
            if (speed <= _walkLimit) return _config.walkFactor;
            return speed <= _jogLimit ? _config.jogFactor : _config.runFactor;
        }
    }
}
