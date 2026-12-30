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
        private float _speed, _crouch, _stride, _rest, _sink;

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
            _legs[0] = new Leg { Thigh = Find("thigh_l"), Calf = Find("calf_l"), Foot = Find("foot_l") };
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
            float dt = Time.deltaTime, root = transform.position.y, lowest = 0f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 foot = _legs[i].Foot.position;
                float wanted = _motor.Grounded ? Mathf.Clamp(_ground(foot.x, foot.z) - root, -MaxStep, MaxStep) : 0f;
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
