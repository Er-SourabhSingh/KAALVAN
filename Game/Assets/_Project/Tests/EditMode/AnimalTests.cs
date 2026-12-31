using System.Linq;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.Village;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using BodyPart = Kaalvan.Gameplay.Hunt.BodyPart;

namespace Kaalvan.Tests
{
    /// <summary>SPEC-25: the village animals and what a bullet does.</summary>
    public sealed class AnimalTests
    {
        private static AnimalSet Set => AssetDatabase.LoadAssetAtPath<AnimalSet>("Assets/_Project/ScriptableObjects/Animals.asset");

        [TestCase(BodyPart.Head, false, false, Effect.Falls)]
        [TestCase(BodyPart.Heart, false, false, Effect.FallsSoon)]
        [TestCase(BodyPart.Trunk, false, false, Effect.Wounded)]
        [TestCase(BodyPart.Limb, false, false, Effect.Wounded)]
        [TestCase(BodyPart.Limb, false, true, Effect.Falls)]
        [TestCase(BodyPart.Trunk, true, false, Effect.Falls)]
        [TestCase(BodyPart.Limb, true, false, Effect.Wounded)]
        [TestCase(BodyPart.None, true, false, Effect.None)]
        public void ABulletDoesWhatTheTableSays(BodyPart part, bool person, bool small, Effect wanted) => Assert.AreEqual(wanted, Targets.Rule(part, person, small, false));

        [Test]
        public void ASecondHitAlwaysKills()
        {
            foreach (bool person in new[] { true, false })
                for (BodyPart p = BodyPart.Limb; p <= BodyPart.Head; p++) Assert.AreEqual(Effect.Falls, Targets.Rule(p, person, false, true));
        }

        [TestCase("Cow", 1.15f, 1.75f)]
        [TestCase("Buffalo", 1.2f, 1.9f)]
        [TestCase("Goat", 0.6f, 1.2f)]
        [TestCase("Ghooral", 0.6f, 1.15f)]
        [TestCase("Dog", 0.5f, 1.05f)]
        [TestCase("Hen", 0.25f, 0.55f)]
        [TestCase("Cock", 0.28f, 0.65f)]
        public void EveryAnimalIsLifeSizeMovesAndLiesWhenItIsDead(string kind, float least, float most)
        {
            AnimalKind k = Set.Find(kind);
            Assert.IsNotNull(k, kind);
            Assert.AreEqual(Beast.Names.Length, k.moves.Length);
            Assert.Greater(k.coats.Length, 0);
            if (kind != "Ghooral") Assert.Greater(k.calls.Length, 1, "voices");
            GameObject body = Object.Instantiate(k.model);
            try
            {
                body.transform.localScale *= k.size;
                float Height(BeastMove move, float part)
                {
                    AnimationClip clip = k.moves[(int)move];
                    clip.SampleAnimation(body, clip.length * part);
                    SkinnedMeshRenderer full = body.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => !r.name.EndsWith("Low"));
                    var mesh = new Mesh();
                    full.BakeMesh(mesh, true);
                    float[] y = mesh.vertices.Select(v => full.transform.TransformPoint(v).y).ToArray();
                    Object.DestroyImmediate(mesh);
                    Assert.Greater(y.Min(), -0.09f * k.size, $"{move} stays above the ground");
                    return y.Max();
                }
                float stands = Height(BeastMove.Stand, 0f), lies = Height(BeastMove.Fall, 0.999f);
                Assert.That(stands, Is.InRange(least, most));
                Assert.Less(lies, stands * 0.75f, "it lies on the ground");
                foreach (BeastMove m in new[] { BeastMove.Eat, BeastMove.Walk, BeastMove.Run }) Height(m, 0.4f);
                foreach (BeastMove m in new[] { BeastMove.Stand, BeastMove.Eat, BeastMove.Walk, BeastMove.Run }) Assert.IsTrue(k.moves[(int)m].isLooping, m.ToString());
                Assert.IsFalse(k.moves[(int)BeastMove.Fall].isLooping);
            }
            finally { Object.DestroyImmediate(body); }
        }

        [Test]
        public void ABulletThroughTheHeartOfEveryAnimalIsJudgedAsHeart()
        {
            foreach (AnimalKind k in Set.kinds)
            {
                GameObject body = Object.Instantiate(k.model);
                try
                {
                    body.transform.localScale *= k.size;
                    k.moves[0].SampleAnimation(body, 0f);
                    BodyPose p = (k.bird ? BodyMarks.Bird(body.transform) : BodyMarks.FourLegged(body.transform)).Pose();
                    Vector3 side = body.transform.right;
                    Assert.AreEqual(BodyPart.Heart, HitRules.Part(p.Heart + side * 20f, -side, p, k.thick), k.name);
                    Assert.AreEqual(BodyPart.Head, HitRules.Part(p.Head + side * 20f, -side, p, k.thick), k.name);
                    Assert.AreEqual(BodyPart.None, HitRules.Part(p.Heart + side * 20f + Vector3.up * k.size, -side, p, k.thick), k.name);
                }
                finally { Object.DestroyImmediate(body); }
            }
        }
    }

    /// <summary>SPEC-26: money comes only from work.</summary>
    public sealed class PurseTests
    {
        [Test]
        public void WorkBringsMoneyAndMoneyBuysCartridges()
        {
            var p = new Purse();
            Assert.AreEqual(Purse.FirstAnnas, p.Annas);
            Assert.IsTrue(p.Buy(Ware.RifleCartridges));
            Assert.IsTrue(p.Buy(Ware.RifleCartridges));
            Assert.AreEqual(0, p.Annas);
            Assert.IsFalse(p.Buy(Ware.RifleCartridges), "the purse is empty");
            foreach (Work w in new[] { Work.GuardField, Work.LostGoat, Work.CarryPost }) p.Finish(w);
            Assert.AreEqual(19, p.Annas);
        }

        [Test]
        public void ShotgunCartridgesNeedTheShotgunAndItIsBoughtOnce()
        {
            var p = new Purse(80, false);
            Assert.IsFalse(p.Buy(Ware.ShotgunCartridges));
            Assert.IsTrue(p.Buy(Ware.Shotgun));
            Assert.IsFalse(p.CanBuy(Ware.Shotgun));
            Assert.IsTrue(p.Buy(Ware.ShotgunCartridges));
            Assert.AreEqual(80 - 32 - 4, p.Annas);
        }

        [Test]
        public void KillingNeverBringsMoney()
        {
            foreach (string kind in new[] { "Cow", "Buffalo", "Goat", "Dog", "Hen", "Cock", "Kakar", "Ghooral", "Tigress" })
            {
                var p = new Purse(200, true);
                p.PayFor(kind);
                Assert.LessOrEqual(p.Annas, 200, kind);
            }
            var poor = new Purse(3, false);
            Assert.AreEqual(3, poor.PayFor("Cow"), "he pays what he has");
            Assert.AreEqual(0, poor.Annas);
        }

        [Test]
        public void NobodyDealsWithAManWhoShotAPerson()
        {
            var p = new Purse(80, false);
            p.ShotAPerson();
            p.Finish(Work.GuardField);
            Assert.AreEqual(80, p.Annas);
            Assert.IsFalse(p.Buy(Ware.RifleCartridges));
        }

        [TestCase(0, "0 annas")]
        [TestCase(1, "1 anna")]
        [TestCase(16, "1 rupee")]
        [TestCase(37, "2 rupees 5 annas")]
        public void MoneyIsReadInRupeesAndAnnas(int annas, string words) => Assert.AreEqual(words, Purse.Words(annas));
    }
}
