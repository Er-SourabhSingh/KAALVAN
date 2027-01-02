using System.Collections.Generic;
using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using UnityEngine;

namespace Kaalvan.Gameplay.Animals
{
    public enum KakarState { Graze, Walk, Look, Alert, Flee }

    /// <summary>
    /// One barking deer: it feeds, freezes, barks and runs (R-20.06). It knows only what it sees, hears or smells,
    /// so a bark always has a true cause.
    /// </summary>
    public sealed class KakarBrain : MonoBehaviour
    {
        private const float EyeHeight = 0.65f, BodyLength = 0.45f, Steepest = 0.95f, KnownLand = 95f;

        private readonly List<(IThreat who, float fear)> _threats = new List<(IThreat, float)>();
        private KakarConfig _config;
        private Land _land;
        private Vector2 _wind, _home, _goal;
        private Transform _watcher;
        private Vector3 _danger;
        private float _heading, _timer, _think, _bark, _fled, _steer;
        private Vector2 _middle;
        private bool _hurt, _farShot;

        /// <summary>How far it runs from a shot that was fired a long way off: it cannot tell where the danger is (SPEC-29). 0 is the usual flight.</summary>
        public float ShortFlight { get; set; }
        private const float FarOff = 110f;

        public KakarSenses Senses { get; private set; }
        public KakarState State { get; private set; }
        public float Speed { get; private set; }
        public int Barks { get; private set; }
        public event System.Action Barked;

        public bool Dead { get; private set; }

        /// <summary>From now on bullets count. The marks are measured while it stands.</summary>
        public void MayBeShot(Hunt.Quarry life)
        {
            life.Wounded += from => { _hurt = true; _danger = from; Senses.Feel(1f); Enter(KakarState.Flee); };
            life.Died += () => { Dead = true; Speed = 0f; };
        }

        /// <param name="middle">The middle of the built land.</param>
        /// <param name="watcher">The player: far from them the deer thinks less often.</param>
        /// <param name="wind">The direction the wind blows to, as x and z.</param>
        public void Initialise(KakarConfig config, Land land, Vector3 place, Vector2 wind, Transform watcher, Vector2 middle = default)
        {
            _middle = middle;
            _config = config;
            _land = land;
            _wind = wind;
            _watcher = watcher;
            Senses = new KakarSenses(config);
            PutAt(place, Random.Range(0f, 360f));
        }

        public void Fears(IThreat who, float fear) => _threats.Add((who, fear));

        public void PutAt(Vector3 place, float heading)
        {
            _home = Flat(place);
            _heading = heading;
            Senses.Feel(-1f);
            Speed = 0f;
            Enter(KakarState.Graze);
            Settle(_home, _heading);
        }

        private void OnEnable() => NoiseSystem.Emitted += Hear;
        private void OnDisable() => NoiseSystem.Emitted -= Hear;

        private void Hear(Vector3 position, float radius)
        {
            if (Senses == null || Dead) return;
            if (radius > 60f && Vector3.Distance(position, transform.position) < radius) // a shot
            {
                _farShot = ShortFlight > 0f && Vector3.Distance(position, transform.position) > FarOff;
                _danger = _farShot ? transform.position + Quaternion.Euler(0f, Random.value < 0.5f ? 90f : -90f, 0f) * (position - transform.position).normalized * 20f : position;
                Senses.Feel(1f);
                return;
            }
            float fear = Senses.Sound(Vector3.Distance(position, transform.position), radius);
            if (fear <= 0f) return;
            Senses.Feel(fear);
            _danger = position;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_config == null || dt <= 0f || Dead) return;
            _think -= dt;
            if (_think <= 0f)
            {
                float every = (_watcher.position - transform.position).sqrMagnitude < 1600f ? 0.2f : 1f;
                Notice(every - _think);
                _think = every;
            }
            _timer -= dt;
            if (State != KakarState.Flee && Senses.Fear >= 1f) Enter(KakarState.Flee);
            switch (State)
            {
                case KakarState.Flee: Flee(dt); break;
                case KakarState.Alert: Watch(dt); break;
                default: Feed(dt); break;
            }
            Move(dt);
        }

        private void Notice(float seconds)
        {
            float total = 0f, strongest = 0f;
            Vector3 eyes = transform.position + Vector3.up * EyeHeight;
            foreach ((IThreat who, float fear) in _threats)
            {
                Vector3 to = who.ChestPosition - eyes;
                bool low = who.ChestPosition.y - who.Position.y < 1f && who.Root == _watcher;
                float now = Senses.Sight(to.magnitude, Vector3.Angle(transform.forward, to), who.CurrentSpeed, low);
                if (now > 0f && Hidden(eyes, who)) now = 0f;
                now = (now + Senses.Scent(Flat(transform.position - who.Position), _wind)) * fear;
                total += now;
                if (now <= strongest) continue;
                strongest = now;
                _danger = who.Position;
            }
            Senses.Live(seconds, total);
        }

