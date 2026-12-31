using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Village;
using Kaalvan.Gameplay.World;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>The animals of Pali (SPEC-25). Cattle stand tied in the yards; goats, dog and hens come out of the houses when the people dare to.</summary>
    public sealed class VillageHerd : MonoBehaviour
    {
        private sealed class Animal
        {
            public Beast Body;
            public Vector2 Home;
            public float Range;
            public int House;
            public bool Many; // left out on weak phones
            public bool Out;
        }

        private readonly List<Animal> _all = new List<Animal>();
        private readonly List<Beast> _tied = new List<Beast>();
        private VillageLife _life;
        private Land _land;
        private bool _begun, _low;
        private float _nextOut;

        public IEnumerable<Beast> Everybody { get { foreach (Beast b in _tied) yield return b; foreach (Animal a in _all) if (a.Body.gameObject.activeSelf) yield return a.Body; } }

        public void Initialise(Land land, AnimalSet set, VillageLife life, Transform player, Transform view, Material rope)
        {
            _land = land;
            _life = life;
            float Floor(float x, float z) => VillagePlan.Floor(land, x, z);
            void Tied(string kind, Vector2 at, float turn, float thick)
            {
                AnimalKind k = set.Find(kind);
                Vector2 w = VillagePlan.World(at);
                Beast b = Beast.Create(k, 0, w, VillagePlan.Down + turn, Floor, view, null);
                b.Tied = true;
                b.MakeSolid(thick, 0.75f, 2.0f);
                Vector3 ahead = b.transform.forward, peg = b.transform.position + ahead * 1.9f + b.transform.right * 0.5f; // in front of her
                for (int i = -1; i <= 1; i++) Obstacles.Add(w + new Vector2(ahead.x, ahead.z) * (i * 0.62f), thick + 0.12f);
                b.gameObject.AddComponent<Tether>().Initialise(FourLegs.Bone(b.transform, "neck2"), 0.10f, land.Point(peg.x, peg.z) + Vector3.up * 0.06f, rope);
                _tied.Add(b);
            }
            Tied("Cow", new Vector2(45.0f, 2.9f), 68f, 0.30f);
            Tied("Cow", new Vector2(38.4f, 31.2f), 30f, 0.30f);
            Tied("Buffalo", new Vector2(16.9f, 29.9f), 62f, 0.38f);

            void Free(string kind, int coat, Vector2 home, float range, int house, bool many = false)
            {
                Beast b = Beast.Create(set.Find(kind), coat, VillagePlan.World(home), Random.Range(0f, 360f), Floor, view, player);
                if (!set.Find(kind).bird) b.MakeSolid(0.16f, 0.42f, 0.8f);
                b.gameObject.SetActive(false);
                _all.Add(new Animal { Body = b, Home = home, Range = range, House = house, Many = many });
            }
            Free("Goat", 0, new Vector2(-4f, 22f), 7f, 0);
            Free("Goat", 1, new Vector2(-4f, 14f), 7f, 0);
            Free("Goat", 1, new Vector2(-19f, 0.4f), 8f, 1);
            Free("Goat", 0, new Vector2(-25f, 0f), 8f, 1, true);
            Free("Dog", 0, new Vector2(12.5f, -2f), 5f, 1);
            Free("Hen", 0, new Vector2(27f, 0.5f), 4f, 3);
            Free("Hen", 0, new Vector2(29f, -1.5f), 4f, 3);
            Free("Cock", 0, new Vector2(28f, -0.5f), 4.5f, 3);
            Free("Hen", 0, new Vector2(24f, 30.5f), 3.5f, 6, true);
            Free("Hen", 0, new Vector2(30f, 30.5f), 3.5f, 6, true);
            life.AlsoUses = Uses;
            life.Jumped += () => _begun = false;
        }

        /// <summary>Grass, path and yard, but not the wheat and not the doors.</summary>
        public static bool Pasture(Vector3 p)
        {
            Vector2 at = VillagePlan.Local(p);
            return VillagePlan.Free(at) && VillagePlan.FieldAt(at) < 0 && !(at.x > 6.5f && (at.y > 4.9f && at.y < 15f || at.y > 34.4f));
        }

        public void SetLevel(int level) => _low = level == 0;

        private bool Uses(int house, float near) => _all.Exists(a => a.House == house && a.Body.OnTheWay && a.Body.gameObject.activeSelf
            && Vector2.Distance(VillagePlan.Local(a.Body.transform.position), new Vector2(VillagePlan.Houses[house].U, VillagePlan.Houses[house].Front)) < near);

        private void Update()
        {
            if (_life == null) return;
            bool dare = _life.Mood.Now.OutInGroups;
            if (!_begun)
            {
                _begun = true;
                foreach (Animal a in _all)
                {
                    if (!a.Body.Life.Alive) continue;
                    a.Out = dare && !(_low && a.Many);
                    a.Body.gameObject.SetActive(a.Out);
                    if (a.Out) Settle(a, true);
                }
                return;
            }
            if ((_nextOut -= Time.deltaTime) > 0f) return;
            _nextOut = 0.5f;
            foreach (Animal a in _all)
            {
                if (!a.Body.Life.Alive || a.Body.OnTheWay || a.Out == dare || _low && a.Many) continue;
                a.Out = dare;
                if (dare) LetOut(a);
                else Drive(a);
                _nextOut = 2.2f; // one after the other
                return;
            }
        }

        private void Settle(Animal a, bool place)
        {
            if (place) a.Body.PutAt(VillagePlan.World(a.Home), Random.Range(0f, 360f));
            a.Body.Home = VillagePlan.World(a.Home);
            a.Body.Range = a.Range;
            a.Body.MayStand = Pasture;
        }

        private void LetOut(Animal a)
        {
            a.Body.gameObject.SetActive(true);
            a.Body.MayStand = Way;
            a.Body.PutAt(VillagePlan.World(VillagePlan.InsideOf(a.House)), VillagePlan.Down);
            a.Body.Follow(Way(a.Body, a.Home), false, () => Settle(a, false));
        }

        /// <summary>Shut in again.</summary>
        private void Drive(Animal a)
        {
            a.Body.MayStand = Way;
            a.Body.Follow(Way(a.Body, VillagePlan.InsideOf(a.House)), true, () => a.Body.gameObject.SetActive(false));
        }

        /// <summary>Also doors and rooms.</summary>
        private static bool Way(Vector3 p) => VillagePlan.Free(VillagePlan.Local(p));
        private static List<Vector2> Way(Beast b, Vector2 to) => VillagePlan.Way(VillagePlan.Local(b.transform.position), to).ConvertAll(VillagePlan.World);
    }
}
