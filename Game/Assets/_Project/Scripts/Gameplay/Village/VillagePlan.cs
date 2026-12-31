using System;
using System.Collections.Generic;
using Kaalvan.Gameplay.Gorge;
using UnityEngine;

namespace Kaalvan.Gameplay.Village
{
    /// <summary>
    /// The plan of the village (SPEC-23): what is level, where walls, doors, fields and paths are.
    /// Places are given as u, metres along the slope to the east, and v, metres up the slope.
    /// </summary>
    public static class VillagePlan
    {
        public static readonly Vector2Int Middle = new Vector2Int(500, -1300);
        /// <summary>Compass direction down the slope. The houses look this way, to the sun.</summary>
        public const float Down = 168f;
        public const int Fields = 5;
        public const float FieldDeep = 8f, FieldTop = -5f, WheatFrom = 1.5f, WheatTo = 36f, HouseWide = 7.5f, HouseDeep = 6f;
        private const float Reach = 100f;

        private static readonly Vector2 Along = new Vector2(Mathf.Cos((Down - 180f) * Mathf.Deg2Rad), -Mathf.Sin((Down - 180f) * Mathf.Deg2Rad));
        private static readonly Vector2 Up = new Vector2(-Along.y, Along.x);

        public readonly struct Yard
        {
            public readonly Rect Area;
            public readonly float Level;
            public Yard(float u0, float u1, float v0, float v1, float level) { Area = Rect.MinMaxRect(u0, v0, u1, v1); Level = level; }
        }

        public readonly struct House
        {
            public readonly float U, Front, Floor, Height;
            public readonly bool Wide;
            public House(float u, float front, float floor, float height, bool wide) { U = u; Front = front; Floor = floor; Height = height; Wide = wide; }
        }

        public static readonly Yard Lower = new Yard(6f, 50f, -5f, 13f, 95.2f), Upper = new Yard(12f, 42f, 27f, 43f, 101.2f);
        /// <summary>The first five stand in the lower row, from west to east.</summary>
        public static readonly House[] Houses =
        {
            new House(10.5f, 6f, 95.2f, 1f, false), new House(18f, 6f, 95.2f, 1.05f, true), new House(25.5f, 6f, 95.2f, 0.97f, false), new House(33f, 6f, 95.2f, 1.02f, true), new House(40.5f, 6f, 95.2f, 0.98f, false),
            new House(18.5f, 35.5f, 101.2f, 1f, true), new House(26f, 35.5f, 101.2f, 1.04f, false), new House(33.5f, 35.5f, 101.2f, 0.98f, true)
        };
        public static readonly Vector2 Hearth = new Vector2(16f, 0.2f), SpringPlace = new Vector2(-38f, 5f), StrawTree = new Vector2(47f, 1.5f), StartPlace = new Vector2(-62f, 0f), ForestEdge = new Vector2(20f, -50f);

        public static Vector2 World(float u, float v) => new Vector2(Middle.x, Middle.y) + Along * u + Up * v;
        public static Vector2 World(Vector2 p) => World(p.x, p.y);
        public static Vector2 Local(float x, float z)
        {
            var d = new Vector2(x - Middle.x, z - Middle.y);
            return new Vector2(Vector2.Dot(d, Along), Vector2.Dot(d, Up));
        }
        public static Vector2 Local(Vector3 p) => Local(p.x, p.z);
        private static bool Far(float x, float z) => Mathf.Abs(x - Middle.x) > Reach || Mathf.Abs(z - Middle.y) > Reach;
        public static float FieldMiddle(int field) => FieldTop - FieldDeep * (field + 0.5f);
        /// <summary>Which wheat field a place is in, or -1.</summary>
        public static int FieldAt(Vector2 p) => p.x < 0f || p.x > WheatTo || p.y > FieldTop || p.y <= FieldTop - FieldDeep * Fields ? -1 : Mathf.Min(Fields - 1, (int)((FieldTop - p.y) / FieldDeep));

        // ---------------------------------------------------------------- shape of the ground

