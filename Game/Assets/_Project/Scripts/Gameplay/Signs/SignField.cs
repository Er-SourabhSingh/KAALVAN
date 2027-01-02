using System;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.World;
using UnityEngine;
using Cell = Kaalvan.Gameplay.Signs.SignAtlas.Cell;

namespace Kaalvan.Gameplay.Signs
{
    public enum Sign { None, Branch, BloodStone, ClearPrint, Lair, Drag, Cloth, LeopardTracks, OldTigerTracks, Beads, HairOnThorn, Nettles, WetTracks }

    /// <summary>The three cats whose tracks the story compares. Sizes in metres (SPEC-30, section 6).</summary>
    public readonly struct Cat
    {
        public readonly float Wide, Step;
        private Cat(float wide, float step) { Wide = wide; Step = step; }
        public static readonly Cat Leopard = new Cat(0.08f, 0.9f), Tigress = new Cat(0.13f, 1.3f), Tiger = new Cat(0.16f, 1.5f);
    }

    /// <summary>Lays the signs of a told mission on the ground (SPEC-30). Everything is calculated; no body is ever shown.</summary>
    public sealed class SignField : MonoBehaviour
    {
        private static readonly Color Bark = new Color(0.36f, 0.29f, 0.23f), Pale = new Color(0.90f, 0.76f, 0.54f), Green = new Color(0.42f, 0.55f, 0.24f), Grey = new Color(0.46f, 0.44f, 0.41f);

        private Land _land;
        private PlantField _plants;
        private Material _flat, _solid;
        private SignShape _on, _up;
        private System.Random _dice;

        public int Triangles { get; private set; }

        public void Initialise(Land land, PlantField plants, Material flat, Material solid)
        {
            _land = land;
            _plants = plants;
            _flat = new Material(flat);
            _solid = new Material(solid);
            _flat.SetTexture("_BaseMap", SignAtlas.Picture);
            _solid.SetTexture("_BaseMap", SignAtlas.Picture);
        }

        /// <summary>The best place near p: no tree or rock on it, and the ground neither steep nor bent.</summary>
        public Vector2 Bed(Vector2 p)
        {
            Vector2 best = p;
            float least = float.MaxValue;
            for (int ring = 0; ring <= 10; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 12); k++)
                {
                    float far = ring * 0.3f;
                    Vector2 q = p + Turn(Vector2.up, k * 30f) * far;
                    float bad = far * 0.05f + (Obstacles.Within(new Vector3(q.x, 0f, q.y), 1.2f) ? 10f : 0f) + Mathf.Max(0f, 0.9f - _land.Normal(q.x, q.y, 0.7f).y) * 8f;
                    float h = Ground(q.x, q.y);
                    for (int side = 0; side < 4; side++)
                    {
                        Vector2 o = Turn(Vector2.up, side * 45f) * 0.8f;
                        bad += Mathf.Max(0f, Mathf.Abs(Ground(q.x + o.x, q.y + o.y) + Ground(q.x - o.x, q.y - o.y) - 2f * h) - 0.06f) * 4f;
                    }
                    if (bad >= least) continue;
                    least = bad;
                    best = q;
                }
            return best;
        }

        private void OnDestroy() { Destroy(_flat); Destroy(_solid); }

