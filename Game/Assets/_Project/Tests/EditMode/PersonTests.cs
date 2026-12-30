using Kaalvan.Data;
using Kaalvan.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>R-20.05: Corbett's movement.</summary>
    public sealed class PersonTests
    {
        private readonly float[] _weights = new float[GaitBlend.Names.Length];

        [Test]
        public void WeightsAlwaysAddUpToOneAndAreNeverNegative()
        {
            for (float speed = -1f; speed < 9f; speed += 0.13f)
            for (float crouch = 0f; crouch <= 1f; crouch += 0.25f)
            {
                GaitBlend.Weigh(speed, crouch, _weights);
                float sum = 0f;
                foreach (float w in _weights) { Assert.GreaterOrEqual(w, 0f); sum += w; }
                Assert.AreEqual(1f, sum, 0.0001f, $"speed {speed}, crouch {crouch}");
            }
        }

        [TestCase(1.8f, 0f, 1)]
        [TestCase(3.5f, 0f, 2)]
        [TestCase(5.5f, 0f, 3)]
        [TestCase(0.9f, 1f, 5)]
        [TestCase(0f, 0f, 0)]
        [TestCase(0f, 1f, 4)]
        public void AtItsOwnSpeedOnlyOneClipPlays(float speed, float crouch, int clip)
        {
            GaitBlend.Weigh(speed, crouch, _weights);
            Assert.AreEqual(1f, _weights[clip], 0.0001f);
        }

        [Test]
        public void StrideGoesForwardByTheDistanceCovered()
        {
            for (float speed = 0.2f; speed <= 5.5f; speed += 0.1f)
            {
                GaitBlend.Weigh(speed, 0f, _weights);
                float stride = 0f;
                for (int i = 0; i < _weights.Length; i++) stride += _weights[i] * GaitBlend.Strides[i];
                Assert.AreEqual(speed, GaitBlend.StridesPerSecond(speed, _weights) * stride, 0.001f);
            }
            GaitBlend.Weigh(0f, 0f, _weights);
            Assert.AreEqual(0f, GaitBlend.StridesPerSecond(0f, _weights));
        }

        [Test]
        public void ClipSpeedsMatchTheSpeedsOfThePlayer()
        {
            var config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            Assert.AreEqual(config.walkSpeed, GaitBlend.Speeds[1]);
            Assert.AreEqual(config.jogSpeed, GaitBlend.Speeds[2]);
            Assert.AreEqual(config.runSpeed, GaitBlend.Speeds[3]);
            Assert.AreEqual(config.crouchSpeed, GaitBlend.Speeds[5]);
            Assert.AreEqual(config.crouchSpeed, config.SpeedFor(1f, true, true), "crouching wins over running");
            Assert.Less(config.NoiseFor(0.9f, true), config.NoiseFor(0.9f));
            Object.DestroyImmediate(config);
        }

        [Test]
        public void LegReachesItsGoalAndTheKneeStaysInFront([Values(0.5f, 0.7f, 0.85f)] float length)
        {
            var hip = new GameObject("hip").transform;
            var knee = new GameObject("knee").transform;
            var foot = new GameObject("foot").transform;
            knee.SetParent(hip); foot.SetParent(knee);
            hip.position = new Vector3(0f, 1f, 0f); knee.position = new Vector3(0f, 0.57f, 0.05f); foot.position = new Vector3(0f, 0.13f, 0f);
            Vector3 goal = hip.position + new Vector3(0.05f, -1f, 0.2f).normalized * length;
            PersonMoves.Reach(hip, knee, foot, goal);
            Assert.Less(Vector3.Distance(goal, foot.position), 0.002f);
            Vector3 middle = Vector3.Lerp(hip.position, foot.position, 0.5f);
            Assert.Greater(knee.position.z, middle.z, "the knee must not bend backwards");
            Object.DestroyImmediate(hip.gameObject);
        }
    }
}
