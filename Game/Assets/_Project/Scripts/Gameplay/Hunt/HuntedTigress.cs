using System.Collections.Generic;
using Kaalvan.Core;
using Kaalvan.Gameplay.Animals;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.World;
using UnityEngine;

namespace Kaalvan.Gameplay.Hunt
{
    /// <summary>The tigress of the last hunt. The story tells her where to go; she decides nothing by herself.</summary>
    [RequireComponent(typeof(TigressMoves))]
    public sealed class HuntedTigress : MonoBehaviour, IThreat
    {
        private const float HalfBody = 0.55f;

        private readonly List<Vector3> _way = new List<Vector3>();
        private readonly Transform[] _bones = new Transform[13];
        private readonly Vector3[] _inBone = new Vector3[13];
        private Land _land;
        private TigressMoves _moves;
        private TigressMove _then;
        private float _wanted, _speed, _yaw, _leapFor, _leapTime;
        private Vector3 _leapFrom, _leapTo;
        private float _leapYaw;

        public bool Arrived { get; private set; } = true;
        public bool OnRock { get; private set; }
        public Vector3 Position => transform.position;
        public Vector3 ChestPosition => transform.position + Vector3.up * 0.65f;
        public Transform Root => transform;
        public float CurrentSpeed => _speed;
        public TigressMoves Moves => _moves;

        public void Initialise(Land land, TigressMoves moves, AnimationClip stand)
        {
            _land = land;
            _moves = moves;
            // Points of the living body, measured in the standing model and carried by the nearest bone.
            // The file itself was saved lying down, so she must first stand up.
            stand.SampleAnimation(gameObject, 0f);
            Mark(0, "head", new Vector3(0f, 0.755f, 0.85f));
            Mark(1, "neck", new Vector3(0f, 0.79f, 0.62f));
            Mark(2, "chest", new Vector3(0f, 0.60f, 0.24f));
            Mark(3, "chest", new Vector3(0f, 0.65f, 0.30f));
            Mark(4, "pelvis", new Vector3(0f, 0.69f, -0.48f));
            string[] limbs = { "radius.L", "radius.R", "tibia.L", "tibia.R", "forepaw.L", "forepaw.R", "hindpaw.L", "hindpaw.R" };
            for (int i = 0; i < limbs.Length; i++) _bones[5 + i] = FourLegs.Bone(transform, limbs[i]);
        }

        private void Mark(int i, string bone, Vector3 point)
        {
            _bones[i] = FourLegs.Bone(transform, bone);
            _inBone[i] = _bones[i].InverseTransformPoint(transform.TransformPoint(point));
        }

        public BodyPose Pose()
        {
            Vector3 P(int i) => _bones[i].TransformPoint(_inBone[i]);
            return new BodyPose
            {
                Head = P(0), Neck = P(1), Heart = P(2), Chest = P(3), Hips = P(4),
                LeftElbow = P(5), RightElbow = P(6), LeftKnee = P(7), RightKnee = P(8),
                LeftHand = P(9), RightHand = P(10), LeftFoot = P(11), RightFoot = P(12)
            };
        }

        public void PutAt(Vector2 place, Vector2 looksAt, TigressMove move)
        {
            _way.Clear();
            _leapFor = 0f;
            _speed = 0f;
            Arrived = true;
            OnRock = false;
            _moves.FitFeet = true;
            _yaw = Mathf.Atan2(looksAt.x - place.x, looksAt.y - place.y) * Mathf.Rad2Deg;
            transform.position = _land.Point(place.x, place.y);
            Settle(transform.position);
            _moves.Play(move);
        }

        public void Go(float speed, TigressMove then, params Vector2[] places)
        {
            _way.Clear();
            foreach (Vector2 p in places) _way.Add(Obstacles.OutOfTrees(new Vector3(p.x, 0f, p.y), 0.65f)); // never a place inside a trunk
            _wanted = speed;
            _then = then;
            Arrived = false;
        }

        public void Slow(float speed) => _wanted = Mathf.Min(_wanted, speed);

        public void LeapTo(Vector3 point, float yaw)
        {
            _way.Clear();
            Arrived = false;
            _leapFrom = transform.position;
            _leapTo = point;
            _leapYaw = yaw;
            _leapTime = 0f;
            _leapFor = 0.85f;
            _moves.FitFeet = false;
            _moves.Play(TigressMove.Leap);
        }

        private void Update()
        {
            if (_land == null) return;
            float dt = Time.deltaTime;
            if (_leapFor > 0f) { Fly(dt); return; }
            if (Arrived || _way.Count == 0) return;

            Vector3 here = transform.position, gap = _way[0] - here;
            gap.y = 0f;
            bool last = _way.Count == 1;
            if (gap.magnitude < (last ? 0.25f : Mathf.Max(1f, _speed * 0.35f)))
            {
                _way.RemoveAt(0);
                if (!last) return;
                Arrived = true;
                _speed = 0f;
                _moves.Speed = 0f;
                _moves.Play(_then);
                return;
            }
            // She slows down before she stops, and in sharp turns.
            float wanted = last ? Mathf.Min(_wanted, 0.7f + gap.magnitude * 1.6f) : _wanted;
            float to = Mathf.Atan2(gap.x, gap.z) * Mathf.Rad2Deg, off = Mathf.Abs(Mathf.DeltaAngle(_yaw, to));
            wanted *= Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(30f, 110f, off));
            _speed = Mathf.MoveTowards(_speed, wanted, (_speed < wanted ? 7f : 12f) * dt);
            _yaw = Mathf.MoveTowardsAngle(_yaw, to, Mathf.Lerp(130f, 240f, _speed / 9f) * dt);
            _moves.Speed = _speed;
            _moves.Play(_speed > 2.4f ? TigressMove.Run : TigressMove.Walk);
            Settle(Obstacles.OutOfTrees(here + Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * (_speed * dt), 0.45f));
        }

        /// <summary>Turns on the spot towards a point, a little each frame.</summary>
        public void Watch(Vector3 point, float degreesPerSecond)
        {
            if (!Arrived || OnRock) return;
            Vector3 gap = point - transform.position;
            _yaw = Mathf.MoveTowardsAngle(_yaw, Mathf.Atan2(gap.x, gap.z) * Mathf.Rad2Deg, degreesPerSecond * Time.deltaTime);
            Settle(transform.position);
        }

        private void Settle(Vector3 p)
        {
            Vector3 ahead = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * HalfBody;
            float front = _land.Height(p.x + ahead.x, p.z + ahead.z), back = _land.Height(p.x - ahead.x, p.z - ahead.z);
            p.y = (front + back) / 2f;
            transform.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(ahead.x * 2f, front - back, ahead.z * 2f), Vector3.up));
        }

        private void Fly(float dt)
        {
            _leapTime += dt;
            float t = Mathf.Clamp01(_leapTime / _leapFor);
            Vector3 p = Vector3.Lerp(_leapFrom, _leapTo, t);
            p.y = Mathf.Lerp(_leapFrom.y, _leapTo.y, Mathf.SmoothStep(0f, 1f, t * 1.15f)) + Mathf.Sin(t * Mathf.PI) * 0.55f;
            _yaw = Mathf.MoveTowardsAngle(_yaw, _leapYaw, 200f * dt);
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, _yaw, 0f));
            if (t < 1f) return;
            _leapFor = 0f;
            OnRock = Arrived = true;
            _moves.Play(TigressMove.Lie);
        }

        /// <summary>On the ledge she turns her head to the sound, not her body.</summary>
        public void Die() => _moves.Play(TigressMove.Dead);
    }
}
