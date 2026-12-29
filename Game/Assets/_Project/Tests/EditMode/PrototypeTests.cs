using System.Collections.Generic;
using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Tracking;
using Kaalvan.Gameplay.World;
using NUnit.Framework;
using UnityEngine;

namespace Kaalvan.Tests
{
    public sealed class PrototypeTests
    {
        private PlayerMovementConfig _player;
        private DeerConfig _deer;
        private ForestMap _map;

        [SetUp]
        public void SetUp()
        {
            _player = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            _deer = ScriptableObject.CreateInstance<DeerConfig>();
            _map = new ForestMap(7);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_deer);
        }

        [TestCase(0.05f, false, 0f)]
        [TestCase(0.4f, false, 1.8f)]
        [TestCase(0.9f, false, 3.5f)]
        [TestCase(0.9f, true, 5.5f)]
        public void StickPushChoosesSpeed(float stick, bool run, float expected) =>
            Assert.AreEqual(expected, _player.SpeedFor(stick, run), 0.001f);

        [Test]
        public void TrailIsLongEnoughAndHasNoLargeGap()
        {
            List<Footprint> prints = TrailBuilder.CreatePrints(_map);
            float length = 0f;
            for (int i = 1; i < prints.Count; i++)
            {
                float gap = Vector3.Distance(prints[i - 1].Position, prints[i].Position);
                Assert.LessOrEqual(gap, 10f, "Gap after print " + i);
                length += gap;
            }
            Assert.GreaterOrEqual(length, 100f);
        }

        [Test]
        public void TrailEndsNearTheHerdAndStartsNearThePlayer()
        {
            List<Footprint> prints = TrailBuilder.CreatePrints(_map);
            Assert.LessOrEqual(Vector3.Distance(prints[prints.Count - 1].Position, _map.GroundPoint(_map.HerdCentre)), 30f);
            Assert.LessOrEqual(Vector3.Distance(prints[0].Position, _map.GroundPoint(_map.PlayerStart)), 20f);
        }

        [Test]
        public void PrintsGetFresherTowardsTheHerd()
        {
            List<Footprint> prints = TrailBuilder.CreatePrints(_map);
            Assert.Greater(prints[0].AgeHours, prints[prints.Count - 1].AgeHours);
        }

        [Test]
        public void ReadingAPrintTwiceCountsOnce()
        {
            var print = new Footprint(Vector3.zero, Vector3.forward, "Chital", 1f);
            int shown = 0, counted = 0;
            print.WasExamined += (p, first) => { shown++; if (first) counted++; };
            for (int i = 0; i < 10; i++) print.Interact();
            Assert.AreEqual(10, shown);
            Assert.AreEqual(1, counted);
        }

        [Test]
        public void WalkingCloserAndThenStandingStillDoesNotScareDeer()
        {
            Awareness deer = Approach(_player.walkSpeed, 22f);
            for (float t = 0f; t < 3f; t += 0.2f) deer.Look(0.2f, 22f, true, 0f);
            Assert.IsFalse(deer.Alarmed, "Level was " + deer.Level);
        }

        [Test]
        public void RunningCloserScaresDeer() => Assert.IsTrue(Approach(_player.runSpeed, 22f).Alarmed);

        [Test]
        public void JoggingCloserAndWaitingScaresDeer()
        {
            Awareness deer = Approach(_player.jogSpeed, 15f);
            Assert.IsTrue(deer.Alarmed, "Level was " + deer.Level);
        }

        [Test]
        public void StandingStillFarAwayNeverScaresDeer()
        {
            var deer = new Awareness(_deer, _player);
            for (float t = 0f; t < 120f; t += 0.2f) deer.Look(0.2f, 40f, true, 0f);
            Assert.AreEqual(0f, deer.Level);
        }

        [Test]
        public void MissionSucceedsAfterWatching()
        {
            var mission = new HerdMission(22f, 3f);
            mission.PrintExamined();
            Assert.AreEqual(MissionStep.FollowTrail, mission.Step);
            mission.Tick(2f, 20f);
            Assert.AreEqual(MissionStep.Observe, mission.Step);
            mission.Tick(1.1f, 20f);
            Assert.AreEqual(MissionStep.Succeeded, mission.Step);
            mission.HerdFled();
            Assert.AreEqual(MissionStep.Succeeded, mission.Step, "A finished mission must not change");
        }

        [Test]
        public void MissionFailsWhenHerdFlees()
        {
            var mission = new HerdMission(22f, 3f);
            mission.HerdFled();
            mission.Tick(10f, 5f);
            Assert.AreEqual(MissionStep.Failed, mission.Step);
        }

        [Test]
        public void LeavingRestartsTheWatchingTime()
        {
            var mission = new HerdMission(22f, 3f);
            mission.Tick(2.9f, 20f);
            mission.Tick(0.1f, 30f);
            mission.Tick(2.9f, 20f);
            Assert.AreEqual(MissionStep.Observe, mission.Step);
        }

        [Test]
        public void HeightMatchesMeshVertices()
        {
            for (int i = 0; i < ForestMap.Vertices - 1; i += 7)
                Assert.AreEqual(_map.VertexHeight(i, i),
                    _map.HeightAt(i * ForestMap.Cell - ForestMap.HalfSize, i * ForestMap.Cell - ForestMap.HalfSize), 0.01f);
        }

        [Test]
        public void TrailIsWalkable()
        {
            foreach (Vector2 p in _map.TrailPath)
                Assert.Less(Vector3.Angle(Vector3.up, _map.NormalAt(p.x, p.y)), 40f, "Too steep at " + p);
        }

        [Test]
        public void RimIsTooSteepToClimb()
        {
            for (float t = -120f; t <= 120f; t += 5f)
            {
                Assert.Greater(Vector3.Angle(Vector3.up, _map.NormalAt(t, 138f)), 45f, "North " + t);
                Assert.Greater(Vector3.Angle(Vector3.up, _map.NormalAt(t, -138f)), 45f, "South " + t);
                Assert.Greater(Vector3.Angle(Vector3.up, _map.NormalAt(138f, t)), 45f, "East " + t);
                Assert.Greater(Vector3.Angle(Vector3.up, _map.NormalAt(-138f, t)), 45f, "West " + t);
            }
        }

        [Test]
        public void BearingUsesNorthAsPositiveZ()
        {
            Assert.AreEqual("north", Bearing.NameOf(Vector3.forward));
            Assert.AreEqual("east", Bearing.NameOf(Vector3.right));
            Assert.AreEqual("south-west", Bearing.NameOf(new Vector3(-1f, 0f, -1f)));
        }

        /// <summary>Walks straight at a deer that sees the player all the way: the hardest case.</summary>
        private Awareness Approach(float speed, float stopAt)
        {
            var deer = new Awareness(_deer, _player);
            float noise = _player.NoiseFor(speed), noiseTimer = 0f;
            for (float d = 60f; d > stopAt; d -= speed * 0.2f)
            {
                deer.Look(0.2f, d, true, speed);
                noiseTimer -= 0.2f;
                if (noiseTimer > 0f) continue;
                noiseTimer = _player.noiseInterval;
                deer.Hear(d, noise);
            }
            return deer;
        }
    }
}
