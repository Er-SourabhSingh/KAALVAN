using System;
using System.Collections.Generic;
using Kaalvan.Data;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Player;
using Kaalvan.Gameplay.World;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Kaalvan.Gameplay.People
{
    public enum PersonMove { Idle, Walk, Run, Talk, Greet, Shout, Drum, Squat, Reap }

    /// <summary>One person: stands, works, walks to a place and turns to somebody. What to do is decided by others.</summary>
    public sealed class Villager : MonoBehaviour
    {
        public static readonly string[] Names = Enum.GetNames(typeof(PersonMove));
        private const float Arrive = 0.35f, FitWithin = 45f;

        private readonly float[] _weights = new float[Names.Length];
        private readonly float[] _times = new float[Names.Length];
        private Land _land;
        private PersonKind _kind;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable[] _players;
        private readonly Queue<Vector2> _way = new Queue<Vector2>();
        private Transform _hips, _hand, _knuckle, _head, _view;
        private Transform[] _legs;
        private SkinnedMeshRenderer _full, _low;
        private Vector3 _goal;
        private PersonMove _then;
        private float _speed, _wanted, _yaw, _wantedYaw, _pace = 1f, _offsetLeft, _offsetRight;
        private bool _alwaysLow;

        public PersonMove Move { get; private set; }
        public bool Arrived { get; private set; } = true;
        public string Kind => _kind.name;
        public Transform Held { get; set; }
        /// <summary>A pot of water, carried on the head.</summary>
        public Transform OnHead { get; set; }
        /// <summary>A small tool in the right hand.</summary>
        public Transform Tool { get; set; }
        /// <summary>What he stands on, when it is not the bare ground.</summary>
        public Func<float, float, float> Floor { get; set; }
        /// <summary>Called once at the end of the way.</summary>
        public Action WhenThere { get; set; }
        /// <summary>Where he may step aside to. Null means everywhere.</summary>
        public Func<Vector3, bool> MayStand { get; set; }
        private float _stuck;

        /// <summary>Speeds the clips were made for; the same numbers are in corbett_moves.py.</summary>
        public float WalkMade => 1.15f;
        public float RunMade => _kind.woman ? 3.4f : 4.2f;

        public static Villager Create(PersonKind kind, Land land, Vector2 place, float yaw, PersonMove move, Transform view, float size = 1f, bool alwaysLow = false)
        {
            GameObject body = Instantiate(kind.model);
            body.name = kind.name;
            body.transform.localScale *= size;
            var v = body.AddComponent<Villager>();
            v.Initialise(kind, land, view, alwaysLow);
            v.PutAt(place, yaw, move);
            return v;
        }

        private void Initialise(PersonKind kind, Land land, Transform view, bool alwaysLow)
        {
            _kind = kind;
            _land = land;
            _view = view;
            _alwaysLow = alwaysLow;
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterials = r.sharedMesh.subMeshCount > 1 ? new[] { kind.body, kind.hair } : new[] { kind.body };
                if (r.name.EndsWith("Low")) _low = r;
                else _full = r;
            }
            ShowDetail(true);
            Animator animator = TryGetComponent(out Animator a) ? a : gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            _graph = PlayableGraph.Create(kind.name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, kind.moves.Length);
            _players = new AnimationClipPlayable[kind.moves.Length];
            for (int i = 0; i < kind.moves.Length; i++)
            {
                _players[i] = AnimationClipPlayable.Create(_graph, kind.moves[i]);
                _players[i].SetSpeed(0d);
                _graph.Connect(_players[i], 0, _mixer, i);
            }
            AnimationPlayableOutput.Create(_graph, kind.name, animator).SetSourcePlayable(_mixer);
            _graph.Play();
            _hips = FourLegs.Bone(transform, "pelvis");
            _hand = FourLegs.Bone(transform, "hand_r");
            _knuckle = FourLegs.Bone(transform, "middle_01_r");
            _head = FourLegs.Bone(transform, "head");
            string[] names = { "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r" };
            _legs = Array.ConvertAll(names, n => FourLegs.Bone(transform, n));
            var solid = gameObject.AddComponent<CapsuleCollider>();
            solid.radius = 0.25f / transform.localScale.y;
            solid.height = 1.65f / transform.localScale.y;
            solid.center = Vector3.up * (0.86f / transform.localScale.y);
            var body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            Obstacles.Movers.Add(transform);
            _pace = UnityEngine.Random.Range(0.9f, 1.1f);
            for (int i = 0; i < _times.Length; i++) _times[i] = UnityEngine.Random.value * kind.moves[i].length; // nobody moves in step with his neighbour
        }

        public void ShowDetail(bool full)
        {
            full &= !_alwaysLow;
            _full.enabled = full || _low == null;
            if (_low != null) _low.enabled = !full;
        }

        public void PutAt(Vector2 place, float yaw, PersonMove move)
        {
            _yaw = _wantedYaw = yaw;
            _way.Clear();
            WhenThere = null;
            Arrived = true;
            _speed = 0f;
            transform.SetPositionAndRotation(new Vector3(place.x, Ground(place.x, place.y), place.y), Quaternion.Euler(0f, yaw, 0f));
            Play(move);
            Array.Clear(_weights, 0, _weights.Length);
            _weights[(int)move] = 1f;
        }

        public void Play(PersonMove move) => Move = move;

        /// <summary>Steps aside for trees, for the player and for each other, but never through a wall.</summary>
        private Vector3 GoRound(Vector3 before, Vector3 here, float dt)
        {
            Vector3 free = Obstacles.OutOfTrees(here, 0.3f);
            // When two block each other for a while, one goes through rather than both standing for ever.
            if (_stuck < 4f) free += Vector3.ClampMagnitude(Obstacles.FromOthers(transform, free, 0.72f), 2.2f * dt);
            if (MayStand != null && !MayStand(free) && MayStand(before)) free = MayStand(here) ? here : before;
            float done = Vector3.Distance(new Vector3(free.x, 0f, free.z), new Vector3(before.x, 0f, before.z));
            _stuck = done < _speed * dt * 0.3f ? _stuck + dt : Mathf.Max(0f, _stuck - dt * 2f);
            return free;
        }

        private float Ground(float x, float z) => Floor != null ? Floor(x, z) : _land.Height(x, z);

        /// <summary>Walks from point to point. Only the last one is a stop.</summary>
        public void Follow(List<Vector2> way, bool run, PersonMove then, Action there = null)
        {
            Go(way[0], run, then);
            for (int i = 1; i < way.Count; i++) _way.Enqueue(way[i]);
            WhenThere = there;
        }

        public void Go(Vector2 place, bool run, PersonMove then)
        {
            _way.Clear();
            WhenThere = null;
            _goal = new Vector3(place.x, 0f, place.y);
            if (MayStand == null) _goal = Obstacles.OutOfTrees(_goal, 0.4f);
            _wanted = (run ? RunMade : WalkMade) * _pace;
            _then = then;
            Arrived = false;
        }

        public void Face(Vector3 point)
        {
            if (Arrived) _wantedYaw = Mathf.Atan2(point.x - transform.position.x, point.z - transform.position.z) * Mathf.Rad2Deg;
        }

        private void Update()
        {
            if (_land == null) return;
            float dt = Time.deltaTime;
            Vector3 here = transform.position;
            if (!Arrived)
            {
                Vector3 gap = _goal - here;
                gap.y = 0f;
                if (_way.Count > 0 && gap.magnitude < Arrive * 1.5f)
                {
                    Vector2 next = _way.Dequeue();
                    _goal = new Vector3(next.x, 0f, next.y);
                }
                else if (gap.magnitude < Arrive)
                {
                    Arrived = true;
                    _speed = 0f;
                    Play(_then);
                    Action there = WhenThere;
                    WhenThere = null;
                    there?.Invoke();
                }
                else
                {
                    _wantedYaw = Mathf.Atan2(gap.x, gap.z) * Mathf.Rad2Deg;
                    _speed = Mathf.MoveTowards(_speed, Mathf.Min(_wanted, _way.Count > 0 ? 1.1f + gap.magnitude * 2f : 0.5f + gap.magnitude * 1.5f), 5f * dt);
                    Play(_speed > 2f ? PersonMove.Run : PersonMove.Walk);
                    Vector3 before = here;
                    here += Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * (_speed * dt);
                    here = GoRound(before, here, dt);
                    here.y = Mathf.MoveTowards(here.y, Ground(here.x, here.z), Mathf.Max(1.2f, _speed) * dt); // up a step in a short time, not at once
                }
            }
            _yaw = Mathf.MoveTowardsAngle(_yaw, _wantedYaw, (Arrived ? 110f : 220f + _speed * 40f) * dt);
            transform.SetPositionAndRotation(here, Quaternion.Euler(0f, _yaw, 0f));

            float sum = 0f;
            for (int i = 0; i < _weights.Length; i++)
            {
                _weights[i] = Mathf.MoveTowards(_weights[i], i == (int)Move ? 1f : 0f, 3.3f * dt);
                sum += _weights[i];
                _times[i] += dt * (i == (int)PersonMove.Walk ? _speed / WalkMade : i == (int)PersonMove.Run ? _speed / RunMade : _pace);
            }
            for (int i = 0; i < _weights.Length; i++)
            {
                _mixer.SetInputWeight(i, _weights[i] / Mathf.Max(sum, 0.001f));
                _players[i].SetTime(Mathf.Repeat(_times[i], _kind.moves[i].length));
            }
        }

        private void LateUpdate()
        {
            if (_land == null) return;
            if (_view == null || (_view.position - transform.position).sqrMagnitude < FitWithin * FitWithin) FitFeet();
            if (OnHead != null) OnHead.SetPositionAndRotation(_head.position + Vector3.up * 0.155f, Quaternion.Euler(0f, _yaw, 0f));
            if (Tool != null)
            {
                Vector3 finger = (_knuckle.position - _hand.position).normalized;
                Tool.SetPositionAndRotation(_hand.position + finger * 0.075f, Quaternion.LookRotation(Vector3.up, finger));
            }
            if (Held == null) return;
            // Carried level in the right hand, at the balance point.
            Vector3 along = (_knuckle.position - _hand.position).normalized;
            Quaternion turn = Quaternion.Euler(6f, _yaw - 3f, 0f);
            Held.SetPositionAndRotation(_hand.position + along * 0.08f - turn * new Vector3(0f, 0f, 0.115f), turn);
        }

        /// <summary>The clips are made for flat ground: the hips sink to the lower foot and the legs bend.</summary>
        private void FitFeet()
        {
            float ease = 1f - Mathf.Exp(-18f * Time.deltaTime), root = transform.position.y;
            Vector3 left = _legs[2].position, right = _legs[5].position;
            Quaternion leftTurn = _legs[2].rotation, rightTurn = _legs[5].rotation;
            _offsetLeft = Mathf.Lerp(_offsetLeft, Mathf.Clamp(Ground(left.x, left.z) - root, -0.4f, 0.4f), ease);
            _offsetRight = Mathf.Lerp(_offsetRight, Mathf.Clamp(Ground(right.x, right.z) - root, -0.4f, 0.4f), ease);
            _hips.position += Vector3.up * Mathf.Min(_offsetLeft, _offsetRight, 0f);
            PersonMoves.Reach(_legs[0], _legs[1], _legs[2], left + Vector3.up * _offsetLeft);
            PersonMoves.Reach(_legs[3], _legs[4], _legs[5], right + Vector3.up * _offsetRight);
            _legs[2].rotation = leftTurn;
            _legs[5].rotation = rightTurn;
        }

        private void OnDestroy()
        {
            Obstacles.Movers.Remove(transform);
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
