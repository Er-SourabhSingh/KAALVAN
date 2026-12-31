using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.People;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>The people of the last hunt: beaters on the far slope, the Tahsildar with his gun, and the men who come down at the end (SPEC-22).</summary>
    public sealed class HuntPeople : MonoBehaviour
    {
        private const int Beaters = 22, BeatersOnLow = 9;
        private static readonly string[] Men = { "Ganga", "Mohan", "Bir" };

        private readonly List<Villager> _beaters = new List<Villager>();
        private readonly List<Villager> _runners = new List<Villager>();
        private Land _land;
        private PeopleSet _set;
        private Transform _player, _view;
        private float _silentFor = -1f;
        private bool _full = true;

        public Villager Tahsildar { get; private set; }
        public int OnTheRidge => _beaters.Count;
        public Transform Beater(int i) => _beaters[i % _beaters.Count].transform;
        public int CameDown => _runners.Count;

        public void Initialise(Land land, PeopleSet set, Transform player, Transform view, Transform shotgun, Vector2 tahsildar, Vector2 watched)
        {
            _land = land;
            _set = set;
            _player = player;
            _view = view;
            Tahsildar = Villager.Create(set.Find("Tahsildar"), land, tahsildar, Yaw(tahsildar, watched), PersonMove.Idle, view);
            Tahsildar.Held = shotgun;
            var random = new System.Random(298);
            List<Vector2> places = Lookouts(land, watched, Beaters);
            for (int i = 0; i < places.Count; i++)
            {
                PersonMove what = i % 4 == 0 ? PersonMove.Drum : i % 4 == 3 ? PersonMove.Idle : PersonMove.Shout;
                Villager man = Villager.Create(set.Find(Men[i % Men.Length]), land, places[i], Yaw(places[i], watched) + random.Next(-25, 25), what, view, 0.95f + (float)random.NextDouble() * 0.08f, true);
                if (what == PersonMove.Drum) GiveDrum(man);
                _beaters.Add(man);
            }
        }

        private void GiveDrum(Villager man)
        {
            GameObject drum = Instantiate(_set.drum, man.transform, false);
            foreach (MeshRenderer r in drum.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = _set.drumSkin;
        }

        /// <summary>
        /// Places far off on open ground that can be seen from a place, spread over all directions.
        /// Nobody stands where the tigress comes down. What is missing is filled with the skyline in the forest.
        /// </summary>
        public static List<Vector2> Lookouts(Land land, Vector2 from, int count)
        {
            var seen = new List<Vector2>();
            float eye = land.Height(from.x, from.y) + 1.6f;
            Vector2 Highest(float yaw, bool open)
            {
                Vector2 way = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)), best = Vector2.zero;
                float steepest = -9f;
                for (float away = 20f; away <= 190f; away += 2.5f)
                {
                    Vector2 p = from + way * away;
                    float slope = (land.Height(p.x, p.y) + 1f - eye) / away;
                    if (slope <= steepest) continue;
                    steepest = Mathf.Max(steepest, slope - 0.7f / away); // the ground, not his head, hides what is behind
                    if (away > 72f && (!open || Land.Open(p.x, p.y) > 0.5f && FromHerWay(p) > 11f)) best = p;
                }
                return best;
            }
            void Add(Vector2 p, float apart)
            {
                if (p != Vector2.zero && seen.TrueForAll(q => Vector2.Distance(p, q) > apart)) seen.Add(p);
            }
            for (float yaw = -20f; yaw <= 150f; yaw += 0.5f) Add(Highest(yaw, true), 4.5f);
            seen = seen.GetRange(0, Mathf.Min(seen.Count, count));
            for (float yaw = 25f; yaw <= 135f && seen.Count < count; yaw += 4f) Add(Highest(yaw, false), 4.5f);
            return seen;
        }

        /// <summary>Distance to the lines on which she comes down the far slope and, with more room, breaks out.</summary>
        public static float FromHerWay(Vector2 p)
        {
            static float To(Vector2 p, Vector2 a, Vector2 b) => Vector2.Distance(p, a + (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude));
            return Mathf.Min(To(p, new Vector2(196f, -104f), new Vector2(240f, -76f)), To(p, new Vector2(162f, -70f), new Vector2(137f, -124f)) - 12f);
        }

        private static float Yaw(Vector2 from, Vector2 to) => Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;

        public void SetLevel(int level)
        {
            _full = level > 0;
            Tahsildar.ShowDetail(_full);
            foreach (Villager v in _runners) v.ShowDetail(_full);
            for (int i = 0; i < _beaters.Count; i++) _beaters[i].gameObject.SetActive(level > 0 || i * BeatersOnLow / _beaters.Count != (i - 1) * BeatersOnLow / _beaters.Count || i == 0);
        }

        /// <summary>The far beaters are left out: there no bullet reaches a person anyway.</summary>
        public bool InLine(Ray line)
        {
            bool Near(Villager v) => HitRules.Near(line.origin, line.direction, v.transform.position + Vector3.up * 0.3f, v.transform.position + Vector3.up * 1.5f) < 0.6f;
            return Near(Tahsildar) || _runners.Exists(Near);
        }

        public void OnStep(HuntStep step)
        {
            if (step == HuntStep.SheTurns) foreach (Villager b in _beaters) if (b.Move == PersonMove.Shout) b.Play(PersonMove.Idle); // they have seen her break out
            if (step == HuntStep.Silence) _silentFor = 0f;
        }

        /// <summary>He gives his gun away and keeps talking.</summary>
        public void GunTaken()
        {
            Tahsildar.Held = null;
            Tahsildar.Play(PersonMove.Talk);
        }

        public void GunBack(Transform shotgun)
        {
            Tahsildar.Held = shotgun;
            Tahsildar.Play(PersonMove.Idle);
        }

        private void Update()
        {
            if (_player == null) return;
            if (Vector3.Distance(Tahsildar.transform.position, _player.position) < 12f) Tahsildar.Face(_player.position);
            if (_silentFor < 0f) return;
            _silentFor += Time.deltaTime;
            if (_silentFor > 2.5f && _runners.Count == 0) ComeDown();
            foreach (Villager v in _runners) v.Face(_player.position);
        }

        /// <summary>They come from behind him, stop at a respectful distance, and thank him.</summary>
        private void ComeDown()
        {
            Vector2 here = new Vector2(_player.position.x, _player.position.z), home = new Vector2(Tahsildar.transform.position.x, Tahsildar.transform.position.z), back = (home - here).normalized;
            var side = new Vector2(back.y, -back.x);
            string[] who = { "Ganga", "Mohan", "Bir", "Ganga", "Mohan" };
            for (int i = 0; i < who.Length; i++)
            {
                float across = (i - 2) * 1.7f;
                Vector2 from = here + back * (24f + i % 2 * 3f) + side * across * 1.6f, to = here + back * (3.6f + Mathf.Abs(across) * 0.15f + i % 2 * 0.9f) + side * across;
                Villager v = Villager.Create(_set.Find(who[i]), _land, from, Yaw(from, to), PersonMove.Run, _view, 0.96f + i * 0.02f);
                v.ShowDetail(_full);
                v.Go(to, true, i % 3 == 0 ? PersonMove.Greet : i % 3 == 1 ? PersonMove.Shout : PersonMove.Talk);
                _runners.Add(v);
            }
        }
    }
}