        /// <summary>Trunks, rocks and the shape of the ground hide things.</summary>
        private bool Hidden(Vector3 eyes, IThreat who)
        {
            return Physics.Linecast(eyes, who.ChestPosition, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                   && !hit.transform.IsChildOf(who.Root) && !hit.transform.IsChildOf(transform);
        }

        private void Feed(float dt)
        {
            if (Senses.Fear >= _config.alertLevel) { Enter(KakarState.Alert); return; }
            if (State == KakarState.Walk)
            {
                Vector2 to = _goal - Flat(transform.position);
                Speed = Mathf.MoveTowards(Speed, _config.walkSpeed, 1.2f * dt);
                _heading = HeadingOf(to);
                if (to.magnitude < 0.6f || _timer <= 0f) Enter(KakarState.Graze);
                return;
            }
            Speed = Mathf.MoveTowards(Speed, 0f, 2f * dt);
            if (_timer > 0f) return;
            if (State == KakarState.Graze) Enter(Random.value < 0.6f ? KakarState.Look : KakarState.Walk);
            else Enter(Random.value < 0.5f ? KakarState.Walk : KakarState.Graze);
        }

        private void Watch(float dt)
        {
            Speed = Mathf.MoveTowards(Speed, 0f, 9f * dt);
            _heading = HeadingOf(Flat(_danger - transform.position));
            if (Senses.Fear < _config.alertLevel * 0.5f) { Enter(KakarState.Look); return; }
            _bark -= dt;
            if (Senses.Fear < _config.barkLevel || _bark > 0f || Speed > 0.1f) return;
            _bark = Random.Range(1.3f, 3.2f);
            Barks++;
            Barked?.Invoke();
        }

        private void Flee(float dt)
        {
            Speed = Mathf.MoveTowards(Speed, _config.runSpeed * (_hurt ? 0.6f : 1f), 14f * dt);
            _fled += Speed * dt;
            _steer -= dt;
            if (_steer <= 0f)
            {
                _steer = 0.3f;
                _heading = WayOut(_land, Flat(transform.position), Flat(_danger), _heading, _middle);
            }
            if (_fled < (_farShot ? ShortFlight : _config.fleeDistance)) return;
            _farShot = false;
            _home = Flat(transform.position);
            Senses.Feel(1f);
            Senses.Feel(-0.08f); // still very afraid: it turns round and barks
            Enter(KakarState.Alert);
        }

        /// <summary>The best way to run: away from the danger, but not up a cliff and not out of the known land.</summary>
        public static float WayOut(Land land, Vector2 from, Vector2 danger, float now, Vector2 middle = default)
        {
            float away = HeadingOf(from - danger), best = away, bestScore = float.MinValue, height = land.Height(from.x, from.y);
            for (int i = 0; i < 24; i++)
            {
                float heading = away + i * 15f;
                Vector2 ahead = from + Direction(heading) * 6f;
                float steep = Mathf.Abs(land.Height(ahead.x, ahead.y) - height) / 6f;
                float score = Mathf.Cos((heading - away) * Mathf.Deg2Rad) + 0.25f * Mathf.Cos((heading - now) * Mathf.Deg2Rad) - steep * 0.8f;
                if (steep > Steepest) score -= 4f;
                float out2 = (ahead - middle).magnitude - KnownLand;
                if (out2 > 0f) score -= out2 * 0.3f; // trunks are solid only near the middle
                if (Village.VillagePlan.Open(ahead.x, ahead.y) > 0.3f) score -= 1.5f; // nor through a village
                if (score <= bestScore) continue;
                bestScore = score;
                best = heading;
            }
            return best;
        }

        private void Enter(KakarState state)
        {
            State = state;
            switch (state)
            {
                case KakarState.Graze: _timer = Random.Range(6f, 16f); break;
                case KakarState.Look: _timer = Random.Range(3f, 6f); break;
                case KakarState.Walk:
                    _timer = 14f;
                    _goal = _home + Random.insideUnitCircle * _config.homeRadius;
                    break;
                case KakarState.Alert: _bark = Random.Range(0.5f, 1.2f); break;
                case KakarState.Flee: _fled = _steer = 0f; break;
            }
        }

        private void Move(float dt)
        {
            if (Speed > 0.3f) GoRound(dt);
            float turn = State == KakarState.Flee ? 330f : State == KakarState.Alert ? 140f : 80f;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, _heading, turn * dt);
            Vector2 next = Flat(transform.position) + Direction(yaw) * (Speed * dt);
            Settle(Speed > 0.05f ? Flat(Kaalvan.Gameplay.World.Obstacles.OutOfTrees(new Vector3(next.x, 0f, next.y), 0.25f)) : next, yaw);
        }

        private void GoRound(float dt)
        {
            Vector3 from = transform.position + Vector3.up * 0.5f, ahead = Quaternion.Euler(0f, _heading, 0f) * Vector3.forward;
            if (!Physics.SphereCast(from, 0.25f, ahead, out RaycastHit hit, 1.2f + Speed * 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            if (hit.normal.y > 0.5f) return; // rising ground
            _heading += (Vector3.Dot(transform.right, hit.normal) >= 0f ? 1f : -1f) * (State == KakarState.Flee ? 420f : 120f) * dt;
        }

        /// <summary>Lays the body along the slope, from the forefeet to the hind feet.</summary>
        private void Settle(Vector2 place, float yaw)
        {
            Vector2 half = Direction(yaw) * (BodyLength / 2f);
            Vector3 front = _land.Point(place.x + half.x, place.y + half.y), back = _land.Point(place.x - half.x, place.y - half.y);
            transform.SetPositionAndRotation((front + back) / 2f, Quaternion.LookRotation(front - back, Vector3.up));
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        private static Vector2 Direction(float heading) => new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
        private static float HeadingOf(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
    }
}
