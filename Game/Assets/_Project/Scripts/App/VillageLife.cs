using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.People;
using Kaalvan.Gameplay.Village;
using UnityEngine;

namespace Kaalvan.App
{
    /// <summary>The people of the village: who lives where, who works, who hides. The fear decides what they dare (SPEC-21, SPEC-23).</summary>
    public sealed class VillageLife : MonoBehaviour
    {
        /// <summary>Those who are in a talk look at each other, not at the stranger.</summary>
        public HashSet<Villager> Busy { get; } = new HashSet<Villager>();
        public Duty DutyOf(Villager who) => _souls.Find(s => s.Body == who)?.Duty ?? Duty.Reaper;
        public IEnumerable<(Villager, Duty)> OutsideNow { get { foreach (Soul s in _souls) if (!s.Inside && !s.OnTheWay && s.Body.gameObject.activeSelf) yield return (s.Body, s.Duty); } }

        private sealed class Soul
        {
            public Villager Body;
            public Duty Duty;
            public int House, Group;
            public bool Inside = true, OnTheWay;
            public int Peeks; // 0 not seen, 1 behind the door, 2 in the room with the guest
            public float Wait;
            public int Row = -1; // the piece of field he cuts
            public Transform Tool, Pot;
            public System.Action Again; // the last order, for one who is stuck at a corner
        }

        private const float Piece = 2.9f, LooksWithin = 6f;
        private readonly List<Soul> _souls = new List<Soul>();
        private readonly List<int> _pieces = new List<int>();
        private Land _land;
        private VillageBuilder.Result _village;
        private WheatFields _wheat;
        private Transform _player, _view;
        private bool _full = true, _dark;
        private int _field, _sheaves;

        public VillageMood Mood { get; } = new VillageMood();
        public WheatFields Wheat => _wheat;
        public HearthFire Fire => _village.Fire;
        /// <summary>The headman and the woman may come out before the others.</summary>
        public int Called { get; set; }
        /// <summary>The reapers cut this field, when they dare.</summary>
        public bool Reaping { get; private set; }
        public bool FieldDone => Reaping && _pieces.Count == 0 && _souls.TrueForAll(s => s.Row < 0);
        public Villager Headman => Of(Duty.Headman).Body;
        public Villager Witness => Of(Duty.Witness).Body;
        /// <summary>Only in free roaming: the man who sells cartridges.</summary>
        public Villager Storeman => Of(Duty.Store)?.Body;
        /// <summary>Animals go through the house doors as well.</summary>
        public System.Func<int, float, bool> AlsoUses { get; set; }
        public event System.Action Jumped;
        public int Outside => _souls.FindAll(s => !s.Inside).Count;
        public int OutsideOnFoot => _souls.FindAll(s => !s.Inside && s.Body.gameObject.activeSelf).Count;
        public int AtWork => _souls.FindAll(s => s.Row >= 0 && s.Body.Move == PersonMove.Reap).Count;
        public IEnumerable<Villager> Everybody { get { foreach (Soul s in _souls) if (s.Body.gameObject.activeSelf) yield return s.Body; } }

        public static readonly Vector2 StorePlace = VillagePlan.Doorstep(3) + new Vector2(-1.9f, -0.5f);

        private Soul Of(Duty duty) => _souls.Find(s => s.Duty == duty);

