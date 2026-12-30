using Kaalvan.Data;
using UnityEngine;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>What a barking deer sees, hears and smells, and how afraid it is. Pure rules, no scene objects.</summary>
    public sealed class KakarSenses
    {
        private readonly KakarConfig _config;

        /// <summary>0 is calm, 1 means it runs.</summary>
        public float Fear { get; private set; }

        public KakarSenses(KakarConfig config) => _config = config;

        /// <summary>Fear per second from something in open view. Movement gives a hunter away; a still one is hardly noticed.</summary>
        public float Sight(float distance, float angle, float speed, bool low)
        {
            if (distance >= _config.sightRange || angle > _config.sightAngle * 0.5f) return 0f;
            float movement = speed < 0.2f ? _config.stillFactor
                : speed < 1.2f ? _config.slowFactor
                : speed < 2.2f ? _config.walkFactor : _config.fastFactor;
            if (distance < _config.personalDistance && speed >= 0.2f) movement = 10f;
            return (1f - distance / _config.sightRange) * movement * (low ? _config.lowFactor : 1f);
        }

        /// <summary>Fear per second from scent. Wind carries scent only from the source towards the deer.</summary>
        public float Scent(Vector2 fromSource, Vector2 wind)
        {
            float distance = fromSource.magnitude;
            if (distance < 0.01f || wind.sqrMagnitude < 0.01f) return 0f;
            float along = Vector2.Dot(fromSource / distance, wind.normalized);
            float range = _config.scentRange * Mathf.InverseLerp(0.6f, 0.95f, along);
            return distance < range ? (1f - distance / range) * _config.scentRate : 0f;
        }

        /// <summary>Fear from one sound that can be heard within a radius.</summary>
        public float Sound(float distance, float radius)
        {
            float range = radius * _config.hearingFactor;
            return distance < range ? _config.heardOnce * (0.3f + 0.7f * (1f - distance / range)) : 0f;
        }

        public void Feel(float amount) => Fear = Mathf.Clamp01(Fear + amount);

        /// <summary>One moment of life: new fear comes in, old fear fades. Weak signs are therefore forgotten.</summary>
        public void Live(float seconds, float fearPerSecond) => Feel((fearPerSecond - _config.calmRate) * seconds);
    }
}
