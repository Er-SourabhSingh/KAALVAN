using System.Collections.Generic;
using System.Linq;
using Kaalvan.App;
using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.People;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kaalvan.Tests
{
    /// <summary>SPEC-21: the people have real bodies and movements, and stand on the ground.</summary>
    public sealed class PeopleTests
    {
        private static PeopleSet Set => AssetDatabase.LoadAssetAtPath<PeopleSet>("Assets/_Project/ScriptableObjects/People.asset");

        [TestCase("Tahsildar")] [TestCase("Ganga")] [TestCase("Bir")] [TestCase("Mohan")] [TestCase("Basanti")] [TestCase("Hira")] [TestCase("Kishan")] [TestCase("Parvati")]
        public void EveryMovementKeepsThePersonOnTheGround(string kind) // R-21.01
        {
            PersonKind k = Set.Find(kind);
            GameObject body = Object.Instantiate(k.model);
            var mesh = new Mesh();
            try
            {
                SkinnedMeshRenderer skin = body.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => r.name.EndsWith("Low"));
                for (int i = 0; i < k.moves.Length; i++)
                {
                    if ((PersonMove)i == PersonMove.Fall) continue; // looked at below
                    k.moves[i].SampleAnimation(body, k.moves[i].length * 0.3f);
                    skin.BakeMesh(mesh, true);
                    float[] y = mesh.vertices.Select(v => skin.transform.TransformPoint(v).y).ToArray();
                    string what = kind + " " + (PersonMove)i;
                    // The hem of a skirt may lie on the ground and a little in it when she squats.
                    Assert.That(y.Min(), Is.InRange(k.woman && (PersonMove)i == PersonMove.Squat ? -0.16f : -0.12f, (PersonMove)i == PersonMove.Run ? 0.25f : 0.07f), what + ": lowest point");
                    Assert.That(y.Max(), Is.InRange((PersonMove)i == PersonMove.Squat ? 0.75f : (PersonMove)i == PersonMove.Reap ? 0.9f : 1.3f, 2.1f), what + ": highest point");
                }
                AnimationClip fall = k.moves[(int)PersonMove.Fall];
                Assert.IsFalse(fall.isLooping); // the under side of a wide skirt lies in the ground, where nobody sees it
                fall.SampleAnimation(body, fall.length * 0.999f);
                skin.BakeMesh(mesh, true);
                float[] lying = mesh.vertices.Select(v => skin.transform.TransformPoint(v).y).ToArray();
                Assert.That(lying.Min(), Is.InRange(k.woman ? -0.26f : -0.16f, 0.07f), kind + " lies on the ground");
                Assert.Less(lying.Max(), 0.75f, kind + " lies"); // R-25.10
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void BeatersStandApartInSightAndOutOfHerWay()
        {
            var land = new Land(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Land.bytes").bytes);
            List<Vector2> places = HuntPeople.Lookouts(land, LastHunt.Cover, 22);
            Assert.That(places.Count, Is.InRange(18, 22));
            Assert.That(places.Count(p => Land.Open(p.x, p.y) > 0.5f), Is.GreaterThanOrEqualTo(7), "in the open");
            for (int i = 0; i < places.Count; i++)
            {
                Assert.That(Vector2.Distance(places[i], LastHunt.Cover), Is.GreaterThan(70f));
                if (Land.Open(places[i].x, places[i].y) > 0.5f) Assert.That(HuntPeople.FromHerWay(places[i]), Is.GreaterThan(11f));
                for (int j = 0; j < i; j++) Assert.That(Vector2.Distance(places[i], places[j]), Is.GreaterThan(4f));
            }
        }
    }
}