        /// <summary>Yards and terraces are cut into the slope and filled up below. Elsewhere the ground stays as it is.</summary>
        public static float Shape(Land land, float x, float z, float natural)
        {
            if (Far(x, z)) return natural;
            Vector2 p = Local(x, z);
            p.y -= 0.35f; // the ground drops a little behind the line of the wall, so no bank shows in front of it
            float inside = Inside(p, new Rect(-70f, -52f, 134f, 104f), 8f);
            if (inside <= 0f) return natural;
            float source = land.SourceHeight(x, z), smooth = Mathf.Lerp(natural, source + (natural - source) * 0.25f, inside);
            foreach (Yard y in new[] { Lower, Upper })
            {
                if (y.Area.Contains(p)) return y.Level;
                float gate = y.Area.yMin + (y.Level < 98f ? 5f : 6f); // the way in is a short ramp on the west side
                if (p.x < y.Area.xMin && p.x > y.Area.xMin - 5f && Mathf.Abs(p.y - gate) < 3f)
                {
                    float ramp = Mathf.SmoothStep(0f, 1f, (p.x - y.Area.xMin + 5f) / 5f) * Mathf.InverseLerp(3f, 2f, Mathf.Abs(p.y - gate));
                    return Mathf.Lerp(smooth, y.Level, ramp);
                }
            }
            float level = 0f, weight = 0f;
            if (p.y <= FieldTop && p.y > FieldTop - FieldDeep * Fields)
            {
                float v = FieldMiddle((int)((FieldTop - p.y) / FieldDeep));
                weight = Mathf.Max(Between(p.x, -1f, 57f), Between(p.x, -60f, -7f));
                if (weight > 0f) level = Terrace(land, p.x, v);
            }
            else if (p.y > Lower.Area.yMax && p.y <= Upper.Area.yMin)
            {
                float v = p.y < 20f ? 16.5f : 23.5f;
                weight = Between(p.x, 5f, 52f);
                if (weight > 0f) level = Terrace(land, p.x, v);
            }
            return weight > 0f ? Mathf.Lerp(smooth, level, weight) : smooth;
        }

        private static float Terrace(Land land, float u, float v)
        {
            float sum = 0f;
            for (int i = -1; i <= 1; i++) { Vector2 w = World(u + i * 6f, v); sum += land.SourceHeight(w.x, w.y); }
            return sum / 3f;
        }

        private static float Between(float u, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.Min(u - from, to - u) / 2.5f);

        private static float Inside(Vector2 p, Rect r, float edge) => Mathf.Clamp01(Mathf.Min(Mathf.Min(p.x - r.xMin, r.xMax - p.x), Mathf.Min(p.y - r.yMin, r.yMax - p.y)) / edge);

        /// <summary>No trees and rocks here. 1 inside, 0 in the forest.</summary>
        public static float Open(float x, float z) => Far(x, z) ? 0f : Inside(Local(x, z), new Rect(-66f, -52f, 128f, 104f), 6f);

        /// <summary>What covers the ground: x litter, y grass, z soil, w rock. The last part says how much this answer counts.</summary>
        public static Vector4 Cover(float x, float z, float small, out float counts)
        {
            counts = 0f;
            if (Far(x, z)) return default;
            Vector2 p = Local(x, z);
            counts = Inside(p, new Rect(-66f, -52f, 128f, 104f), 6f);
            if (counts <= 0f) return default;
            float soil = 0f;
            if (Lower.Area.Contains(p) || Upper.Area.Contains(p)) soil = 0.35f;
            else if (FieldAt(p) >= 0) soil = 0.5f;
            else if (p.y > Lower.Area.yMax && p.y < Upper.Area.yMin && p.x > 8f && p.x < 48f) soil = 0.55f; // dug for the summer crop
            float path = 99f;
            foreach (Vector2[] line in Paths)
                for (int i = 0; i + 1 < line.Length; i++) path = Mathf.Min(path, ToLine(p, line[i], line[i + 1]));
            soil = Mathf.Max(soil, 0.8f * Mathf.SmoothStep(1f, 0f, (path + (small - 0.5f) * 0.9f - 0.3f) / 0.7f));
            return new Vector4(0f, 1f - soil, soil, 0f);
        }

        /// <summary>Swept or worked ground, and all that lies about in a forest but not near houses.</summary>
        public static bool Bare(float x, float z, bool grass)
        {
            if (Far(x, z)) return false;
            Vector2 p = Local(x, z);
            if (!grass) return Inside(p, new Rect(-66f, -52f, 128f, 104f), 6f) > 0.5f;
            return Lower.Area.Contains(p) || Upper.Area.Contains(p) || FieldAt(p) >= 0 && p.x > WheatFrom;
        }

        /// <summary>For the map: 0 nothing, 1 path, 2 yard, 3 wheat, 4 house, 5 spring.</summary>
        public static int OnMap(float x, float z)
        {
            if (Far(x, z)) return 0;
            Vector2 p = Local(x, z);
            foreach (House h in Houses) if (Mathf.Abs(p.x - h.U) < HouseWide / 2f - 0.3f && p.y > h.Front && p.y < h.Front + HouseDeep) return 4;
            if (Vector2.Distance(p, SpringPlace) < 2f) return 5;
            if (Lower.Area.Contains(p) || Upper.Area.Contains(p)) return 2;
            foreach (Vector2[] line in Paths)
                for (int i = 0; i + 1 < line.Length; i++) if (ToLine(p, line[i], line[i + 1]) < 0.9f) return 1;
            return FieldAt(p) >= 0 && Mathf.Repeat(FieldTop - p.y, FieldDeep) > 0.8f ? 3 : 0;
        }

