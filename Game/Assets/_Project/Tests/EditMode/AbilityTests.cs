using System.IO;
using Kaalvan.App;
using Kaalvan.Gameplay.Village;
using Kaalvan.Gameplay.World;
using Kaalvan.UI;
using NUnit.Framework;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>SPEC-24: saving, map, obstacles, houses.</summary>
    public sealed class AbilityTests
    {
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "kaalvan-save-test");
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            Directory.CreateDirectory(_folder);
            SaveGame.Folder = _folder;
            SaveGame.Forget();
            Obstacles.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            SaveGame.Folder = null;
            SaveGame.Forget();
            Obstacles.Clear();
            Directory.Delete(_folder, true);
        }

        [Test]
        public void NothingToContinueAtFirst() => Assert.IsFalse(SaveGame.CanContinue);

        [Test]
        public void ASavedMissionIsReadBack()
        {
            SaveGame.Now.mission = (int)GameMode.Village;
            SaveGame.Now.fields = 3;
            SaveGame.Now.fear = 41.5f;
            SaveGame.Write();
            SaveGame.Forget();
            Assert.IsTrue(SaveGame.CanContinue);
            Assert.AreEqual(3, SaveGame.Now.fields);
            Assert.AreEqual(41.5f, SaveGame.Now.fear, 0.001f);
        }

        [Test]
        public void ABrokenFileFallsBackToTheOneBefore()
        {
            SaveGame.Now.mission = (int)GameMode.Hunt;
            SaveGame.Write();
            SaveGame.Write();
            File.WriteAllText(Path.Combine(_folder, "save.json"), "{ half a fi");
            SaveGame.Forget();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Assert.IsTrue(SaveGame.CanContinue);
        }

        [Test]
        public void AFinishedMissionIsClosedAndRemembered()
        {
            SaveGame.Now.mission = (int)GameMode.Hunt;
            SaveGame.Close(11);
            SaveGame.Close(11);
            SaveGame.Forget();
            Assert.IsFalse(SaveGame.CanContinue);
            CollectionAssert.AreEqual(new[] { 11 }, SaveGame.Now.finished);
        }

        [Test]
        public void ThereAreFourteenMissionsInOrder()
        {
            Assert.AreEqual(14, Missions.All.Length);
            for (int i = 0; i < 14; i++) Assert.AreEqual(i, Missions.All[i].Number);
        }

        [Test]
        public void TheVillageGoesOnWhereItStopped()
        {
            var c = new VillageCourse();
            c.Restore(VillageStep.Alarm, 2, true, true);
            Assert.AreEqual(VillageStep.Harvest, c.Step);
            c.Guard(2f, 5f);
            Assert.IsTrue(c.CutField());
            Assert.AreEqual(VillageStep.Harvest, c.Step, "the alarm does not come twice");
            Assert.AreEqual(3, c.FieldsCut);
        }

        [Test]
        public void NobodyStandsInATrunk()
        {
            Obstacles.Add(new Vector2(10f, 10f), 0.4f);
            Vector3 p = Obstacles.OutOfTrees(new Vector3(10.1f, 0f, 10f), 0.3f);
            Assert.GreaterOrEqual(new Vector2(p.x - 10f, p.z - 10f).magnitude, 0.69f);
            Assert.AreEqual(new Vector3(12f, 0f, 10f), Obstacles.OutOfTrees(new Vector3(12f, 0f, 10f), 0.3f));
        }

        [Test]
        public void WalkingStraightAtATreeLeadsRoundIt()
        {
            Obstacles.Add(Vector2.zero, 0.4f);
            var p = new Vector3(0f, 0f, -3f);
            var goal = new Vector3(0f, 0f, 3f);
            for (int i = 0; i < 400 && Vector3.Distance(p, goal) > 0.2f; i++)
            {
                p = Obstacles.OutOfTrees(p + (goal - p).normalized * 0.025f, 0.3f);
                Assert.Greater(p.magnitude, 0.69f);
            }
            Assert.Less(Vector3.Distance(p, goal), 0.25f);
        }

        [Test]
        public void AFarGoalStaysOnTheRimInItsDirection()
        {
            Vector2 far = MapView.OnRim(new Vector2(300f, 0f), 55f), near = MapView.OnRim(new Vector2(0f, 11f), 55f);
            Assert.AreEqual(0.9f, far.x, 0.001f);
            Assert.AreEqual(0.2f, near.y, 0.001f);
        }

        [Test]
        public void EveryRoomCanBeReachedThroughItsDoor()
        {
            for (int h = 0; h < VillagePlan.Houses.Length; h++)
            {
                Vector2 room = VillagePlan.RoomOf(h, 0);
                Assert.IsTrue(VillagePlan.Free(room), $"room of house {h}");
                Assert.IsTrue(VillagePlan.Indoors(room, out int house));
                Assert.AreEqual(h, house);
                Assert.IsTrue(VillagePlan.Way(VillagePlan.Doorstep(h), room).Exists(p => Mathf.Abs(p.x - VillagePlan.Houses[h].U) < 0.1f && p.y > VillagePlan.Houses[h].Front), $"way into house {h}");
            }
            Assert.IsFalse(VillagePlan.Indoors(VillagePlan.Doorstep(0), out _));
        }

        [Test]
        public void EveryButtonHasItsPicture()
        {
            foreach (string name in new[] { "run", "crouch", "jump", "climb", "down", "aim", "fire", "load", "pause", "talk", "light", "door", "store", "lead", "swap", "you", "goal", "north" })
                Assert.IsNotNull(Resources.Load<Texture2D>("Icons/" + name), name);
        }
    }
}
