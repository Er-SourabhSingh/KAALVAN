using System.Collections.Generic;
using System.Linq;
using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Village;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>SPEC-23: ground, ways, fear and the harvest of the village.</summary>
    public sealed class VillageTests
    {
        private static Land _land;
        private static Land Ground => _land ??= new Land(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Land.bytes").bytes);
        private static float At(float u, float v) { Vector2 w = VillagePlan.World(u, v); return Ground.Height(w.x, w.y); }

        [Test]
        public void LocalAndWorldPlacesAgree()
        {
            Vector2 w = VillagePlan.World(17f, -23f), p = VillagePlan.Local(w.x, w.y);
            Assert.That(p.x, Is.EqualTo(17f).Within(0.01f));
            Assert.That(p.y, Is.EqualTo(-23f).Within(0.01f));
            Assert.That(At(0f, -40f), Is.LessThan(At(0f, 40f) - 8f), "v goes up the slope");
        }

        [Test]
        public void FieldsAndYardsAreLevelAndLieLowerOneByOne() // R-23.01
        {
            for (int k = 0; k < VillagePlan.Fields; k++)
                for (float u = 2f; u <= 36f; u += 2f)
                {
                    float m = VillagePlan.FieldMiddle(k), middle = At(u, m);
                    for (float d = -3.5f; d <= 3.5f; d += 0.5f) Assert.That(At(u, m + d), Is.EqualTo(middle).Within(0.15f), $"field {k} at {u}, {d}");
                    if (k > 0) Assert.That(middle, Is.LessThan(At(u, VillagePlan.FieldMiddle(k - 1)) - 0.4f), $"field {k} at {u}");
                }
            foreach (VillagePlan.Yard y in new[] { VillagePlan.Lower, VillagePlan.Upper })
                for (float u = y.Area.xMin + 0.5f; u < y.Area.xMax; u += 3f)
                    for (float v = y.Area.yMin + 0.5f; v < y.Area.yMax; v += 3f) Assert.That(At(u, v), Is.EqualTo(y.Level).Within(0.01f));
        }

        [Test]
        public void EveryWayStaysInFreePlacesAndHasNoHighStep() // R-23.01, R-23.05
        {
            var goals = new List<Vector2> { VillagePlan.StartPlace, VillagePlan.Hearth, VillagePlan.SpringPlace + new Vector2(0.9f, -1.9f) };
            for (int h = 0; h < VillagePlan.Houses.Length; h++) { goals.Add(VillagePlan.InsideOf(h)); goals.Add(VillagePlan.Doorstep(h)); }
            for (int k = 0; k < VillagePlan.Fields; k++) { goals.Add(new Vector2(4f, VillagePlan.FieldMiddle(k) + 1.5f)); goals.Add(new Vector2(34f, VillagePlan.FieldMiddle(k) - 1.5f)); }
            foreach (Vector2 a in goals)
                foreach (Vector2 b in goals)
                {
                    Vector2 here = a;
                    float before = Floor(a);
                    foreach (Vector2 next in VillagePlan.Way(a, b))
                    {
                        int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(here, next) / 0.25f));
                        for (int i = 1; i <= n; i++)
                        {
                            Vector2 p = Vector2.Lerp(here, next, i / (float)n);
                            Assert.That(VillagePlan.Free(p), Is.True, $"{a} to {b} at {p}");
                            float now = Floor(p);
                            Assert.That(Mathf.Abs(now - before), Is.LessThan(0.35f), $"step on the way {a} to {b} at {p}");
                            before = now;
                        }
                        here = next;
                    }
                    Assert.That(Vector2.Distance(here, b), Is.LessThan(0.01f));
                }
        }

        private static float Floor(Vector2 p) { Vector2 w = VillagePlan.World(p); return VillagePlan.Floor(Ground, w.x, w.y); }

        [Test]
        public void FreePlacesDoNotReachIntoWalls() // R-23.05
        {
            foreach (VillagePlan.Wall w in VillagePlan.Walls())
                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    Vector2 p = Vector2.Lerp(w.From, w.To, t);
                    Assert.That(VillagePlan.Free(p), Is.False, $"wall at {p}");
                }
        }

        [Test]
        public void NothingTallGrowsInYardsAndFields()
        {
            foreach (Vector2 p in new[] { VillagePlan.Hearth, new Vector2(20f, -20f), new Vector2(26f, 32f), new Vector2(0f, -40f) })
            {
                Vector2 w = VillagePlan.World(p);
                Assert.That(Land.Open(w.x, w.y), Is.GreaterThan(0.9f));
            }
            Vector2 forest = VillagePlan.World(0f, -80f);
            Assert.That(Land.Open(forest.x, forest.y), Is.EqualTo(0f));
        }

        [Test]
        public void FearDecidesWhatPeopleDare() // R-23.02
        {
            Daring high = VillageMood.At(90f), middle = VillageMood.At(50f), low = VillageMood.At(10f);
            Assert.That(high.Doors, Is.EqualTo(DoorState.Barred));
            Assert.That(high.OutInGroups || high.WorkWhenGuarded || high.WaterAndFire || high.FreeTalk, Is.False);
            Assert.That(middle.Doors, Is.EqualTo(DoorState.Half));
            Assert.That(middle.OutInGroups && middle.WorkWhenGuarded, Is.True);
            Assert.That(middle.WaterAndFire || middle.FreeTalk, Is.False);
            Assert.That(low.Doors, Is.EqualTo(DoorState.Open));
            Assert.That(low.WaterAndFire && low.FreeTalk, Is.True);
        }

        [Test]
        public void TheMissionBringsTheFearDownButAShotBringsItBack() // R-23.03
        {
            var mood = new VillageMood();
            Assert.That(mood.Now.Doors, Is.EqualTo(DoorState.Barred));
            mood.Feel(MoodCause.FireLit);
            Assert.That(mood.Now.Doors, Is.EqualTo(DoorState.Crack));
            mood.Feel(MoodCause.HeadmanCame);
            Assert.That(mood.Now.WorkWhenGuarded, Is.True);
            float before = mood.Fear;
            mood.Feel(MoodCause.Shot);
            Assert.That(mood.Fear, Is.GreaterThan(before));
            mood.Feel(MoodCause.AllClear);
            for (int i = 0; i < 5; i++) mood.Feel(MoodCause.FieldCut);
            Assert.That(mood.Fear, Is.LessThan(45f));
        }

        private static VillageCourse AtHarvest()
        {
            var c = new VillageCourse();
            c.Heard(true); // too early: nothing happens
            Assert.That(c.HeardHeadman, Is.False);
            c.InTheYard(); c.Lit(); c.PeopleCameOut(); c.Heard(true);
            Assert.That(c.Step, Is.EqualTo(VillageStep.Listening));
            c.Heard(false);
            Assert.That(c.Step, Is.EqualTo(VillageStep.Harvest));
            return c;
        }

        [Test]
        public void TheyCutOnlyWhileHeStandsGuard() // R-23.04
        {
            VillageCourse c = AtHarvest();
            int ran = 0;
            c.LeftAlone += () => ran++;
            Assert.That(c.CutField(), Is.False);
            c.Guard(60f, 80f);
            Assert.That(c.Working, Is.False, "waiting far away does not help");
            for (int i = 0; i < 20; i++) c.Guard(0.1f, 5f);
            Assert.That(c.Working, Is.True);
            for (int i = 0; i < 30; i++) c.Guard(0.1f, 60f);
            Assert.That(c.Working, Is.True, "a short time away is forgiven");
            for (int i = 0; i < 30; i++) c.Guard(0.1f, 60f);
            Assert.That(c.Working, Is.False);
            Assert.That(ran, Is.EqualTo(1));
            Assert.That(c.CutField(), Is.False);
        }

        [Test]
        public void TheAlarmComesOnceAndFiveFieldsEndTheDay()
        {
            VillageCourse c = AtHarvest();
            void Guard() { for (int i = 0; i < 20; i++) c.Guard(0.1f, 5f); }
            for (int k = 1; k <= VillagePlan.Fields; k++)
            {
                Guard();
                Assert.That(c.CutField(), Is.True);
                if (k == VillageCourse.AlarmAfter) { Assert.That(c.Step, Is.EqualTo(VillageStep.Alarm)); Assert.That(c.Working, Is.False); c.LookedAtTheForest(); }
            }
            Assert.That(c.Step, Is.EqualTo(VillageStep.Evening));
            c.SaidGoodbye();
            Assert.That(c.Step, Is.EqualTo(VillageStep.End));
        }

        [Test]
        public void TheVillageHasAllItsShapes()
        {
            var set = AssetDatabase.LoadAssetAtPath<VillageSet>("Assets/_Project/ScriptableObjects/Village.asset");
            Assert.That(set, Is.Not.Null);
            foreach (VillageSet.Thing t in new[] { set.houseA, set.houseB, set.doorLeaf, set.gothLeaf, set.spring, set.straw, set.pot, set.hearth, set.sickle, set.sheaf, set.wheat, set.stubble })
            {
                Assert.That(t.meshes.Length, Is.GreaterThan(0));
                Assert.That(t.materials.Length, Is.EqualTo(t.meshes[0].subMeshCount), t.meshes[0].name);
                Assert.That(t.materials.All(m => m != null), Is.True, t.meshes[0].name);
            }
            Bounds house = set.houseA.meshes[0].bounds;
            Assert.That(house.size.x, Is.InRange(7.3f, 8f), "width");
            Assert.That(house.max.y, Is.InRange(6.5f, 7.1f), "ridge");
            Assert.That(house.max.z, Is.InRange(0.3f, 1.2f), "the front looks along +z");
            Assert.That(set.houseA.meshes[1].triangles.Length, Is.LessThan(set.houseA.meshes[0].triangles.Length / 5));
        }
    }
}
