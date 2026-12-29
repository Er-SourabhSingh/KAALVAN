using Kaalvan.Data;
using Kaalvan.Gameplay.Fear;
using NUnit.Framework;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>TC-21.01 and TC-21.02: the heartbeat (R-20.07).</summary>
    public sealed class FearTests
    {
        private const float Frame = 1f / 30f;
        private FearConfig _config;
        private FearModel _model;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<FearConfig>();
            _model = new FearModel(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private int Run(float seconds, float pressure, bool still, FearModel model = null, float step = Frame)
        {
            int beats = 0;
            int steps = Mathf.RoundToInt(seconds / step);
            for (int i = 0; i < steps; i++) beats += (model ?? _model).Tick(step, pressure, still);
            return beats;
        }

        [Test]
        public void CalmHeartBeats65TimesAMinuteAndIsSilent()
        {
            Assert.AreEqual(65, Run(60f, 0f, true), 1);
            Assert.AreEqual(0f, _model.HeartVolume);
        }

        [Test]
        public void TerrorReaches150AndNeverMore()
        {
            Run(5f, 1f, false);
            Assert.AreEqual(150f, _model.BeatsPerMinute, 0.01f);
            Assert.AreEqual(150, Run(60f, 1f, false), 1);
            Assert.AreEqual(1f, _model.HeartVolume, 0.001f);
        }

        [Test]
        public void HeartNeverJumps()
        {
            float before = _model.BeatsPerMinute;
            for (int i = 0; i < 300; i++)
            {
                if (i == 100) _model.Shock(1f);
                _model.Tick(Frame, i > 200 ? 1f : 0f, false);
                Assert.LessOrEqual(Mathf.Abs(_model.BeatsPerMinute - before), _config.heartRise * Frame + 0.001f);
                before = _model.BeatsPerMinute;
            }
        }

        [Test]
        public void StandingStillCalmsWithin15Seconds()
        {
            _model.Shock(1f);
            Run(2f, 0f, false);
            Run(15f, 0f, true);
            Assert.Less(_model.BeatsPerMinute, 70f);
        }

        [Test]
        public void MovingCalmsMoreSlowlyThanStandingStill()
        {
            var still = new FearModel(_config);
            _model.Shock(1f);
            still.Shock(1f);
            Run(6f, 0f, false);
            Run(6f, 0f, true, still);
            Assert.Less(still.Fear, _model.Fear);
        }

        [Test]
        public void FearDoesNotFallBelowLastingDanger()
        {
            _model.Shock(1f);
            Run(60f, 0.5f, true);
            Assert.AreEqual(0.5f, _model.Fear, 0.001f);
        }

        [Test]
        public void SightsWanderMoreWhenAfraid()
        {
            float calm = _model.SwayDegrees;
            Run(5f, 1f, false);
            Assert.Greater(_model.SwayDegrees, calm * 5f);
        }

        [Test]
        public void SlowPhonesFeelTheSameHeart()
        {
            var slow = new FearModel(_config);
            Assert.AreEqual(Run(30f, 0.7f, false), Run(30f, 0.7f, false, slow, 1f / 10f), 2);
        }

        [Test]
        public void PausedTimeAndBadValuesDoNothingHarmful()
        {
            Assert.AreEqual(0, _model.Tick(0f, 1f, false));
            _model.Shock(-5f);
            _model.Tick(Frame, -3f, false);
            Assert.AreEqual(0f, _model.Fear);
        }
    }
}
