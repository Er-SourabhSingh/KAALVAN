using Kaalvan.Data;
using UnityEngine;

namespace Kaalvan.Gameplay.Fear
{
    /// <summary>
    /// Turns danger into a heartbeat. Pure rules, no scene objects.
    /// Pressure is lasting danger, such as darkness or a visible tigress. A shock is sudden, such as a growl.
    /// </summary>
    public sealed class FearModel
    {
        private readonly FearConfig _config;
        private float _beatProgress;

        public float Fear { get; private set; }
        public float BeatsPerMinute { get; private set; }

        /// <summary>0 when the heart cannot be heard, 1 at its loudest.</summary>
        public float HeartVolume => Mathf.InverseLerp(_config.audibleFrom, 1f, Fear);

        /// <summary>How far the sights wander, in degrees. It follows the heart, so it settles only when the heart does.</summary>
        public float SwayDegrees => Mathf.Lerp(_config.calmSway, _config.terrorSway,
            Mathf.InverseLerp(_config.calmBeats, _config.terrorBeats, BeatsPerMinute));

        public FearModel(FearConfig config)
        {
            _config = config;
            BeatsPerMinute = config.calmBeats;
        }

        /// <summary>For a new start.</summary>
        public void Calm() => Fear = 0f;

        public void Shock(float amount) => Fear = Mathf.Clamp01(Fear + Mathf.Max(0f, amount));

        /// <summary>Moves time on. Returns how many heartbeats happened, so sound, vibration and pulse stay together.</summary>
        public int Tick(float seconds, float pressure, bool standingStill)
        {
            if (seconds <= 0f) return 0;
            pressure = Mathf.Clamp01(pressure);
            if (Fear < pressure)
                Fear = Mathf.Min(pressure, Fear + _config.riseRate * seconds);
            else
                Fear = Mathf.Max(pressure, Fear - _config.calmRate * (standingStill ? _config.stillFactor : 1f) * seconds);

            float target = Mathf.Lerp(_config.calmBeats, _config.terrorBeats, Fear);
            float rate = target > BeatsPerMinute ? _config.heartRise : _config.heartFall;
            BeatsPerMinute = Mathf.MoveTowards(BeatsPerMinute, target, rate * seconds);

            _beatProgress += BeatsPerMinute / 60f * seconds;
            int beats = Mathf.FloorToInt(_beatProgress);
            _beatProgress -= beats;
            return beats;
        }
    }
}
