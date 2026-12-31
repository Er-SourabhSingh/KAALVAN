using System;
using System.Collections.Generic;
using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.Hunt;
using Kaalvan.Gameplay.World;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Random = UnityEngine.Random;

namespace Kaalvan.Gameplay.Animals
{
    public enum BeastMove { Stand, Eat, Walk, Run, Fall }

    /// <summary>
    /// One tame animal: eats, looks about, wanders near its place, runs from shots and from whoever runs at it, follows a person, and dies when it is shot (SPEC-25).
    /// Where it may go and what the ground is, is given from outside.
    /// </summary>
    public sealed class Beast : MonoBehaviour
    {
        public static readonly string[] Names = Enum.GetNames(typeof(BeastMove));
        private const float SeenWithin = 60f, StayBehind = 2.3f, Crumb = 0.7f;

        private readonly float[] _weights = new float[5], _times = new float[5];
        private readonly Queue<Vector2> _way = new Queue<Vector2>();
        private readonly List<Vector3> _crumbs = new List<Vector3>();
        private AnimalKind _kind;
        private Func<float, float, float> _floor;
        private Transform _view;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable[] _players;
        private FourLegs _legs;
        private Vector2 _goal;
        private Action _there;
        private float _speed, _wanted, _yaw, _wantedYaw, _next, _afraid, _stuck, _body, _pace;
        private bool _going, _hurry;
        private Transform _friend, _danger;
        private CapsuleCollider _solid;

        public Quarry Life { get; private set; }
        public AnimalKind Kind => _kind;
        public BeastMove Move { get; private set; }
        /// <summary>The middle of the place where it feeds, and how far it wanders. On a rope it only turns its head.</summary>
        public Vector2 Home { get; set; }
        public float Range { get; set; }
        public bool Tied { get; set; }
        public bool OnTheWay => _going && _there != null;
        /// <summary>Null means everywhere.</summary>
        public Func<Vector3, bool> MayStand { get; set; }
        public Transform Friend { get => _friend; set { _friend = value; _crumbs.Clear(); } }
        /// <summary>Its voice, when it is startled or calls.</summary>
        public AudioClip[] Calls { get; set; }
        private AudioSource _voice;
        private float _callIn;

        public static Beast Create(AnimalKind kind, int coat, Vector2 place, float yaw, Func<float, float, float> floor, Transform view, Transform danger)
        {
            GameObject body = Instantiate(kind.model);
            body.name = kind.name;
            body.transform.localScale *= kind.size;
            var b = body.AddComponent<Beast>();
            b.Initialise(kind, coat, floor, view, danger);
            b.PutAt(place, yaw);
            return b;
        }

