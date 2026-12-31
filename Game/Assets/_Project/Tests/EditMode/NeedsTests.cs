using System;
using System.Linq;
using Kaalvan.App;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>SPEC-27: food, water and talk.</summary>
    public sealed class NeedsTests
    {
        [Test]
        public void FoodAndWaterGoDownWithTimeAndFasterWhenHeRuns() // R-27.01
        {
            var n = new Needs(100f, 100f, 0, 0, 0);
            n.Live(Needs.WaterLasts * 0.5f, false);
            Assert.AreEqual(50f, n.Water, 0.1f);
            Assert.AreEqual(70f, n.Food, 0.1f);
            var runner = new Needs(100f, 100f, 0, 0, 0);
            runner.Live(Needs.WaterLasts * 0.5f, true);
            Assert.Less(runner.Water, n.Water);
            Assert.Less(runner.Food, n.Food);
        }

        [Test]
        public void RawMeatMustBeRoastedFirst() // R-27.02, R-27.03
        {
            var n = new Needs(20f, 50f, 0, 0, 0);
            n.TakeMeat();
            Assert.AreEqual(4, n.Raw);
            Assert.IsFalse(n.EatMeat());
            n.Roast();
            Assert.AreEqual(0, n.Raw);
            Assert.IsTrue(n.EatMeat());
            Assert.AreEqual(3, n.Cooked);
            Assert.AreEqual(55f, n.Food, 0.1f);
        }

        [Test]
        public void EatingNeverMakesHimFaintAndNeverGoesOverFull()
        {
            var n = new Needs(95f, 2f, 0, 1, 1);
            n.EatMeat();
            n.EatBread();
            Assert.AreEqual(100f, n.Food);
            Assert.IsFalse(n.Fainted);
            Assert.IsFalse(n.EatBread(), "the bag is empty");
        }

        [Test]
        public void HungerMakesHimWeakAndAtLastHeFaints() // R-27.07
        {
            var n = new Needs(100f, 100f, 0, 0, 0);
            Assert.AreEqual(0f, n.Weak);
            Assert.IsTrue(n.CanRun);
            for (int i = 0; i < 880; i++) n.Live(1f, false);
            Assert.IsFalse(n.CanRun);
            Assert.Greater(n.Weak, 0.6f);
            for (int i = 0; i < 40; i++) n.Live(1f, false);
            Assert.IsTrue(n.Fainted);
            n.Meal();
            Assert.IsFalse(n.Fainted);
            Assert.AreEqual(0f, n.Weak);
        }

        [Test]
        public void SharedMeatBringsAMeal() // R-27.06
        {
            var n = new Needs(10f, 10f, 1, 3, 0);
            Assert.IsTrue(n.Give());
            Assert.AreEqual(0, n.Raw);
            Assert.AreEqual(2, n.Cooked);
            Assert.AreEqual(60f, n.Food);
            Assert.IsFalse(new Needs(10f, 10f, 1, 0, 0).Give());
        }

        [Test]
        public void EverybodyHasSomethingToSay() // R-27.20
        {
            foreach (Duty d in Enum.GetValues(typeof(Duty)))
            {
                foreach (bool gone in new[] { true, false })
                    foreach (float fear in new[] { 10f, 60f, 90f })
                    {
                        string[] lines = Talk.Lines(d, gone, fear);
                        Assert.Greater(lines.Length, 0, $"{d} {fear}");
                        Assert.IsTrue(lines.All(l => l.Length > 5 && l.Length < 125), $"{d} {fear}: a line fits above a head");
                    }
                foreach (News n in Enum.GetValues(typeof(News))) Assert.AreEqual(n == News.None, Talk.Answer(n, d) == null, $"{d} {n}"); // R-27.23
            }
            foreach (string[] chat in Talk.Chats(true, 10f).Concat(Talk.Chats(false, 60f)).Concat(Talk.Chats(false, 10f))) Assert.GreaterOrEqual(chat.Length, 2);
        }

        [Test]
        public void TheBagIsSaved() // R-27.09
        {
            var d = new SaveData { food = 33f, water = 44f, rawMeat = 1, meat = 2, bread = 3 };
            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            Assert.AreEqual((33f, 44f, 1, 2, 3), (back.food, back.water, back.rawMeat, back.meat, back.bread));
            SaveData old = JsonUtility.FromJson<SaveData>("{\"version\":1,\"roamed\":true}");
            Assert.AreEqual(70f, old.food, "a save from before SPEC-27 does not start with an empty stomach");
        }

        [Test]
        public void EveryIconOfTheLifeInPaliIsThere()
        {
            foreach (string name in new[] { "drink", "meat", "cook", "bag", "deer", "post", "chat" }) Assert.IsNotNull(Resources.Load<Texture2D>("Icons/" + name), name);
        }
    }
}