        public void Initialise(Land land, PeopleSet people, VillageSet set, VillageBuilder.Result village, WheatFields wheat, Transform player, Transform view, bool store = false)
        {
            _land = land;
            _village = village;
            _wheat = wheat;
            _player = player;
            _view = view;
            void Add(string kind, Duty duty, int house, float size, int group = 0)
            {
                Vector2 at = VillagePlan.World(VillagePlan.InsideOf(house));
                var soul = new Soul { Duty = duty, House = house, Group = group };
                soul.Body = Villager.Create(people.Find(kind), land, at, VillagePlan.Down, PersonMove.Idle, view, size);
                soul.Body.Floor = (x, z) => VillagePlan.Floor(land, x, z);
                soul.Body.MayStand = p => VillagePlan.Free(VillagePlan.Local(p));
                soul.Body.PutAt(at, VillagePlan.Down, PersonMove.Idle);
                Transform Thing(string name, VillageSet.Thing thing)
                {
                    var t = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    t.GetComponent<MeshFilter>().sharedMesh = thing.meshes[0];
                    t.GetComponent<MeshRenderer>().sharedMaterials = thing.materials;
                    t.SetActive(false);
                    return t.transform;
                }
                if (duty == Duty.Reaper || duty == Duty.Witness) soul.Tool = Thing("Sickle", set.sickle);
                if (duty == Duty.Water) soul.Pot = Thing("Water pot", set.pot);
                soul.Body.gameObject.SetActive(false);
                _souls.Add(soul);
            }
            Add("Kishan", Duty.Headman, 1, 1f);
            Add("Basanti", Duty.Witness, 2, 1f, 1);
            Add("Ganga", Duty.Reaper, 0, 1f, 0);
            Add("Hira", Duty.Reaper, 0, 1f, 0);
            Add("Mohan", Duty.Reaper, 3, 1f, 1);
            Add("Ganga", Duty.Reaper, 4, 0.965f, 2);
            Add("Mohan", Duty.Reaper, 5, 1.02f, 2);
            Add("Parvati", Duty.Water, 6, 1f);
            Add("Bir", Duty.OldMan, 5, 0.97f);
            Add("Hira", Duty.Grinder, 7, 1.02f);
            if (store) Add("Tahsildar", Duty.Store, 3, 1f);
            SetDoors();
        }

        public void SetLevel(int level)
        {
            _full = level > 0;
            foreach (Soul s in _souls) s.Body.ShowDetail(_full);
            _wheat.SetLevel(level);
        }

        // ---------------------------------------------------------------- doors

        private bool Uses(int house, float near)
        {
            Vector2 door = VillagePlan.World(VillagePlan.Houses[house].U, VillagePlan.Houses[house].Front);
            foreach (Soul s in _souls)
                if (s.OnTheWay && s.House == house && s.Body.gameObject.activeSelf && Vector2.Distance(Flat(s.Body.transform.position), door) < near) return true;
            return AlsoUses != null && AlsoUses(house, near);
        }

        private DoorState StateOf(int house)
        {
            DoorState s = Mood.Now.Doors;
            if (s == DoorState.Crack && house % 3 == 2) s = DoorState.Barred; // not every house dares at the same time
            if (s == DoorState.Half && house % 4 == 3) s = DoorState.Crack;
            return s;
        }

        private void SetDoors()
        {
            for (int i = 0; i < _village.Doors.Length; i++) _village.Doors[i].Wanted = i == Guest || Uses(i, 3.4f) ? 100f : HouseDoor.Angle(StateOf(i));
        }

        /// <summary>The house whose door is open for the player, or -1.</summary>
        public int Guest { get; private set; } = -1;
        public bool DoorOpen(int house) => _village.Doors[house].Passable;
        public int InTheRoom => _souls.FindAll(s => s.Peeks == 2).Count;

        /// <summary>The house whose closed door he stands at, or -1.</summary>
        public int DoorAt(Vector2 me)
        {
            for (int i = 0; i < VillagePlan.Houses.Length; i++)
                if (i != Guest && Mathf.Abs(me.x - VillagePlan.Houses[i].U) < 1.4f && me.y < VillagePlan.Houses[i].Front && me.y > VillagePlan.Houses[i].Front - 2.4f) return i;
            return -1;
        }

        /// <summary>He asks to come in. Behind a barred door nobody answers.</summary>
        public bool Knock(int house)
        {
            if (StateOf(house) == DoorState.Barred) return false;
            Guest = house;
            return true;
        }