        private void Initialise(AnimalKind kind, int coat, Func<float, float, float> floor, Transform view, Transform danger)
        {
            _kind = kind;
            _floor = floor;
            _view = view;
            _danger = danger;
            _pace = Random.Range(0.92f, 1.08f);
            _body = (kind.bird ? 0.10f : 0.42f) * kind.size * (kind.bird ? 4f : 1f) * 0.6f;
            kind.moves[(int)BeastMove.Stand].SampleAnimation(gameObject, 0f);
            Life = gameObject.AddComponent<Quarry>();
            Life.Initialise(kind.name, kind.bird ? BodyMarks.Bird(transform) : BodyMarks.FourLegged(transform), kind.thick, kind.bird);
            Life.Wounded += from => { CallNow(); if (!Tied) Flee(from, 12f); };
            Life.Died += OnDied;
            SkinnedMeshRenderer full = null, low = null;
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterial = kind.coats[coat % kind.coats.Length];
                if (r.name.EndsWith("Low")) low = r; else full = r;
            }
            var group = gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(kind.bird ? 0.10f : 0.22f, new Renderer[] { full }), new LOD(kind.bird ? 0.008f : 0.012f, new Renderer[] { low }) });
            Animator animator = TryGetComponent(out Animator a) ? a : gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            _graph = PlayableGraph.Create(kind.name);
            _mixer = AnimationMixerPlayable.Create(_graph, 5);
            _players = new AnimationClipPlayable[5];
            for (int i = 0; i < 5; i++)
            {
                _players[i] = AnimationClipPlayable.Create(_graph, kind.moves[i]);
                _players[i].SetSpeed(0d);
                _graph.Connect(_players[i], 0, _mixer, i);
                _times[i] = Random.value * kind.moves[i].length;
            }
            AnimationPlayableOutput.Create(_graph, kind.name, animator).SetSourcePlayable(_mixer);
            _graph.Play();
            if (!kind.bird)
            {
                _legs = new FourLegs(transform, floor);
                Obstacles.Movers.Add(transform);
            }
            Calls = kind.calls;
            _callIn = Random.Range(4f, 50f);
        }

        /// <summary>A body the player walks against. Hens get out of the way instead.</summary>
        public void MakeSolid(float radius, float height, float length)
        {
            float s = transform.localScale.y;
            CapsuleCollider body = _solid = gameObject.AddComponent<CapsuleCollider>();
            body.direction = 2;
            body.radius = radius / s;
            body.height = length / s;
            body.center = Vector3.up * (height / s);
            gameObject.AddComponent<Rigidbody>().isKinematic = true;
        }

        public void PutAt(Vector2 place, float yaw)
        {
            _way.Clear();
            _going = _hurry = false;
            _there = null;
            _speed = _afraid = 0f;
            _yaw = _wantedYaw = yaw;
            Home = place;
            Array.Clear(_weights, 0, 5);
            Rest(Random.value < 0.6f ? BeastMove.Eat : BeastMove.Stand);
            _weights[(int)Move] = 1f;
            Settle(new Vector3(place.x, 0f, place.y), 99f);
        }

        /// <summary>Goes along a way and does something at its end.</summary>
        public void Follow(List<Vector2> way, bool hurry, Action there)
        {
            if (!Life.Alive) return;
            Go(way[0], hurry);
            for (int i = 1; i < way.Count; i++) _way.Enqueue(way[i]);
            _there = there;
        }

        private void Go(Vector2 place, bool hurry)
        {
            _way.Clear();
            _there = null;
            _goal = place;
            _going = true;
            _hurry = hurry;
            _wanted = (hurry ? _kind.runMade * 0.8f : _kind.walkMade) * _kind.size * _pace * (Life.Hurt ? 0.55f : 1f);
        }

        private void Rest(BeastMove move)
        {
            _going = _hurry = false;
            Move = move;
            _next = move == BeastMove.Eat ? Random.Range(9f, 24f) : Random.Range(3f, 9f);
        }

        private void OnEnable() => NoiseSystem.Emitted += Hear;
        private void OnDisable() => NoiseSystem.Emitted -= Hear;

        private void Hear(Vector3 position, float radius)
        {
            if (Life == null || !Life.Alive || radius < 60f || Vector3.Distance(position, transform.position) > radius) return;
            if (Tied) { Rest(BeastMove.Stand); return; }
            if (!OnTheWay) Flee(position, Random.Range(3f, 6f));
        }

        /// <summary>The best way out among sixteen: away from the danger, but only over ground it may use.</summary>
        public void Flee(Vector3 from, float seconds)
        {
            if (!Life.Alive || Tied) return;
            _afraid = seconds;
            Friend = null;
            Vector3 here = transform.position, away = here - from;
            float head = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg, best = -9f, reach = _kind.bird ? 3f : 7f;
            Vector2 to = Flat(here);
            for (int i = 0; i < 16; i++)
            {
                float turn = i * 22.5f;
                Vector3 way = Quaternion.Euler(0f, head + turn, 0f) * Vector3.forward;
                float far = 0f;
                while (far < reach && Free(here + way * (far + 0.5f))) far += 0.5f;
                float score = Mathf.Cos(turn * Mathf.Deg2Rad) + far / reach * 1.6f + Random.value * 0.2f;
                if (score <= best || far < 0.5f) continue;
                best = score;
                to = Flat(here + way * far);
            }
            Go(to, true);
        }

        private bool Free(Vector3 p) => MayStand == null || MayStand(p);
        private static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        private void Update()
        {
            if (_kind == null) return;
            float dt = Time.deltaTime;
            if (Life.Alive) Live(dt);
            Animate(dt);
        }

        private void Live(float dt)
        {
            Vector3 here = transform.position;
            _afraid -= dt;
            if (_solid != null && _solid.enabled == OnTheWay) _solid.enabled = !OnTheWay; // it never blocks a door
            if (Calls != null && Calls.Length > 0 && (_callIn -= dt) < 0f) Call();
            if (_friend != null) Come(here);
            else if (!Tied && !OnTheWay && _danger != null && _afraid <= 0f)
            {
                Vector3 gap = here - _danger.position;
                gap.y = 0f;
                if (gap.magnitude < (_kind.bird ? 1.5f : 1.3f) + _body) Flee(_danger.position, 1.2f); // it makes room for a walker
            }
            if (!_going)
            {
                _speed = Mathf.MoveTowards(_speed, 0f, 8f * dt);
                if (_friend == null && (_next -= dt) < 0f) Decide();
            }
            else
            {
                Vector2 gap = _goal - Flat(here);
                if (gap.magnitude < (_way.Count > 0 ? 0.5f : 0.25f + _body * 0.4f) || _stuck > 2.5f)
                {
                    _stuck = 0f;
                    if (_way.Count > 0) _goal = _way.Dequeue();
                    else if (_afraid > 0f && _there == null) Flee(_danger != null ? _danger.position : here - transform.forward, _afraid);
                    else
                    {
                        Action there = _there;
                        _there = null;
                        Rest(_afraid > -1f ? BeastMove.Stand : BeastMove.Eat);
                        there?.Invoke();
                        if (this == null || !isActiveAndEnabled) return;
                    }
                }
                else
                {
                    _wantedYaw = Mathf.Atan2(gap.x, gap.y) * Mathf.Rad2Deg;
                    float off = Mathf.Abs(Mathf.DeltaAngle(_yaw, _wantedYaw));
                    _speed = Mathf.MoveTowards(_speed, _wanted * Mathf.Lerp(1f, 0.3f, Mathf.InverseLerp(40f, 120f, off)), (_hurry ? 12f : 2f) * dt);
                }
            }
            _yaw = Mathf.MoveTowardsAngle(_yaw, _wantedYaw, (_hurry ? 380f : _speed > 0.05f ? 130f : 0f) * dt);
            if (_speed > 0.03f)
            {
                Vector3 straight = here + Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * (_speed * dt);
                Vector3 next = Obstacles.OutOfTrees(straight, _body * 0.7f);
                next += Vector3.ClampMagnitude(Obstacles.FromOthers(transform, next, _body + 0.25f), 1.5f * dt);
                if (!Free(next) && Free(here)) next = Free(straight) ? straight : here; // never pushed into a wall
                float done = Vector2.Distance(Flat(next), Flat(here));
                _stuck = done < _speed * dt * 0.3f ? _stuck + dt : Mathf.Max(0f, _stuck - dt);
                here = next;
                Move = _speed > _kind.walkMade * _kind.size * 1.7f ? BeastMove.Run : BeastMove.Walk;
            }
            else if (Move == BeastMove.Walk || Move == BeastMove.Run) Move = BeastMove.Stand;
            Settle(here, dt);
        }

        private void Decide()
        {
            if (Tied || Random.value < 0.45f) { Rest(Move == BeastMove.Eat ? BeastMove.Stand : BeastMove.Eat); return; }
            for (int i = 0; i < 8; i++)
            {
                Vector2 to = Home + Random.insideUnitCircle * Range, from = Flat(transform.position);
                bool open = true;
                for (float t = 0.1f; t <= 1f && open; t += 0.1f) { Vector2 p = Vector2.Lerp(from, to, t); open = Free(new Vector3(p.x, 0f, p.y)); }
                if (!open) continue;
                Go(to, false);
                return;
            }
            Rest(BeastMove.Stand);
        }

        /// <summary>Walks where its friend has walked, so it never goes through a wall.</summary>
        private void Come(Vector3 here)
        {
            Vector3 at = _friend.position;
            if (_crumbs.Count == 0 || Vector3.Distance(_crumbs[_crumbs.Count - 1], at) > Crumb) _crumbs.Add(at);
            while (_crumbs.Count > 1 && Vector2.Distance(Flat(_crumbs[0]), Flat(here)) < 0.9f) _crumbs.RemoveAt(0);
            float left = Vector2.Distance(Flat(at), Flat(here)) ;
            if (left < StayBehind + _body) { if (_going) Rest(BeastMove.Stand); return; }
            _goal = Flat(_crumbs[0]);
            _going = true;
            float pace = Mathf.Max(_kind.walkMade * _kind.size, (left - StayBehind) * 1.1f);
            _wanted = Mathf.Min(pace, _kind.runMade * _kind.size);
            _hurry = pace > 2f;
        }

        private void Call()
        {
            _callIn = Random.Range(14f, 60f);
            if (_view != null && Vector3.Distance(_view.position, transform.position) > 90f) return;
            if (_voice == null)
            {
                _voice = gameObject.AddComponent<AudioSource>();
                _voice.playOnAwake = false;
                _voice.spatialBlend = 1f;
                _voice.dopplerLevel = 0f;
                _voice.minDistance = 3f;
                _voice.maxDistance = 90f;
            }
            _voice.pitch = Random.Range(0.93f, 1.07f);
            _voice.PlayOneShot(Calls[Random.Range(0, Calls.Length)], _kind.bird ? 0.5f : 0.8f);
        }

        /// <summary>Calls at once, so that it can be found.</summary>
        public void CallNow() => _callIn = Mathf.Min(_callIn, 0.1f);

        private void Settle(Vector3 p, float dt)
        {
            float half = _body * 0.9f;
            Vector3 ahead = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * half;
            float front = _floor(p.x + ahead.x, p.z + ahead.z), back = _floor(p.x - ahead.x, p.z - ahead.z), wanted = (front + back) / 2f;
            p.y = dt > 1f ? wanted : Mathf.MoveTowards(transform.position.y, wanted, Mathf.Max(1.2f, _speed * 1.5f) * dt);
            float lean = Mathf.Clamp(front - back, -half * 1.6f, half * 1.6f);
            Quaternion turn = Quaternion.LookRotation(new Vector3(ahead.x * 2f, lean, ahead.z * 2f), Vector3.up);
            transform.SetPositionAndRotation(p, dt > 1f ? turn : Quaternion.Slerp(transform.rotation, turn, 14f * dt));
        }

        private void OnDied()
        {
            _going = false;
            _friend = null;
            _speed = 0f;
            Move = BeastMove.Fall;
            _times[(int)BeastMove.Fall] = 0f;
            Obstacles.Movers.Remove(transform);
            if (_solid != null) _solid.enabled = false;
            Vector3 p = transform.position;
            float s = 0.6f; // it lies along the slope
            var up = new Vector3(_floor(p.x - s, p.z) - _floor(p.x + s, p.z), 2f * s, _floor(p.x, p.z - s) - _floor(p.x, p.z + s));
            _lies = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, up), up);
        }

        private Quaternion _lies = Quaternion.identity;

        private void Animate(float dt)
        {
            if (!Life.Alive) transform.rotation = Quaternion.Slerp(transform.rotation, _lies, 3f * dt);
            float sum = 0f, quick = Move == BeastMove.Fall ? 8f : _hurry ? 6f : 2.6f;
            for (int i = 0; i < 5; i++)
            {
                _weights[i] = Mathf.MoveTowards(_weights[i], i == (int)Move ? 1f : 0f, quick * dt);
                sum += _weights[i];
                _times[i] += dt * (i == (int)BeastMove.Walk ? _speed / (_kind.walkMade * _kind.size) : i == (int)BeastMove.Run ? _speed / (_kind.runMade * _kind.size) : i == (int)BeastMove.Fall && Life.Alive ? 0f : 1f);
            }
            for (int i = 0; i < 5; i++)
            {
                float length = _kind.moves[i].length;
                _mixer.SetInputWeight(i, _weights[i] / Mathf.Max(sum, 0.001f));
                _players[i].SetTime(i == (int)BeastMove.Fall ? Mathf.Min(_times[i], length - 0.001f) : Mathf.Repeat(_times[i], length));
            }
        }

        private void LateUpdate()
        {
            if (_legs == null || !Life.Alive || _weights[(int)BeastMove.Run] > 0.9f) return;
            if (_view != null && (_view.position - transform.position).sqrMagnitude > SeenWithin * SeenWithin) return;
            _legs.Fit(0.16f * _kind.size, 1f - _weights[(int)BeastMove.Run]);
        }

        private void OnDestroy()
        {
            Obstacles.Movers.Remove(transform);
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
