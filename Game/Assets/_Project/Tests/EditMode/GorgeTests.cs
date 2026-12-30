using System.IO;
using Kaalvan.Gameplay.Gorge;
using NUnit.Framework;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>SPEC-20: the ground must follow the measured land, and its pieces must fit together.</summary>
    public sealed class GorgeTests
    {
        private const int Columns = 201;
        private static byte[] _data;
        private static Land _land;

        [OneTimeSetUp]
        public void Load()
        {
            _data = File.ReadAllBytes("Assets/_Project/Data/Land.bytes");
            _land = new Land(_data);
        }

        /// <summary>Reads the packed measurement itself, so the test does not trust the code it checks.</summary>
        private static float Measured(int column, int row) => System.BitConverter.ToSingle(_data, 24 + (row * Columns + column) * 4);

        /// <summary>1 m everywhere. Only the strip along the stream may differ more: the 25 m data lets its water run uphill (SPEC-20, change of 2026-12-30).</summary>
        private static float Allowed(float x, float z) => _land.DistanceToBrook(x, z, out _) <= 8f ? 4f : 1f;

        [Test]
        public void GroundIsWithinOneMetreOfTheMeasuredLand() // R-20.01
        {
            float west = System.BitConverter.ToSingle(_data, 12), north = System.BitConverter.ToSingle(_data, 16);
            var random = new System.Random(20);
            for (int i = 0; i < 20; i++)
            {
                int column = random.Next(123, 143), row = random.Next(47, 67); // the 500 x 500 m around the gorge
                float x = west + column * 25f, z = north - row * 25f;
                Assert.That(_land.Height(x, z), Is.EqualTo(Measured(column, row)).Within(Allowed(x, z)), $"at {x}, {z}");
            }
        }

        [Test]
        public void SmallShapesNeverMoveTheGroundMoreThanOneMetre()
        {
            for (float x = -240f; x <= 240f; x += 7.3f)
                for (float z = -240f; z <= 240f; z += 7.3f)
                    Assert.That(Mathf.Abs(_land.Height(x, z) - _land.SourceHeight(x, z)), Is.LessThan(Allowed(x, z)));
        }

        [Test]
        public void NeighbourPiecesShareTheSameEdge() // R-20.02
        {
            foreach (int step in GroundBuilder.Steps)
            {
                Vector3[] left = GroundBuilder.PieceMesh(_land, 0f, 0f, step, 0f).vertices;
                Vector3[] right = GroundBuilder.PieceMesh(_land, GroundBuilder.PieceSize, 0f, step, 0f).vertices;
                int w = GroundBuilder.PieceSize / step + 1;
                for (int j = 0; j < w; j++)
                    Assert.That(left[j * w + w - 1].y, Is.EqualTo(right[j * w].y).Within(0.001f));
            }
        }

        [Test]
        public void SkirtIsDeeperThanAnyCrackBetweenLevels() // R-20.02
        {
            int coarse = GroundBuilder.Steps[GroundBuilder.Steps.Length - 1];
            float worst = 0f;
            for (float x = -250f; x <= 250f; x += GroundBuilder.PieceSize)
                for (float z = -250f; z < 250f; z += 1f)
                {
                    float a = Mathf.Floor(z / coarse) * coarse, t = (z - a) / coarse;
                    worst = Mathf.Max(worst, Mathf.Abs(_land.Height(x, z) - Mathf.Lerp(_land.Height(x, a), _land.Height(x, a + coarse), t)));
                }
            Assert.That(worst, Is.LessThan(GroundBuilder.Skirt), $"largest crack {worst:0.00} m");
        }

        [Test]
        public void TrailCanBeWalked()
        {
            for (int i = 3; i < _land.Trail.Count - 3; i++)
            {
                Vector3 a = _land.Trail[i], b = _land.Trail[i + 1];
                float rise = Mathf.Abs(_land.Height(b.x, b.z) - _land.Height(a.x, a.z));
                Assert.That(rise, Is.LessThan(0.6f), $"step {i}");
            }
        }

        [Test]
        public void GroundCoverAlwaysAddsUpToOne()
        {
            for (float x = -200f; x < 200f; x += 13f)
            {
                Vector4 c = GroundCover.At(_land, x, x * 0.7f);
                Assert.That(c.x + c.y + c.z + c.w, Is.EqualTo(1f).Within(0.001f));
            }
        }
    }
}
