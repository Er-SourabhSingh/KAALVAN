using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using NUnit.Framework;
using System.Linq;
using Kaalvan.Gameplay.Animals;
using UnityEditor;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>SPEC-22: cartridges, hits and the order of the last hunt.</summary>
    public sealed class HuntTests
    {
        private static BodyPose Standing() => new BodyPose // looks along z
        {
            Head = new Vector3(0f, 0.755f, 0.85f), Neck = new Vector3(0f, 0.79f, 0.62f), Heart = new Vector3(0f, 0.60f, 0.24f), Chest = new Vector3(0f, 0.65f, 0.30f), Hips = new Vector3(0f, 0.69f, -0.48f),
            LeftElbow = new Vector3(-0.13f, 0.46f, 0.22f), RightElbow = new Vector3(0.13f, 0.46f, 0.22f), LeftKnee = new Vector3(-0.14f, 0.45f, -0.32f), RightKnee = new Vector3(0.14f, 0.45f, -0.32f),
            LeftHand = new Vector3(-0.12f, 0.05f, 0.3f), RightHand = new Vector3(0.12f, 0.05f, 0.3f), LeftFoot = new Vector3(-0.115f, 0.05f, -0.57f), RightFoot = new Vector3(0.115f, 0.05f, -0.57f)
        };

        private static Hit From(Vector3 eye, Vector3 at) => HitRules.Judge(eye, at - eye, Standing());

        [Test]
        public void OnlyHeadNeckAndHeartAreDeadly() // R-22.03
        {
            var side = new Vector3(30f, 1f, 0.2f);
            Assert.AreEqual(Hit.Deadly, From(side, Standing().Head));
            Assert.AreEqual(Hit.Deadly, From(side, Standing().Heart));
            Assert.AreEqual(Hit.Deadly, From(side, (Standing().Neck + Standing().Head) / 2f));
            Assert.AreEqual(Hit.Wound, From(side, new Vector3(0f, 0.68f, -0.2f)), "belly");
            Assert.AreEqual(Hit.Wound, From(side, Standing().Hips), "hips");
            Assert.AreEqual(Hit.Wound, From(side, new Vector3(0.12f, 0.2f, 0.27f)), "foreleg");
            Assert.AreEqual(Hit.Miss, From(side, new Vector3(0f, 1.3f, 0f)), "above the back");
            Assert.AreEqual(Hit.Miss, From(side, new Vector3(0f, 0.2f, -0.05f)), "below the belly");
        }

        [Test]
        public void NothingBehindTheShooterIsHit() => Assert.AreEqual(Hit.Miss, HitRules.Judge(new Vector3(30f, 0.6f, 0.24f), Vector3.right, Standing()));

        [Test]
        public void FromTheFrontTheHeartIsBehindTheChest() => Assert.AreEqual(Hit.Deadly, From(new Vector3(0f, 1f, 20f), Standing().Heart));

        [Test]
        public void ThreeCartridgesGiveThreeShots() // R-22.02
        {
            var single = new Magazine(3, 1); // the Martini-Henry (R-29.02)
            Assert.AreEqual(1, single.Loaded);
            Assert.IsTrue(single.Fire());
            Assert.IsFalse(single.Fire(), "a second shot needs loading");
            single.Load();
            Assert.AreEqual(1, single.Loaded);
            Assert.AreEqual(1, single.Pocket);
            Assert.Less(Gunman.Steadiness(false, false, true), Gunman.Steadiness(false, true, false) * 0.5f);
            var m = new Magazine(3);
            Assert.AreEqual(2, m.Loaded);
            Assert.IsTrue(m.Fire());
            Assert.IsTrue(m.Fire());
            Assert.IsFalse(m.Fire(), "the third is still in the pocket");
            m.Load();
            Assert.IsTrue(m.Fire());
            m.Load();
            Assert.IsFalse(m.Fire());
            Assert.AreEqual(0, m.Total);
        }

        private static void Wait(HuntCourse c, HuntFacts f, float seconds) { for (float t = 0f; t < seconds; t += 0.1f) c.Tick(0.1f, f); }

        private static HuntCourse Until(HuntStep step)
        {
            var c = new HuntCourse();
            var f = new HuntFacts { AtCover = true, Crouching = true, TigressArrived = true, Cartridges = 3 };
            for (int i = 0; i < 400 && c.Step != step; i++) c.Tick(0.1f, f);
            Assert.AreEqual(step, c.Step);
            return c;
        }

        [Test]
        public void TheStoryRunsToItsEnd() // R-22.05
        {
            HuntCourse c = Until(HuntStep.SheStops);
            Assert.AreEqual(Hit.Wound, c.Shot(Hit.Deadly, false), "the second shot of the story always lands too far back");
            Wait(c, new HuntFacts { Cartridges = 1 }, 0.2f);
            Assert.AreEqual(HuntStep.SheTurns, c.Step);
            c.Shot(Hit.Deadly, false);
            Assert.AreEqual(HuntStep.EmptyRifle, c.Step);
            Wait(c, new HuntFacts(), HuntCourse.Decides + 0.5f);
            Assert.AreEqual(HuntStep.TheRock, c.Step);
            c.Shot(Hit.Wound, false);
            Assert.AreEqual(HuntStep.TheRock, c.Step, "too far away");
            c.Shot(Hit.Wound, true);
            Assert.AreEqual(HuntStep.Silence, c.Step);
        }

        [Test]
        public void SheWaitsForHimToBeStillInTheGrass()
        {
            var c = new HuntCourse();
            Wait(c, new HuntFacts { AtCover = true }, 20f);
            Assert.AreEqual(HuntStep.Cover, c.Step, "standing upright");
            Wait(c, new HuntFacts { AtCover = true, Crouching = true, PlayerSpeed = 1f }, 20f);
            Assert.AreEqual(HuntStep.Cover, c.Step, "moving");
            Wait(c, new HuntFacts { AtCover = true, Crouching = true }, HuntCourse.WaitInCover + 0.3f);
            Assert.AreEqual(HuntStep.TurnedBack, c.Step);
        }

        [Test]
        public void MovingWithAnEmptyRifleBringsTheCharge()
        {
            HuntCourse c = Until(HuntStep.SheTurns);
            c.Shot(Hit.Deadly, false);
            Wait(c, new HuntFacts { PlayerSpeed = 1.8f }, HuntCourse.Grace + 0.3f);
            Assert.AreEqual(HuntStep.Charge, c.Step);
            c.Retry();
            Assert.AreEqual(HuntStep.Cover, c.Step);
        }

        [Test]
        public void MissingTheLastCartridgeBringsTheCharge()
        {
            HuntCourse c = Until(HuntStep.SheTurns);
            c.Shot(Hit.Miss, false);
            Wait(c, new HuntFacts { Cartridges = 1 }, 0.3f);
            Assert.AreEqual(HuntStep.SheTurns, c.Step, "one left");
            c.Shot(Hit.Wound, false);
            Wait(c, new HuntFacts { Cartridges = 0 }, 0.3f);
            Assert.AreEqual(HuntStep.Charge, c.Step);
        }

        /// <summary>The first version had the heart 40 cm above her back, and the automatic hunt did not notice, because it aimed at the same wrong point.</summary>
        [TestCase("Stand", 0.50f, 0.68f)]
        [TestCase("Walk", 0.50f, 0.68f)]
        [TestCase("Run", 0.42f, 0.70f)]
        [TestCase("Threat", 0.32f, 0.55f)]
        public void HeartLiesInsideTheRealBody(string move, float lowest, float highest) // R-22.03
        {
            const string file = "Assets/_Project/Art/Animals/Tigress/Tigress.fbx";
            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
            GameObject cat = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(file));
            var mesh = new Mesh();
            try
            {
                cat.AddComponent<TigressMoves>();
                var hunted = cat.AddComponent<HuntedTigress>();
                hunted.Initialise(null, null, clips.First(c => c.name == "Stand"));
                clips.First(c => c.name == move).SampleAnimation(cat, 0.1f);
                BodyPose pose = hunted.Pose();
                Assert.That(pose.Heart.y, Is.InRange(lowest, highest), "height of the heart");
                var skin = cat.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.BakeMesh(mesh, true);
                Vector3[] points = mesh.vertices.Select(v => skin.transform.TransformPoint(v)).ToArray();
                foreach (Vector3 p in new[] { pose.Heart, pose.Head })
                {
                    Vector3[] slice = points.Where(v => Mathf.Abs(v.z - p.z) < 0.05f).ToArray();
                    Assert.That(slice.Max(v => v.y), Is.GreaterThan(p.y + 0.04f), "body above the point");
                    Assert.That(slice.Min(v => v.y), Is.LessThan(p.y - 0.04f), "body below the point");
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(cat);
            }
        }

        [Test]
        public void WaterLiesInItsBedAndDoesNotClimb()
        {
            var land = new Land(System.IO.File.ReadAllBytes("Assets/_Project/Data/Land.bytes"));
            int deep = 0, near = 0;
            float highest = 0f;
            for (int i = 1; i < land.Brook.Count; i++)
            {
                Vector3 p = land.Brook[i];
                if (new Vector2(p.x - 100f, p.z + 100f).magnitude > 150f) continue;
                near++;
                if (land.Height(p.x, p.z) < p.y) deep++;
                highest = Mathf.Max(highest, p.y - land.Brook[i - 1].y);
            }
            Assert.That(near, Is.GreaterThan(80));
            Assert.That(deep / (float)near, Is.GreaterThan(0.97f), "share of the stream with water above the bed");
            Assert.That(highest, Is.LessThan(0.001f), "largest step upwards, in metres on 2 m");
        }
    }
}
