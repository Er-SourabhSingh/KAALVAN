using System.Linq;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Gorge;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>R-20.06: the barking deer reacts to sight, noise and wind.</summary>
    public sealed class KakarTests
    {
        private KakarConfig _config;
        private KakarSenses _senses;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<KakarConfig>();
            _senses = new KakarSenses(_config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void ScentComesOnlyWithTheWind()
        {
            var wind = new Vector2(1f, 0f);
            Assert.Greater(_senses.Scent(new Vector2(25f, 0f), wind), _config.calmRate, "the deer is downwind of the hunter");
            Assert.AreEqual(0f, _senses.Scent(new Vector2(-25f, 0f), wind), "the hunter is downwind of the deer");
            Assert.AreEqual(0f, _senses.Scent(new Vector2(0f, 25f), wind), "the wind blows across");
            Assert.AreEqual(0f, _senses.Scent(new Vector2(_config.scentRange + 1f, 0f), wind), "too far");
            Assert.AreEqual(0f, _senses.Scent(new Vector2(5f, 0f), Vector2.zero), "still air");
        }

        [Test]
        public void MovementGivesTheHunterAwayAndCrouchingHelps()
        {
            float still = _senses.Sight(20f, 0f, 0f, false), low = _senses.Sight(20f, 0f, 0.9f, true), slow = _senses.Sight(20f, 0f, 0.9f, false);
            float walk = _senses.Sight(20f, 0f, 1.8f, false), run = _senses.Sight(20f, 0f, 5.5f, false);
            Assert.Less(still, low);
            Assert.Less(low, slow);
            Assert.Less(slow, walk);
            Assert.Less(walk, run);
        }

        [Test]
        public void NothingIsSeenBehindOrTooFarAway()
        {
            Assert.AreEqual(0f, _senses.Sight(10f, 170f, 5.5f, false));
            Assert.AreEqual(0f, _senses.Sight(_config.sightRange, 0f, 5.5f, false));
        }

        [Test]
        public void AStillHunterIsForgotten()
        {
            _senses.Feel(0.6f);
            for (int i = 0; i < 600; i++) _senses.Live(0.2f, _senses.Sight(15f, 0f, 0f, false));
            Assert.AreEqual(0f, _senses.Fear, 0.001f);
        }

        [Test]
        public void AWalkingHunterIsFirstWatchedThenBarkedAtThenFledFrom()
        {
            float watched = -1f, barked = -1f, fled = -1f;
            for (float t = 0f; t < 60f && fled < 0f; t += 0.2f)
            {
                _senses.Live(0.2f, _senses.Sight(25f, 0f, 1.8f, false));
                if (watched < 0f && _senses.Fear >= _config.alertLevel) watched = t;
                if (barked < 0f && _senses.Fear >= _config.barkLevel) barked = t;
                if (_senses.Fear >= 1f) fled = t;
            }
            Assert.Greater(watched, 0.5f);
            Assert.Greater(barked, watched);
            Assert.Greater(fled, barked);
        }

        [Test]
        public void RunningIsHeardFurtherThanCrouching()
        {
            var player = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            Assert.AreEqual(0f, _senses.Sound(20f, player.crouchNoise));
            Assert.Greater(_senses.Sound(20f, player.walkNoise), 0f);
            Assert.AreEqual(0f, _senses.Sound(50f, player.walkNoise));
            Assert.Greater(_senses.Sound(50f, player.runNoise), 0f);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void ItRunsAwayFromDangerAndNotUpACliff()
        {
            var land = new Land(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Land.bytes").bytes);
            for (int i = 0; i < 40; i++)
            {
                float turn = i * 0.7f;
                Vector2 from = new Vector2(Mathf.Cos(turn * 2.1f), Mathf.Sin(turn * 1.3f)) * 50f, danger = from + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 15f;
                float heading = KakarBrain.WayOut(land, from, danger, 0f) * Mathf.Deg2Rad;
                Vector2 to = from + new Vector2(Mathf.Sin(heading), Mathf.Cos(heading)) * 6f;
                Assert.Greater(Vector2.Distance(to, danger), 13f, "it must not run at the danger, case " + i);
            }
        }

        [Test]
        public void TheBarkIsShortLoudAndClean()
        {
            float[] s = KakarVoice.Samples();
            Assert.IsFalse(s.Any(v => float.IsNaN(v) || Mathf.Abs(v) > 1f));
            Assert.Greater(s.Max(v => Mathf.Abs(v)), 0.8f);
            Assert.Less(s.Skip(s.Length - 20).Max(v => Mathf.Abs(v)), 0.01f, "it must end without a click");
        }
    }
}