        /// <summary>The ground as it is drawn: straight between points one metre apart. The measured height can differ by centimetres.</summary>
        public float Ground(float x, float z)
        {
            float height = _land.Height(x, z);
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(x, height + 2f, z), Vector3.down, 4f))
                if (h.collider.name.StartsWith("Piece")) return h.point.y;
            return height;
        }

        /// <summary>Where the eye goes when he bends down to a sign: how high, and what it looks at, both above the ground.</summary>
        public static (float eye, float aim) Closer(Sign sign)
        {
            switch (sign)
            {
                case Sign.LeopardTracks: case Sign.Beads: return (0.62f, 0f);
                case Sign.ClearPrint: case Sign.OldTigerTracks: case Sign.WetTracks: case Sign.Cloth: return (0.85f, 0f);
                case Sign.HairOnThorn: return (0.80f, 0.35f);
                default: return (1.15f, 0f);
            }
        }

        private float Range(float a, float b) => a + (b - a) * (float)_dice.NextDouble();
        private static Vector2 Turn(Vector2 v, float degrees) { float a = degrees * Mathf.Deg2Rad; return new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a)); }
        private static Color Faint(float a) => new Color(1f, 1f, 1f, a);

        public void Add(Sign sign, Vector2 at, Vector2 ahead)
        {
            if (sign == Sign.None) return;
            ahead = ahead.sqrMagnitude < 0.01f ? Vector2.up : ahead.normalized;
            _dice = new System.Random((int)sign * 7919);
            Vector3 origin = new Vector3(at.x, Ground(at.x, at.y), at.y);
            _on = new SignShape(origin, Ground);
            _up = new SignShape(origin, Ground);
            float clear = 1.1f;
            switch (sign)
            {
                case Sign.Branch: Branch(at, ahead); break;
                case Sign.BloodStone: BloodStone(at, ahead); break;
                case Sign.ClearPrint: Tracks(at, ahead, Cat.Tigress, 5, Cell.Print, Color.white, 0.55f); clear = 1.7f; break;
                case Sign.Lair: Lair(at, ahead); clear = 1.5f; break;
                case Sign.Drag: Drag(at, ahead); clear = 2.4f; break;
                case Sign.Cloth: Cloth(at, ahead); break;
                case Sign.LeopardTracks: Tracks(at, ahead, Cat.Leopard, 6, Cell.Print, Color.white, 0.85f); clear = 1.5f; break;
                case Sign.OldTigerTracks: Tracks(at, ahead, Cat.Tiger, 4, Cell.OldPrint, Color.white, 0.85f); clear = 1.8f; break;
                case Sign.Beads: Beads(at, ahead); break;
                case Sign.HairOnThorn: Thorn(at, ahead); break;
                case Sign.Nettles: Nettles(at, ahead); clear = 1.3f; break;
                case Sign.WetTracks: Tracks(at, ahead, Cat.Tigress, 5, Cell.Print, new Color(0.6f, 0.6f, 0.65f, 1f), 1f); clear = 1.7f; break;
            }
            _plants.ClearAround(at, clear);
            if (!_on.Empty) { _on.Build(sign + " flat", transform, _flat, true, out int n); Triangles += n; }
            if (!_up.Empty) { _up.Build(sign + " solid", transform, _solid, false, out int n); Triangles += n; }
        }

        /// <summary>A walking cat sets the hind foot into the print of the front foot, so there is one line of prints, left and right.</summary>
        private void Tracks(Vector2 at, Vector2 ahead, Cat cat, int count, Cell cell, Color tint, float others)
        {
            Vector2 side = new Vector2(ahead.y, -ahead.x);
            float pace = cat.Step * 0.5f, all = pace * (count - 1);
            for (float d = -all / 2f; d <= all / 2f + 0.01f; d += 0.7f) _on.Lay(Cell.Earth, at + ahead * d, Turn(ahead, d * 90f), 1.3f, 1.3f, Faint(cell == Cell.OldPrint ? 1f : 0.9f));
            float Side(int i) => (i % 2 == 0 ? -0.45f : 0.45f) * cat.Wide;
            for (int i = 0; i < count; i++)
            {
                bool left = i % 2 == 0, main = i == count / 2;
                Color c = tint;
                if (!main) c.a *= others;
                // The printed part fills three quarters of its picture.
                float wide = cat.Wide / 0.71f;
                _on.Lay(cell, at + ahead * (pace * (i - count / 2)) + side * (Side(i) - Side(count / 2)), Turn(ahead, Range(-7f, 7f)), wide, wide, c, left);
            }
        }

        private void Branch(Vector2 at, Vector2 ahead)
        {
            Vector2 side = new Vector2(ahead.y, -ahead.x), foot = at - ahead * 0.7f, tip = at + ahead * 0.8f;
            Vector3 a = _up.On(foot, 0.10f), b = _up.On(tip, 0.13f), middle = (a + b) / 2f + Vector3.up * 0.05f;
            _up.Twig(a, middle, 0.045f, 0.034f, 8, Bark, Pale);
            _up.Twig(middle, b, 0.034f, 0.014f, 8, Bark, Bark);
            for (int i = 0; i < 4; i++) // splinters at the break
                _up.Twig(a, a - new Vector3(ahead.x, Range(-0.3f, 0.5f), ahead.y) * Range(0.07f, 0.16f) + new Vector3(Range(-0.03f, 0.03f), 0f, Range(-0.03f, 0.03f)), 0.014f, 0.002f, 4, Pale, Pale);
            for (int i = 0; i < 6; i++)
            {
                Vector3 from = Vector3.Lerp(middle, b, Range(0f, 0.95f));
                Vector2 out2 = ahead * Range(0.1f, 0.4f) + side * ((i % 2 == 0 ? 1f : -1f) * Range(0.2f, 0.45f));
                Vector3 to = _up.On(new Vector2(from.x, from.z) + out2, Range(0.05f, 0.2f));
                _up.Twig(from, to, 0.010f, 0.004f, 5, Bark, Bark);
                for (int k = 0; k < 6; k++) Leaf(Vector3.Lerp(from, to, Range(0.3f, 1f)), 0.085f, Green * Range(0.8f, 1.3f));
            }
            for (int i = 0; i < 14; i++) Leaf(_up.On(at + new Vector2(Range(-0.9f, 0.9f), Range(-0.9f, 0.9f)), 0.02f), 0.08f, Green * Range(0.8f, 1.2f), true); // torn off
        }

        private void Leaf(Vector3 foot, float length, Color tint, bool lies = false)
        {
            float turn = Range(0f, Mathf.PI * 2f);
            var along = new Vector3(Mathf.Cos(turn), lies ? 0f : Range(-0.3f, 0.5f), Mathf.Sin(turn));
            tint.a = 1f;
            Vector3 side = Vector3.Cross(Vector3.up + new Vector3(Range(-0.4f, 0.4f), 0f, Range(-0.4f, 0.4f)), along).normalized;
            _up.Leaf(foot, along.normalized * length, side * length * 0.5f, tint);
        }

        private void Stone(Vector2 at, float wide, float high, int seed) => _up.Ball(_up.On(at, high * 0.35f), new Vector3(wide, high, wide * 0.8f), 10, 7, Grey, 0.35f, seed);

        private void BloodStone(Vector2 at, Vector2 ahead)
        {
            Stone(at + ahead * 0.35f, 0.30f, 0.20f, 1);
            Stone(at + Turn(ahead, 130f) * 0.55f, 0.16f, 0.11f, 2);
            var dark = new Color(0.16f, 0.022f, 0.018f);
            // Dried on the stone: a thin dark skin over its near side.
            _up.Ball(_up.On(at + ahead * 0.22f, 0.15f), new Vector3(0.15f, 0.125f, 0.13f), 8, 5, dark, 0.3f, 4);
            _on.Lay(Cell.Earth, at, ahead, 1.2f, 1.2f, Faint(0.8f));
            _on.Lay(Cell.Blood, at - ahead * 0.02f, ahead, 0.30f, 0.30f, Color.white);
            _on.Lay(Cell.Blood, at - ahead * 0.38f + Turn(ahead, 90f) * 0.2f, Turn(ahead, 70f), 0.12f, 0.12f, Color.white);
        }

        private void Lair(Vector2 at, Vector2 ahead)
        {
            _on.Lay(Cell.Pressed, at, ahead, 1.0f, 2.0f, Color.white);
            _on.Lay(Cell.Pressed, at + ahead * 0.5f, Turn(ahead, 50f), 0.7f, 1.0f, Faint(0.7f));
            for (int i = 0; i < 4; i++) Stone(at + Turn(ahead, -70f + i * 42f) * (1.05f + 0.1f * (i % 2)), Range(0.16f, 0.32f), Range(0.14f, 0.24f), 10 + i);
        }

        /// <summary>The mark ends in the middle: there she lifted her load. After it there are only her own prints, and deeper.</summary>
        private void Drag(Vector2 at, Vector2 ahead)
        {
            for (float d = -2f; d < 2.2f; d += 0.7f) _on.Lay(Cell.Earth, at + ahead * d, Turn(ahead, d * 80f), 1.3f, 1.3f, Faint(0.75f));
            _on.Lay(Cell.Drag, at - ahead * 1.1f, ahead, 0.55f, 2.2f, Color.white);
            for (int i = 0; i < 4; i++)
                _on.Lay(Cell.Print, at + ahead * (0.25f + i * 0.6f) + Turn(ahead, 90f) * (i % 2 == 0 ? 0.06f : -0.06f), Turn(ahead, Range(-6f, 6f)), 0.19f, 0.19f, Color.white, i % 2 == 0);
            for (int i = 0; i < 10; i++) Leaf(_up.On(at - ahead * Range(0.2f, 2f) + Turn(ahead, 90f) * (i % 2 == 0 ? 0.36f : -0.36f), 0.02f), 0.07f, Bark * Range(1.4f, 2.4f), true); // swept aside
        }

        private void Cloth(Vector2 at, Vector2 ahead)
        {
            float Folds(float s, float t)
            {
                float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(s, 1f - s), Mathf.Min(t, 1f - t)) * 7f);
                return 0.006f + edge * (0.022f + 0.020f * Mathf.Sin(s * 17f + Mathf.Sin(t * 6f) * 1.6f) + 0.022f * Mathf.PerlinNoise(s * 5f + 3f, t * 5f));
            }
            _up.Sheet(at, Turn(ahead, 25f), 0.52f, 0.40f, 20, Folds, new Color(0.075f, 0.055f, 0.115f));
            _up.Sheet(at + ahead * 0.22f, Turn(ahead, -30f), 0.26f, 0.30f, 12, Folds, new Color(0.085f, 0.06f, 0.125f));
        }

        private void Beads(Vector2 at, Vector2 ahead)
        {
            _on.Lay(Cell.Earth, at, ahead, 1.5f, 1.5f, Faint(0.85f));
            _on.Lay(Cell.Blood, at + Turn(ahead, 120f) * 0.34f, ahead, 0.20f, 0.20f, Color.white);
            _on.Lay(Cell.Blood, at + Turn(ahead, 75f) * 0.5f, Turn(ahead, 50f), 0.09f, 0.09f, Color.white);
            var blue = new Color(0.03f, 0.16f, 0.62f);
            Vector3 last = Vector3.zero;
            for (int i = 0; i < 24; i++) // the string is torn, so the ring stays open
            {
                float a = i * 11.5f;
                Vector3 p = _up.On(at + Turn(ahead, a) * (0.13f + 0.02f * Mathf.Sin(i * 1.3f)), 0.011f);
                _up.Ball(p, Vector3.one * 0.011f, 6, 3, blue * (i % 3 == 0 ? 1.35f : 1f));
                if (i > 0) _up.Twig(last, p, 0.0018f, 0.0018f, 3, Pale, Pale);
                last = p;
            }
            for (int i = 0; i < 9; i++) _up.Ball(_up.On(at + Turn(ahead, 290f + Range(-40f, 40f)) * Range(0.15f, 0.5f), 0.010f), Vector3.one * 0.011f, 6, 3, blue * Range(0.9f, 1.3f));
        }

        private void Thorn(Vector2 at, Vector2 ahead)
        {
            Vector3 foot = _up.On(at + ahead * 0.35f);
            Color black = new Color(0.30f, 0.25f, 0.22f), hair = new Color(0.07f, 0.055f, 0.05f);
            Vector3 catches = foot;
            for (int i = 0; i < 11; i++)
            {
                Vector2 way = Turn(ahead, i * 360f / 11f + Range(-12f, 12f));
                Vector3 elbow = foot + new Vector3(way.x * 0.22f, Range(0.35f, 0.6f), way.y * 0.22f), tip = elbow + new Vector3(way.x * Range(0.15f, 0.4f), Range(0.1f, 0.45f), way.y * Range(0.15f, 0.4f));
                _up.Twig(foot, elbow, 0.014f, 0.009f, 5, black, black);
                _up.Twig(elbow, tip, 0.009f, 0.003f, 5, black, black);
                for (int k = 0; k < 7; k++)
                {
                    Vector3 on = k < 3 ? Vector3.Lerp(foot, elbow, 0.4f + k * 0.2f) : Vector3.Lerp(elbow, tip, (k - 2) * 0.2f);
                    _up.Twig(on, on + new Vector3(Range(-1f, 1f), Range(-0.2f, 0.8f), Range(-1f, 1f)).normalized * 0.05f, 0.003f, 0.0005f, 3, black, black);
                }
                for (int k = 0; k < 4; k++) Leaf(Vector3.Lerp(elbow, tip, Range(0f, 1f)), 0.045f, Green * Range(0.8f, 1.3f));
                if (Vector2.Dot(way, -ahead) > 0.9f) catches = elbow; // on the side of the path
            }
            for (int i = 0; i < 26; i++) // long hair, hanging from one twig and lifted by the thorns
            {
                Vector3 a = catches + new Vector3(Range(-0.05f, 0.05f), Range(-0.01f, 0.03f), Range(-0.05f, 0.05f));
                Vector3 b = a + new Vector3(Range(-0.05f, 0.05f) - ahead.x * 0.05f, Range(-0.2f, -0.1f), Range(-0.05f, 0.05f) - ahead.y * 0.05f), c = b + new Vector3(Range(-0.06f, 0.06f), Range(-0.2f, -0.05f), Range(-0.06f, 0.06f));
                _up.Twig(a, b, 0.0032f, 0.0028f, 3, hair, hair);
                _up.Twig(b, c, 0.0028f, 0.0014f, 3, hair, hair);
            }
            for (int i = 0; i < 5; i++) _on.Lay(Cell.Blood, at - ahead * (0.1f + i * 0.22f) + Turn(ahead, 90f) * Range(-0.15f, 0.15f), Turn(ahead, i * 70f), 0.10f, 0.10f, Color.white);
        }

        private void Nettles(Vector2 at, Vector2 ahead)
        {
            _on.Lay(Cell.Pressed, at, ahead, 1.3f, 2.1f, new Color(0.72f, 0.86f, 0.62f, 0.85f));
            for (int i = 0; i < 34; i++)
            {
                bool stands = i % 3 == 0; // at both sides they still stand
                float across = stands ? (i % 2 == 0 ? 1f : -1f) * Range(0.62f, 0.95f) : Range(-0.5f, 0.5f);
                Vector2 p = at + ahead * Range(-1f, 1f) + Turn(ahead, 90f) * across;
                Vector3 foot = _up.On(p, 0.01f), way = stands ? new Vector3(Range(-0.1f, 0.1f), 1f, Range(-0.1f, 0.1f)) : new Vector3(ahead.x, Range(0.06f, 0.22f), ahead.y);
                Vector3 tip = foot + way.normalized * Range(0.4f, 0.65f);
                Color green = new Color(0.33f, 0.46f, 0.20f) * Range(0.8f, 1.3f);
                _up.Twig(foot, tip, 0.006f, 0.003f, 4, green, green);
                for (int k = 1; k < 8; k++) Leaf(Vector3.Lerp(foot, tip, k / 7f), 0.10f - k * 0.006f, green);
            }
        }
    }
}
