using System;
using Kaalvan.Gameplay.Player;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>Animates the barking deer from what its brain does, and sets its four feet on the slope.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class KakarMoves : MonoBehaviour
    {
        public static readonly string[] Names = { "Graze", "Stand", "Alert", "Bark", "Walk", "Run" };
        private const int Graze = 0, Stand = 1, Alert = 2, Bark = 3, Walk = 4, Run = 5;
        private const float WalkMade = 0.7f, RunMade = 7f, MaxStep = 0.16f;

        private readonly float[] _weights = new float[6];
        private readonly float[] _times = new float[6];
        private readonly Leg[] _legs = new Leg[4];
        private KakarBrain _brain;
        private Func<float, float, float> _ground;
        private AnimationClip[] _clips;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable[] _players;

        private struct Leg { public Transform Upper, Lower, Cannon; }

        public void Initialise(KakarBrain brain, AnimationClip[] clips, Func<float, float, float> groundHeight)
        {
            _brain = brain;
            _clips = clips;
            _ground = groundHeight;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            _graph = PlayableGraph.Create("Kakar");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, clips.Length);
            _players = new AnimationClipPlayable[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                _players[i] = AnimationClipPlayable.Create(_graph, clips[i]);
                _players[i].SetSpeed(0d);
                _graph.Connect(_players[i], 0, _mixer, i);
            }
            AnimationPlayableOutput.Create(_graph, "Kakar", animator).SetSourcePlayable(_mixer);
            _graph.Play();
            _weights[Graze] = 1f;
            _times[Bark] = 9f;
            _brain.Barked += StartBark;
            for (int i = 0; i < 4; i++)
            {
                string side = i % 2 == 0 ? ".L" : ".R";
                _legs[i] = i < 2
                    ? new Leg { Upper = Find("humerus" + side), Lower = Find("radius" + side), Cannon = Find("metacarpal" + side) }
                    : new Leg { Upper = Find("femur" + side), Lower = Find("tibia" + side), Cannon = Find("metatarsal" + side) };
            }
        }

        private void StartBark() => _times[Bark] = 0f;

        private Transform Find(string bone)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>()) if (t.name == bone) return t;
            throw new InvalidOperationException("The deer has no bone called " + bone);
        }

        private int Wanted()
        {
            if (_brain.Speed > 2f) return Run;
            if (_brain.Speed > 0.12f) return Walk;
            if (_times[Bark] < _clips[Bark].length) return Bark;
            return _brain.State == KakarState.Alert || _brain.State == KakarState.Flee ? Alert : _brain.State == KakarState.Graze ? Graze : Stand;
        }

        private void Update()
        {
            if (_brain == null) return;
            float dt = Time.deltaTime, sum = 0f;
            int wanted = Wanted();
            // The head comes up fast when it is startled, and goes down slowly.
            float quick = wanted == Bark ? 14f : wanted == Alert || wanted == Run ? 6f : 2.2f;
            for (int i = 0; i < 6; i++)
            {
                _weights[i] = Mathf.MoveTowards(_weights[i], i == wanted ? 1f : 0f, quick * dt);
                sum += _weights[i];
                _times[i] += dt * (i == Walk ? _brain.Speed / WalkMade : i == Run ? _brain.Speed / RunMade : 1f);
            }
            for (int i = 0; i < 6; i++)
            {
                _mixer.SetInputWeight(i, _weights[i] / Mathf.Max(sum, 0.001f));
                _players[i].SetTime(i == Bark ? Mathf.Min(_times[i], _clips[i].length) : Mathf.Repeat(_times[i], _clips[i].length));
            }
        }

        private void LateUpdate()
        {
            if (_brain == null || _weights[Run] > 0.9f) return; // at a gallop nobody sees the difference
            foreach (Leg leg in _legs)
            {
                Vector3 under = transform.InverseTransformPoint(leg.Cannon.position);
                under.y = 0f;
                under = transform.TransformPoint(under);
                float move = Mathf.Clamp(_ground(under.x, under.z) - under.y, -MaxStep, MaxStep) * (1f - _weights[Run]);
                Quaternion turn = leg.Cannon.rotation;
                PersonMoves.Reach(leg.Upper, leg.Lower, leg.Cannon, leg.Cannon.position + Vector3.up * move);
                leg.Cannon.rotation = turn;
            }
        }

        private void OnDestroy()
        {
            if (_brain != null) _brain.Barked -= StartBark;
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