        private static readonly Vector2[][] Paths =
        {
            new[] { new Vector2(-90f, -1f), new Vector2(-38f, 1f), new Vector2(-4f, 0f), new Vector2(7f, 0f) }, new[] { new Vector2(-4f, 33f), new Vector2(-4f, -46f) },
            new[] { new Vector2(-4f, 33f), new Vector2(13f, 33f) }, new[] { new Vector2(-38f, 1f), new Vector2(-38f, 4f) }
        };

        private static float ToLine(Vector2 p, Vector2 a, Vector2 b) => Vector2.Distance(p, a + (b - a) * Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude));

        // ---------------------------------------------------------------- walls

        public readonly struct Wall
        {
            public readonly Vector2 From, To;
            public readonly float Parapet;
            public Wall(float u0, float v0, float u1, float v1, float parapet = 0f) { From = new Vector2(u0, v0); To = new Vector2(u1, v1); Parapet = parapet; }
        }

        /// <summary>Dry stone walls between two levels, and the low wall round a yard.</summary>
        public static IEnumerable<Wall> Walls()
        {
            Rect a = Lower.Area, b = Upper.Area;
            yield return new Wall(a.xMin, a.yMin, a.xMax, a.yMin, 0.65f);
            yield return new Wall(a.xMin, a.yMin, a.xMin, -2f, 0.65f);
            yield return new Wall(a.xMin, 2f, a.xMin, a.yMax, 0.5f);
            yield return new Wall(a.xMax, a.yMin, a.xMax, a.yMax, 0.6f);
            yield return new Wall(a.xMin - 1f, a.yMax, a.xMax + 1f, a.yMax);
            yield return new Wall(5.5f, 20f, 51f, 20f);
            yield return new Wall(b.xMin, b.yMin, b.xMax, b.yMin, 0.65f);
            yield return new Wall(b.xMin, b.yMin, b.xMin, 31f, 0.6f);
            yield return new Wall(b.xMin, 35f, b.xMin, b.yMax, 0.5f);
            yield return new Wall(b.xMax, b.yMin, b.xMax, b.yMax, 0.6f);
            yield return new Wall(b.xMin, b.yMax, b.xMax, b.yMax);
            for (int k = 1; k <= Fields; k++) yield return new Wall(0.5f, FieldTop - FieldDeep * k, 56f, FieldTop - FieldDeep * k);
            for (int k = 0; k <= Fields; k++) yield return new Wall(-59f, FieldTop - FieldDeep * k, -8.5f, FieldTop - FieldDeep * k);
            yield return new Wall(0.5f, FieldTop, a.xMin, FieldTop);
            yield return new Wall(a.xMax, FieldTop, 56f, FieldTop);
        }

        // ---------------------------------------------------------------- ways

        private sealed class Place
        {
            public Rect Area;
            public readonly List<(int to, Vector2 near, Vector2 far)> Doors = new List<(int, Vector2, Vector2)>();
        }

        private const int West = 0, Lane = 1, LowerGate = 2, LowerYard = 3, UpperGate = 4, UpperYard = 5, FirstField = 6, FirstHouse = FirstField + Fields, FirstRoom = FirstHouse + 8;
        private static readonly Place[] Places = MakePlaces();

