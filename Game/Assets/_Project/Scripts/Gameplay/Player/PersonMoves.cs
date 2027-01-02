using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Animates a person from real movement: mixes the clips, then sets both feet on the slope.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PersonMoves : MonoBehaviour
    {
        private const float MaxStep = 0.45f; // a foot is never moved further than this to reach the ground

        private readonly float[] _weights = new float[GaitBlend.Names.Length];
        private readonly Leg[] _legs = new Leg[2];
        private PlayerMotor _motor;
        private Func<float, float, float> _ground;
        private AnimationClip[] _clips;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable[] _players;
        private Transform _hips;
        private float _speed, _crouch, _stride, _rest, _sink, _air;
        private readonly Transform[] _arms = new Transform[6]; // upper arm, lower arm, hand; left, then right
        private readonly float[] _holds = new float[4];
        private float _grip, _lie;
        private Transform _spine, _neck, _skull;

        private struct Leg
        {
            public Transform Thigh, Calf, Foot;
            public float Offset;
        }

        /// <summary>Where the stride is, 0 to 1. The left foot lands at 0, the right foot at 0.5.</summary>
        public float Stride => _stride;

        public void Initialise(PlayerMotor motor, AnimationClip[] clips, Func<float, float, float> groundHeight)
        {
            _motor = motor;
            _clips = clips;
            _ground = groundHeight;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _graph = PlayableGraph.Create("Person");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, clips.Length);
            _players = new AnimationClipPlayable[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                _players[i] = AnimationClipPlayable.Create(_graph, clips[i]);
                _players[i].SetApplyFootIK(false);
                _players[i].SetSpeed(0d); // time is set by hand, from distance
                _graph.Connect(_players[i], 0, _mixer, i);
            }
            AnimationPlayableOutput.Create(_graph, "Person", animator).SetSourcePlayable(_mixer);
            _graph.Play();
            _hips = Find("pelvis");
            _spine = Find("spine_02");
            _neck = Find("neck_01");
            _skull = Find("head");
            _legs[0] = new Leg { Thigh = Find("thigh_l"), Calf = Find("calf_l"), Foot = Find("foot_l") };
            string[] arms = { "upperarm_l", "lowerarm_l", "hand_l", "upperarm_r", "lowerarm_r", "hand_r" };
            for (int i = 0; i < 6; i++) _arms[i] = Find(arms[i]);
            _legs[1] = new Leg { Thigh = Find("thigh_r"), Calf = Find("calf_r"), Foot = Find("foot_r") };
        }

        private Transform Find(string bone)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>()) if (t.name == bone) return t;
            throw new InvalidOperationException("The person has no bone called " + bone);
        }

        private void Update()
        {
            if (_motor == null) return;
            float dt = Time.deltaTime;
            _speed = Mathf.Lerp(_speed, _motor.CurrentSpeed, 1f - Mathf.Exp(-12f * dt));
            _crouch = Mathf.MoveTowards(_crouch, _motor.Crouching ? 1f : 0f, 3.2f * dt);
            GaitBlend.Weigh(_speed, Mathf.SmoothStep(0f, 1f, _crouch), _weights);
            _stride = Mathf.Repeat(_stride + GaitBlend.StridesPerSecond(_speed, _weights) * dt, 1f);
            _rest += dt;
            // In the air the stride stands still in its widest place: one knee up, one leg behind.
            _air = _motor.Grounded || _motor.Tree != null ? 0f : _air + dt;
            if (_air > 0.08f)
            {
                float jump = Mathf.Clamp01((_air - 0.08f) * 8f);
                for (int i = 0; i < _weights.Length; i++) _weights[i] = Mathf.Lerp(_weights[i], i == 2 ? 1f : 0f, jump * 0.85f);
                _stride = Mathf.MoveTowards(_stride, _stride < 0.5f ? 0.30f : 0.80f, 1.5f * dt);
            }
            for (int i = 0; i < _clips.Length; i++)
            {
                _mixer.SetInputWeight(i, _weights[i]);
                float at = GaitBlend.Strides[i] > 0f ? _stride * _clips[i].length : Mathf.Repeat(_rest, _clips[i].length);
                _players[i].SetTime(at);
            }
        }

        /// <summary>The clips are made for flat ground. Here the hips sink to the lower foot and the legs bend to fit.</summary>
        private void LateUpdate()
        {
            if (_motor == null || _ground == null) return;
            _grip = Mathf.MoveTowards(_grip, _motor.Tree != null && !_motor.Perched ? 1f : 0f, 4f * Time.deltaTime);
            if (_motor.Tree != null) { HoldTree(); return; }
            if (Lie()) return;
            float dt = Time.deltaTime, root = transform.position.y, lowest = 0f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 foot = _legs[i].Foot.position;
                float below = _ground(foot.x, foot.z) - root;
                // On a wall, a rock or a step the ground under the feet is another one: then the clip is right as it is.
                float wanted = _motor.Grounded && Mathf.Abs(below) < MaxStep + 0.1f ? Mathf.Clamp(below, -MaxStep, MaxStep) : 0f;
                _legs[i].Offset = Mathf.Lerp(_legs[i].Offset, wanted, 1f - Mathf.Exp(-25f * dt));
                lowest = Mathf.Min(lowest, _legs[i].Offset);
            }
            _sink = Mathf.Lerp(_sink, lowest, 1f - Mathf.Exp(-14f * dt));
            Vector3 left = _legs[0].Foot.position, right = _legs[1].Foot.position;
            Quaternion leftTurn = _legs[0].Foot.rotation, rightTurn = _legs[1].Foot.rotation;
            _hips.position += Vector3.up * _sink;
            Place(_legs[0], left, leftTurn);
            Place(_legs[1], right, rightTurn);
        }

        /// <summary>
        /// Hands and feet keep a place on the bark until the body has moved on, then take the next one.
        /// Left hand and right foot go together, as people climb.
        /// </summary>
        private void HoldTree()
        {
            if (_grip <= 0f) return;
            const float pace = 0.56f;
            Kaalvan.Gameplay.World.Trunk tree = _motor.Tree;
            Vector3 ahead = transform.forward, side = transform.right;
            for (int i = 0; i < 4; i++)
            {
                bool hand = i < 2, left = i % 2 == 0;
                float half = hand == left ? 0f : pace * 0.5f, reach = hand ? 1.62f : 0.18f;
                float wanted = Mathf.Round((_motor.Climbed + half) / pace) * pace - half + reach;
                if (Mathf.Abs(_holds[i] - wanted) > 1.2f) _holds[i] = wanted;
                _holds[i] = Mathf.MoveTowards(_holds[i], wanted, 2.4f * Time.deltaTime);
                float r = tree.RadiusAt(_holds[i]) + (hand ? 0.03f : 0.07f), round = (hand ? 62f : 48f) * (left ? -1f : 1f) * Mathf.Deg2Rad;
                Vector3 at = tree.Middle(_holds[i]) + (side * Mathf.Sin(round) - ahead * Mathf.Cos(round)) * r;
                float move = Mathf.Abs(_holds[i] - wanted);
                at -= ahead * Mathf.Min(0.07f, move * 0.5f); // off the bark while it moves
                Transform a = hand ? _arms[left ? 0 : 3] : _legs[left ? 0 : 1].Thigh, b = hand ? _arms[left ? 1 : 4] : _legs[left ? 0 : 1].Calf, c = hand ? _arms[left ? 2 : 5] : _legs[left ? 0 : 1].Foot;
                Reach(a, b, c, Vector3.Lerp(c.position, at, _grip));
                if (!hand) continue;
                Vector3 fingers = (c.childCount > 0 ? c.GetChild(0).position - c.position : c.up).normalized;
                Vector3 round2 = Vector3.Lerp(Vector3.up, side * (left ? 1f : -1f), 0.35f).normalized;
                c.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(fingers, round2), _grip * 0.8f) * c.rotation;
            }
        }

        /// <summary>
        /// Lying on the belly (SPEC-29), calculated from the standing pose: the whole body tips forward along the slope,
        /// then the chest and the head come up. The arms are set by the gun.
        /// </summary>
        private bool Lie()
        {
            _lie = Mathf.MoveTowards(_lie, _motor.Prone ? 1f : 0f, Time.deltaTime / 0.8f);
            if (_lie <= 0f) { transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; return false; }
            const float feet = 1.2f, front = 0.35f;
            float part = Mathf.SmoothStep(0f, 1f, _lie);
            Vector3 root = _motor.transform.position, ahead = _motor.transform.forward;
            Vector3 back = root - ahead * feet, fore = root + ahead * front;
            float low = _ground(back.x, back.z), high = _ground(fore.x, fore.z);
            float slope = Mathf.Atan2(high - low, feet + front) * Mathf.Rad2Deg;
            transform.localRotation = Quaternion.Euler((85f - slope) * part, 0f, 0f); // the chest a little higher than the feet
            transform.localPosition = new Vector3(0f, (low - root.y + 0.06f) * part, -feet * part);
            Vector3 side = _motor.transform.right;
            _spine.rotation = Quaternion.AngleAxis(-16f * part, side) * _spine.rotation;
            _neck.rotation = Quaternion.AngleAxis(-40f * part, side) * _neck.rotation;
            _skull.rotation = Quaternion.AngleAxis(-30f * part, side) * _skull.rotation;
            _sink = 0f;
            return true;
        }

        private void Place(Leg leg, Vector3 foot, Quaternion turn)
        {
            Vector3 goal = foot + Vector3.up * leg.Offset;
            Reach(leg.Thigh, leg.Calf, leg.Foot, goal);
            const float side = 0.09f;
            Vector3 ahead = transform.forward;
            float slope = _ground(foot.x + ahead.x * side, foot.z + ahead.z * side) - _ground(foot.x - ahead.x * side, foot.z - ahead.z * side);
            float angle = Mathf.Clamp(Mathf.Atan2(slope, side * 2f) * Mathf.Rad2Deg, -30f, 30f);
            leg.Foot.rotation = Quaternion.AngleAxis(-angle, transform.right) * turn;
        }

        /// <summary>Bends a two-bone limb so that its end touches the goal; the knee keeps its direction.</summary>
        public static void Reach(Transform upper, Transform lower, Transform end, Vector3 goal)
        {
            float a = Vector3.Distance(upper.position, lower.position), b = Vector3.Distance(lower.position, end.position);
            float d = Mathf.Clamp(Vector3.Distance(upper.position, goal), Mathf.Abs(a - b) + 0.01f, (a + b) * 0.998f);
            Vector3 axis = Vector3.Cross(end.position - upper.position, lower.position - upper.position);
            if (axis.sqrMagnitude < 1e-8f) axis = upper.right;
            axis.Normalize();
            float now = Vector3.SignedAngle(upper.position - lower.position, end.position - lower.position, axis);
            float bent = Mathf.Acos(Mathf.Clamp((a * a + b * b - d * d) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg * Mathf.Sign(now);
            lower.rotation = Quaternion.AngleAxis(bent - now, axis) * lower.rotation;
            upper.rotation = Quaternion.FromToRotation(end.position - upper.position, goal - upper.position) * upper.rotation;
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
