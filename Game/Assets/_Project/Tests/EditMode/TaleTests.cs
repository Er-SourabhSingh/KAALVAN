using System;
using System.Linq;
using Kaalvan.App;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Signs;
using NUnit.Framework;

namespace Kaalvan.Tests
{
    public sealed class TaleTests
    {
        [Test]
        public void EveryMissionOfTheStoryCanBeStarted()
        {
            foreach (Missions.Mission m in Missions.All)
            {
                Assert.AreNotEqual(GameMode.Menu, m.Mode, m.Title);
                if (m.Mode == GameMode.Story) Assert.IsNotNull(Tales.Of(m.Number), m.Title);
            }
        }

        [Test]
        public void EveryStepHasATaskAndEverySpeakerIsThere()
        {
            foreach (Tale t in Tales.All)
            {
                Assert.IsNotEmpty(t.Opening);
                Assert.IsNotEmpty(t.Ending);
                Assert.Greater(t.Beats.Length, 2);
                Assert.AreNotEqual(Do.Card, t.Beats[0].What, "the opening is already a card");
                foreach (Beat b in t.Beats)
                {
                    if (b.What == Do.Card) { Assert.AreEqual(1, b.Words.Length); continue; }
                    Assert.IsNotEmpty(b.Task, $"mission {t.Number}");
                    if (b.What == Do.Talk) Assert.IsTrue(b.Who == "Headman" && t.Area == Area.Pali || t.Cast.Any(a => a.Id == b.Who), $"mission {t.Number}: {b.Who}");
                    if (b.What == Do.Look) Assert.AreEqual(1, b.Words.Length);
                    if (b.What == Do.Spot) Assert.AreEqual(2, b.Words.Length);
                    if (b.What == Do.Shoot) Assert.AreEqual(t.Ghooral + 1, b.Words.Length);
                }
                Assert.AreEqual(t.Cast.Length, t.Cast.Select(a => a.Id).Distinct().Count());
            }
        }

        [Test]
        public void TheSignsOfTheStoryLieAtTheirSteps()
        {
            Assert.AreEqual(6, Tales.Of(5).Beats.Count(b => b.Sign != Sign.None));
            Assert.AreEqual(2, Tales.Of(9).Beats.Count(b => b.Sign != Sign.None));
            Assert.AreEqual(4, Tales.Of(10).Beats.Count(b => b.Sign != Sign.None));
            foreach (Tale t in Tales.All)
                foreach (Beat b in t.Beats)
                {
                    if (b.Sign != Sign.None) Assert.AreEqual(Do.Look, b.What);
                    if (b.What == Do.Order) Assert.AreEqual(b.Words.Length, b.Hints.Length);
                }
        }

        [Test]
        public void TheThreeCatsCanBeToldApart()
        {
            Assert.Less(Cat.Leopard.Wide * 1.3f, Cat.Tigress.Wide);
            Assert.Less(Cat.Tigress.Wide * 1.15f, Cat.Tiger.Wide);
            Assert.Less(Cat.Leopard.Step, Cat.Tigress.Step);
            Assert.Less(Cat.Tigress.Step, Cat.Tiger.Step);
        }

        [Test]
        public void SignsArePutInOrderAndAWrongChoiceCostsNothing()
        {
            Beat b = Tales.Of(5).Beats.First(o => o.What == Do.Order);
            var order = new SignOrder(b.Words);
            CollectionAssert.AreEquivalent(Enumerable.Range(0, b.Words.Length), order.Left());
            CollectionAssert.AreNotEqual(Enumerable.Range(0, b.Words.Length), order.Left());
            Assert.IsFalse(order.Choose(3));
            Assert.AreEqual(0, order.Found);
            for (int i = 0; i < b.Words.Length; i++)
            {
                Assert.IsFalse(order.Done);
                Assert.IsTrue(order.Choose(i));
                CollectionAssert.DoesNotContain(order.Left(), i);
            }
            Assert.IsTrue(order.Done);
            Assert.IsFalse(order.Choose(0));
        }

        [Test]
        public void PartsOfAMissionFollowEachOther()
        {
            foreach (Tale t in Tales.All)
            {
                if (t.Part > 0) Assert.IsNotNull(Tales.Of(t.Number, t.Part - 1), $"mission {t.Number}, part {t.Part}");
                Assert.AreEqual(1, Tales.All.Count(o => o.Number == t.Number && o.Part == t.Part), $"mission {t.Number}");
            }
            Assert.IsNotNull(Tales.Of(4, 1));
            Assert.IsNull(Tales.Of(4, 2));
        }

        [Test]
        public void TheValleyIsTwoHundredYardsWideAndInsideTheBuiltLand()
        {
            Assert.AreEqual(183f, UnityEngine.Vector2.Distance(Valley.Pine, Valley.Grass), 3f);
            Assert.AreEqual(0, Valley.Middle.x % 50);
            Assert.AreEqual(0, Valley.Middle.y % 50);
            foreach (UnityEngine.Vector2 p in new[] { Valley.Start, Valley.Pine, Valley.Rest, Valley.Grass })
            {
                Assert.Less(UnityEngine.Mathf.Abs(p.x - Valley.Middle.x), 130f);
                Assert.Less(UnityEngine.Mathf.Abs(p.y - Valley.Middle.y), 130f);
            }
            Assert.IsTrue(Valley.Trodden(Valley.Rest.x, Valley.Rest.y));
        }

        [Test]
        public void ATaleIsContinuedOnlyWhenItIsKnown()
        {
            SaveGame.Folder = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "tales" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(SaveGame.Folder);
            SaveGame.Forget();
            try
            {
                SaveGame.Now.mission = (int)GameMode.Story;
                Assert.IsFalse(SaveGame.CanContinue);
                SaveGame.Now.told = 5;
                SaveGame.Now.step = 3;
                SaveGame.Write();
                SaveGame.Forget();
                Assert.IsTrue(SaveGame.CanContinue);
                Assert.AreEqual(5, Missions.Of(GameMode.Story).Number);
                Assert.AreEqual(3, SaveGame.Now.step);
                SaveGame.Now.mission = (int)GameMode.Roam;
                Assert.IsFalse(SaveGame.CanContinue);
            }
            finally
            {
                System.IO.Directory.Delete(SaveGame.Folder, true);
                SaveGame.Folder = null;
                SaveGame.Forget();
            }
        }
    }
}