        private void MindTheGuest(Vector2 me)
        {
            if (VillagePlan.Indoors(me, out int house)) Guest = house;
            else if (Guest >= 0 && Vector2.Distance(me, VillagePlan.Doorstep(Guest)) > 4f) Guest = -1;
            if (Guest < 0) { _village.RoomFire.InRoom(null); return; }
            Vector2 at = VillagePlan.World(VillagePlan.Houses[Guest].U + 2.5f, VillagePlan.Houses[Guest].Front + 4.95f);
            _village.RoomFire.InRoom(new Vector3(at.x, VillagePlan.Houses[Guest].Floor + 0.30f, at.y));
        }

        // ---------------------------------------------------------------- orders

        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        private Vector2 Here(Soul s) => VillagePlan.Local(s.Body.transform.position);

        private void Send(Soul s, Vector2 to, bool run, PersonMove then, System.Action there = null)
        {
            if (!s.Body.Alive) return;
            if (!s.Body.gameObject.activeSelf)
            {
                s.Body.gameObject.SetActive(true);
                s.Body.ShowDetail(_full);
                s.Body.PutAt(VillagePlan.World(VillagePlan.InsideOf(s.House)), VillagePlan.Down, PersonMove.Idle);
            }
            s.Inside = false;
            s.Peeks = 0;
            s.OnTheWay = true;
            s.Again = () => { bool inside = s.Inside; Send(s, to, run, then, there); s.Inside = inside; };
            List<Vector2> way = VillagePlan.Way(Here(s), to).ConvertAll(VillagePlan.World);
            float length = 0f;
            for (int i = 1; i < way.Count; i++) length += Vector2.Distance(way[i - 1], way[i]);
            run |= Reaping && length > 10f; // nobody walks slowly over open ground these days
            s.Body.Follow(way, run, then, () => { s.OnTheWay = false; there?.Invoke(); });
        }

        private void Home(Soul s, bool run)
        {
            if (s.Inside || !s.Body.Alive) return;
            if (s.Row >= 0) _pieces.Add(s.Row);
            s.Row = -1;
            Send(s, VillagePlan.InsideOf(s.House), run, PersonMove.Idle, () => s.Body.gameObject.SetActive(false));
            s.Inside = true;
        }

        /// <summary>Everybody runs indoors.</summary>
        public void Flee()
        {
            Reaping = false;
            _pieces.Clear();
            foreach (Soul s in _souls) if (!s.Inside) Home(s, true);
        }

        /// <summary>They stop their work and stand close together.</summary>
        public void Gather(Vector2 place)
        {
            Reaping = false;
            int i = 0;
            foreach (Soul s in _souls)
            {
                if (s.Inside || s.Duty != Duty.Reaper && s.Duty != Duty.Witness) continue;
                if (s.Row >= 0) { _pieces.Add(s.Row); s.Row = -1; }
                float a = i++ * 1.05f;
                Send(s, place + new Vector2(Mathf.Cos(a) * 1.25f, Mathf.Sin(a) * 1.0f), true, PersonMove.Idle);
            }
        }

        /// <summary>Starts a field, or goes on with a field that was left.</summary>
        public void Reap(int field)
        {
            if (field != _field || _pieces.Count == 0)
            {
                _field = field;
                _pieces.Clear();
                for (int i = 0; i < 24; i++) _pieces.Add(i);
                for (int i = 0; i < 24; i++) if (_wheat.Standing(field) <= 0.99f && !StillStands(i)) _pieces.Remove(i);
            }
            Reaping = true;
        }

        public void StopReaping()
        {
            Reaping = false;
            foreach (Soul s in _souls)
                if (s.Duty == Duty.Reaper || s.Duty == Duty.Witness) Home(s, true);
        }

