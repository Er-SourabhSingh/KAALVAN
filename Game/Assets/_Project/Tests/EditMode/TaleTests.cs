using System;
using System.Linq;
using Kaalvan.App;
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
                    if (b.What == Do.Shoot) Assert.AreEqual(t.Ghooral + 1, b.Words.Length);
                }
                Assert.AreEqual(t.Cast.Length, t.Cast.Select(a => a.Id).Distinct().Count());
            }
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