        private static Place[] MakePlaces()
        {
            var all = new Place[FirstRoom + Houses.Length];
            for (int i = 0; i < all.Length; i++) all[i] = new Place();
            void Area(int i, float u0, float v0, float u1, float v1) => all[i].Area = Rect.MinMaxRect(u0, v0, u1, v1);
            void Join(int a, int b, Vector2 near, Vector2 far) { all[a].Doors.Add((b, near, far)); all[b].Doors.Add((a, far, near)); }
            Area(West, -92f, -3.8f, -7f, 4.3f);
            Area(Lane, -7f, -46f, -1f, 36f);
            Area(LowerGate, -1f, -1.6f, 6.6f, 1.6f);
            Area(LowerYard, 6.5f, -4.2f, 49.2f, 4.95f);
            Area(UpperGate, -1f, 31.4f, 12.6f, 34.6f);
            Area(UpperYard, 12.5f, 27.8f, 41.2f, 34.45f);
            Join(West, Lane, new Vector2(-7.5f, 0f), new Vector2(-6f, 0f));
            Join(Lane, LowerGate, new Vector2(-2f, 0f), new Vector2(0f, 0f));
            Join(LowerGate, LowerYard, new Vector2(5.5f, 0f), new Vector2(7.2f, 0f));
            Join(Lane, UpperGate, new Vector2(-2f, 33f), new Vector2(0f, 33f));
            Join(UpperGate, UpperYard, new Vector2(11.5f, 33f), new Vector2(13.2f, 33f));
            for (int k = 0; k < Fields; k++)
            {
                float v = FieldMiddle(k);
                Area(FirstField + k, -1f, v - FieldDeep / 2f + 0.6f, 55f, v + FieldDeep / 2f - 0.6f);
                Join(Lane, FirstField + k, new Vector2(-2f, v), new Vector2(0.3f, v));
            }
            for (int h = 0; h < Houses.Length; h++)
            {
                House house = Houses[h];
                Area(FirstHouse + h, house.U - 0.42f, house.Front - 1.05f, house.U + 0.42f, house.Front + 2.75f);
                Area(FirstRoom + h, house.U - 1.6f, house.Front + 2.7f, house.U + 1.5f, house.Front + 4.6f);
                Join(FirstHouse + h, FirstRoom + h, new Vector2(house.U, house.Front + 2.5f), new Vector2(house.U, house.Front + 3f));
                Join(h < 5 ? LowerYard : UpperYard, FirstHouse + h, new Vector2(house.U, house.Front - 1.6f), new Vector2(house.U, house.Front - 0.7f));
            }
            return all;
        }

        /// <summary>True where people may stand and walk.</summary>
        public static bool Free(Vector2 p) => Array.Exists(Places, a => a.Area.Contains(p));

        private static int PlaceOf(Vector2 p)
        {
            int best = 0;
            float nearest = float.MaxValue;
            for (int i = 0; i < Places.Length; i++)
            {
                Rect r = Places[i].Area;
                float d = Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), Mathf.Max(r.yMin - p.y, p.y - r.yMax), 0f);
                if (d >= nearest) continue;
                nearest = d;
                best = i;
            }
            return best;
        }

        /// <summary>The way between two places through gates and doors, without the first point. Straight inside each area, so nobody goes through a wall.</summary>
        public static List<Vector2> Way(Vector2 from, Vector2 to)
        {
            int start = PlaceOf(from), end = PlaceOf(to);
            var came = new Dictionary<int, (int from, Vector2 near, Vector2 far)> { [start] = (-1, from, from) };
            var next = new Queue<int>();
            next.Enqueue(start);
            while (next.Count > 0 && !came.ContainsKey(end))
            {
                int here = next.Dequeue();
                foreach ((int there, Vector2 near, Vector2 far) in Places[here].Doors)
                {
                    if (came.ContainsKey(there)) continue;
                    came[there] = (here, near, far);
                    next.Enqueue(there);
                }
            }
            var way = new List<Vector2>();
            for (int i = end; i != start; i = came[i].from) { way.Insert(0, came[i].far); way.Insert(0, came[i].near); }
            way.Add(to);
            return way;
        }

        public static Vector2 Doorstep(int house) => new Vector2(Houses[house].U, Houses[house].Front - 1.7f);
        public static Vector2 InsideOf(int house) => new Vector2(Houses[house].U, Houses[house].Front + 1.7f);
        /// <summary>Where people of the house stand or sit in their room.</summary>
        public static Vector2 RoomOf(int house, int who) => new Vector2(Houses[house].U + (who % 2 == 0 ? -1.2f : 1.2f), Houses[house].Front + 3.9f);
        public static bool Indoors(Vector2 p, out int house)
        {
            for (house = 0; house < Houses.Length; house++)
                if (Mathf.Abs(p.x - Houses[house].U) < HouseWide / 2f - 0.4f && p.y > Houses[house].Front + 0.3f && p.y < Houses[house].Front + HouseDeep - 0.4f) return true;
            house = -1;
            return false;
        }
        public static Vector2 BehindDoor(int house) => new Vector2(Houses[house].U + 0.05f, Houses[house].Front + 0.85f);

        /// <summary>Where feet stand: the ground, or the steps and floor of a house.</summary>
        public static float Floor(Land land, float x, float z)
        {
            float ground = land.Height(x, z);
            if (Far(x, z)) return ground;
            Vector2 p = Local(x, z);
            foreach (House h in Houses)
            {
                float side = Mathf.Abs(p.x - h.U), deep = p.y - h.Front;
                if (deep > 0f && deep < HouseDeep && side < HouseWide / 2f) return h.Floor + 0.12f;
                if (side < 1.3f && deep > -0.98f && deep <= 0f) return h.Floor + (side < 1f && deep > -0.62f ? 0.12f : -0.03f);
            }
            return ground;
        }
    }
}