        /// <summary>A field is cut in 24 pieces: 12 along it, 2 deep.</summary>
        private Vector2 PieceAt(int i) => new Vector2(VillagePlan.WheatFrom + (i / 2 + 0.5f) * Piece, VillagePlan.FieldMiddle(_field) + (i % 2 == 0 ? 1.5f : -1.5f));
        private bool StillStands(int i) => _wheat.StandsNear(PieceAt(i), Piece / 2f);

        private void NextPiece(Soul s)
        {
            // Each group begins in its own third of the field and works to the east.
            int best = -1, start = s.Group * 8;
            float least = 99f;
            foreach (int i in _pieces)
            {
                float d = (i - start + 24) % 24;
                if (d >= least) continue;
                least = d;
                best = i;
            }
            if (best < 0) return;
            _pieces.Remove(best);
            s.Row = best;
            Vector2 at = PieceAt(best);
            Send(s, at + new Vector2(-0.95f, 0f), false, PersonMove.Reap, () => { s.Wait = 0f; s.Body.Face(World3(at)); });
        }

        private Vector3 World3(Vector2 p) { Vector2 w = VillagePlan.World(p); return new Vector3(w.x, 0f, w.y); }

        /// <summary>For pictures: everybody at once where the fear puts them.</summary>
        public void Jump(float fear)
        {
            Mood.Set(fear);
            foreach (Soul s in _souls) { s.Body.gameObject.SetActive(false); s.Inside = true; s.Row = -1; s.OnTheWay = false; s.Peeks = 0; s.Wait = 0f; }
            Jumped?.Invoke();
        }

        // ---------------------------------------------------------------- every frame

        private void Update()
        {
            if (_player == null) return;
            Daring now = Mood.Now;
            Vector2 me = VillagePlan.Local(_player.position);
            MindTheGuest(me);
            SetDoors();
            foreach (Soul s in _souls)
            {
                if (!s.Body.Alive)
                {
                    if (s.Row >= 0) { _pieces.Add(s.Row); s.Row = -1; }
                    s.OnTheWay = false;
                    continue;
                }
                if (s.Tool != null) { s.Tool.gameObject.SetActive(!s.Inside && s.Duty != Duty.Witness | s.Row >= 0); s.Body.Tool = s.Tool; }
                if (s.OnTheWay) { if (s.Body.Stuck > 5f) s.Again(); continue; }
                switch (s.Duty)
                {
                    case Duty.Headman:
                        if ((Called > 0 || now.OutInGroups) && s.Inside) Send(s, VillagePlan.Hearth + new Vector2(1.9f, 0.9f), false, PersonMove.Idle);
                        else if (!s.Inside && Called == 0 && !now.OutInGroups) Home(s, true);
                        break;
                    case Duty.Witness:
                        if (Reaping && now.WorkWhenGuarded) Work(s);
                        else if ((Called > 1 || now.OutInGroups) && s.Inside) Send(s, VillagePlan.Doorstep(s.House) + new Vector2(-0.8f, -1.2f), false, PersonMove.Idle);
                        else if (!s.Inside && Called < 2 && !now.OutInGroups) Home(s, true);
                        break;
                    case Duty.Reaper:
                        if (Reaping && now.WorkWhenGuarded) Work(s);
                        else if (now.WaterAndFire && s.Inside) Send(s, VillagePlan.Doorstep(s.House) + new Vector2(s.Group - 1f + (s.Body.Kind == "Hira" ? 1.3f : 0f), -1.4f - s.Group * 0.7f), false, s.Group == 1 ? PersonMove.Talk : PersonMove.Idle);
                        break;
                    case Duty.Store:
                        if (now.WaterAndFire && s.Inside) Send(s, StorePlace, false, PersonMove.Idle);
                        else if (!now.WaterAndFire) Home(s, true);
                        break;
                    case Duty.Water: Water(s, now.WaterAndFire); break;
                    case Duty.OldMan:
                        if (now.WaterAndFire && s.Inside) Send(s, VillagePlan.Hearth + new Vector2(-1.15f, 0.35f), false, PersonMove.Squat, () => s.Body.Face(World3(VillagePlan.Hearth)));
                        else if (!now.WaterAndFire) Home(s, true);
                        break;
                    case Duty.Grinder:
                        if (now.WaterAndFire && s.Inside) Send(s, VillagePlan.Doorstep(s.House) + new Vector2(1.7f, -0.3f), false, PersonMove.Squat);
                        else if (!now.WaterAndFire) Home(s, true);
                        break;
                }
                Peek(s, now, me);
                // Whoever does nothing else looks at the stranger.
                if (!Busy.Contains(s.Body) && !s.OnTheWay && s.Row < 0 && !s.Inside && (s.Body.Move == PersonMove.Idle || s.Body.Move == PersonMove.Talk || s.Body.Move == PersonMove.Greet) && Vector2.Distance(Here(s), me) < LooksWithin) s.Body.Face(_player.position);
            }
        }

