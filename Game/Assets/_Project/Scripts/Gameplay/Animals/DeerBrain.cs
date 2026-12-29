using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.World;
using UnityEngine;

namespace Kaalvan.Gameplay.Animals
{
    public enum DeerState { Graze, Walk, Alert, Flee, Recover }

    /// <summary>One deer: senses, decides, moves. The herd spreads the alarm.</summary>
    public sealed class DeerBrain : MonoBehaviour
    {
        private const float ThinkInterval = 0.2f;
        private const float WorldLimit = 118f;

        private DeerConfig _config;
        private ForestMap _map;
        private IThreat _threat;
        private Herd _herd;
        private Vector2 _goal;
        private float _heading, _timer, _thinkTimer, _alarmDelay = -1f, _fled;

        public DeerState State { get; private set; }
        public Awareness Awareness { get; private set; }
        public float Speed { get; private set; }

        public void Initialise(DeerConfig config, PlayerMovementConfig playerConfig, ForestMap map, IThreat threat, Herd herd)
        {
            _config = config;
            _map = map;
            _threat = threat;
            _herd = herd;
            Awareness = new Awareness(config, playerConfig);
            _heading = Random.Range(0f, 360f);
            _thinkTimer = Random.Range(0f, ThinkInterval);
            Enter(DeerState.Graze);
            Settle();
        }

        public void Hear(Vector3 position, float radius)
        {
            if (State != DeerState.Flee) Awareness.Hear(Vector3.Distance(position, transform.position), radius);
        }

        public void AlarmAfter(float seconds)
        {
            if (State != DeerState.Flee && _alarmDelay < 0f) _alarmDelay = seconds;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_config == null || dt <= 0f) return;

            _thinkTimer -= dt;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer += ThinkInterval;
                if (State != DeerState.Flee) Look();
            }
            if (_alarmDelay >= 0f)
            {
                _alarmDelay -= dt;
                if (_alarmDelay < 0f) Awareness.Alarm();
            }
            if (State != DeerState.Flee && Awareness.Alarmed)
            {
                Enter(DeerState.Flee);
                _herd.SpreadAlarm(this);
            }

            _timer -= dt;
            switch (State)
            {
                case DeerState.Graze: Graze(); break;
                case DeerState.Walk: Walk(); break;
                case DeerState.Alert: WatchThreat(dt); break;
                case DeerState.Flee: Flee(dt); break;
                case DeerState.Recover: if (_timer <= 0f) { Awareness.Calm(); Enter(DeerState.Graze); } break;
            }
            Move(dt);
        }

        private void Look()
        {
            Vector3 eyes = transform.position + Vector3.up * 1.1f;
            Vector3 to = _threat.ChestPosition - eyes;
            float distance = to.magnitude;
            bool visible = distance < _config.sightRange
                           && Vector3.Angle(transform.forward, to) <= _config.sightAngle * 0.5f
                           && (!Physics.Linecast(eyes, _threat.ChestPosition, out RaycastHit hit)
                               || hit.transform.IsChildOf(_threat.Root));
            Awareness.Look(ThinkInterval, distance, visible, _threat.CurrentSpeed);
        }

        private void Graze()
        {
            Speed = 0f;
            if (Awareness.Level >= _config.alertLevel) { Enter(DeerState.Alert); return; }
            if (_timer > 0f) return;
            _goal = _herd.Centre + Random.insideUnitCircle * _config.herdRadius;
            Enter(DeerState.Walk);
        }

        private void Walk()
        {
            if (Awareness.Level >= _config.alertLevel) { Enter(DeerState.Alert); return; }
            Vector2 to = _goal - Flat(transform.position);
            if (to.magnitude < 1f || _timer <= 0f) { Enter(DeerState.Graze); return; }
            _heading = HeadingOf(to);
            Speed = _config.walkSpeed;
        }

        private void WatchThreat(float dt)
        {
            Speed = 0f;
            _heading = Mathf.MoveTowardsAngle(_heading, HeadingOf(Flat(_threat.Position - transform.position)), 120f * dt);
            if (Awareness.Level < _config.alertLevel * 0.5f) Enter(DeerState.Graze);
        }

        private void Flee(float dt)
        {
            Speed = Mathf.MoveTowards(Speed, _config.fleeSpeed, 20f * dt);
            _fled += Speed * dt;
            if (_fled < _config.fleeDistance) return;
            Speed = 0f;
            _herd.MoveCentre(Flat(transform.position));
            Enter(DeerState.Recover);
        }

        private void Enter(DeerState state)
        {
            State = state;
            switch (state)
            {
                case DeerState.Graze: _timer = Random.Range(3f, 9f); break;
                case DeerState.Walk: _timer = 12f; break;
                case DeerState.Recover: _timer = _config.recoverSeconds; break;
                case DeerState.Flee:
                    _fled = 0f;
                    _heading = HeadingOf(Flat(transform.position - _threat.Position)) + Random.Range(-25f, 25f);
                    break;
            }
        }

        private void Move(float dt)
        {
            if (Speed > 0.01f)
            {
                Vector3 p = transform.position;
                if (Mathf.Abs(p.x) > WorldLimit || Mathf.Abs(p.z) > WorldLimit)
                    _heading = Mathf.MoveTowardsAngle(_heading, HeadingOf(-Flat(p)), 260f * dt);
                else
                    AvoidObstacles(p, dt);
            }
            float turn = State == DeerState.Flee ? 300f : 110f;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, _heading, turn * dt);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            transform.position += transform.forward * Speed * dt;
            Settle();
        }

        private void AvoidObstacles(Vector3 p, float dt)
        {
            float ahead = 1.5f + Speed * 0.5f;
            Vector3 from = p + Vector3.up * 0.9f;
            if (!Physics.SphereCast(from, 0.45f, transform.forward, out RaycastHit hit, ahead)) return;
            if (hit.normal.y > 0.6f) return; // rising ground, not an obstacle
            float side = Vector3.Dot(transform.right, hit.normal) >= 0f ? 1f : -1f;
            _heading += side * 280f * dt;
        }

        private void Settle()
        {
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -ForestMap.PlayableHalfSize, ForestMap.PlayableHalfSize);
            p.z = Mathf.Clamp(p.z, -ForestMap.PlayableHalfSize, ForestMap.PlayableHalfSize);
            p.y = _map.HeightAt(p.x, p.z);
            transform.position = p;
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        private static float HeadingOf(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
    }
}