        /// <summary>A face behind the open door of a frightened house.</summary>
        private void Peek(Soul s, Daring now, Vector2 me)
        {
            if (!s.Inside) return;
            bool first = _souls.Find(o => o.House == s.House && o.Inside) == s;
            int peeks = s.House == Guest ? 2 : first && now.Doors != DoorState.Barred && !(now.Doors == DoorState.Crack && s.House % 3 == 2) && Vector2.Distance(me, VillagePlan.Doorstep(s.House)) < 26f ? 1 : 0;
            if (peeks == s.Peeks) return;
            int before = s.Peeks;
            s.Peeks = peeks;
            s.Body.gameObject.SetActive(peeks > 0);
            if (peeks == 0) return;
            s.Body.ShowDetail(_full);
            if (peeks == 2)
            {
                // The family steps back into the room and makes way.
                int who = _souls.FindAll(o => o.House == s.House && o.Inside).IndexOf(s);
                Vector2 room = VillagePlan.World(VillagePlan.RoomOf(s.House, who));
                if (before == 1) s.Body.Follow(new List<Vector2> { room }, false, PersonMove.Idle);
                else s.Body.PutAt(room, VillagePlan.Down + (who % 2 == 0 ? 25f : -25f), who % 2 == 0 ? PersonMove.Idle : PersonMove.Squat);
                return;
            }
            s.Body.PutAt(VillagePlan.World(VillagePlan.BehindDoor(s.House)), VillagePlan.Down, PersonMove.Idle);
        }

        private void Work(Soul s)
        {
            if (s.Row < 0) { NextPiece(s); return; }
            s.Wait += Time.deltaTime;
            Vector2 at = PieceAt(s.Row);
            _wheat.Cut(at, Piece / 2f + 0.1f, Mathf.Clamp01(s.Wait / 4.2f));
            if (s.Wait < 4.4f) return;
            if (_sheaves++ % 2 == 0) _wheat.LaySheaf(at + new Vector2(0.2f, 0.4f), _sheaves * 67f);
            s.Row = -1;
        }

        private void Water(Soul s, bool dares)
        {
            if (!dares) { if (!s.Inside) { s.Body.OnHead = null; s.Pot.gameObject.SetActive(false); Home(s, true); } return; }
            if (s.Inside)
            {
                s.Pot.gameObject.SetActive(true);
                s.Body.OnHead = s.Pot;
                Send(s, VillagePlan.SpringPlace + new Vector2(0.9f, -1.9f), false, PersonMove.Squat, () => { s.Wait = 7f; s.Body.Face(World3(VillagePlan.SpringPlace)); });
                return;
            }
            s.Wait -= Time.deltaTime;
            if (s.Wait > 0f) return;
            Send(s, VillagePlan.InsideOf(s.House), false, PersonMove.Idle, () => { s.Body.gameObject.SetActive(false); s.Pot.gameObject.SetActive(false); s.Body.OnHead = null; });
            s.Inside = true;
        }
    }
}
