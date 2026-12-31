using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>Animates the barking deer from what its brain does, and sets its four feet on the slope.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class KakarMoves : MonoBehaviour
    {
        public static readonly string[] Names = { "Graze", "Stand", "Alert", "Bark", "Walk", "Run", "Fall" };
        private const int Graze = 0, Stand = 1, Alert = 2, Bark = 3, Walk = 4, Run = 5, Fall = 6;
        private const float WalkMade = 0.7f, RunMade = 7f, MaxStep = 0.16f;

        private readonly float[] _weights = new float[7];
        private readonly float[] _times = new float[7];
        private FourLegs _legs;
        private KakarBrain _brain;
        private AnimationClip[] _clips;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable[] _players;

        public void Initialise(KakarBrain brain, AnimationClip[] clips, Func<float, float, float> groundHeight)
        {
            _brain = brain;
            _clips = clips;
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
            _legs = new FourLegs(transform, groundHeight);
        }

        private void StartBark() => _times[Bark] = 0f;

        private int Wanted()
        {
            if (_brain.Dead) return Fall;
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
            if (_brain.Dead) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(transform.forward, Vector3.up), dt);
            float quick = wanted == Fall ? 9f : wanted == Bark ? 14f : wanted == Alert || wanted == Run ? 6f : 2.2f;
            for (int i = 0; i < 7; i++)
            {
                _weights[i] = Mathf.MoveTowards(_weights[i], i == wanted ? 1f : 0f, quick * dt);
                sum += _weights[i];
                _times[i] += dt * (i == Walk ? _brain.Speed / WalkMade : i == Run ? _brain.Speed / RunMade : i == Fall && !_brain.Dead ? 0f : 1f);
            }
            for (int i = 0; i < 7; i++)
            {
                _mixer.SetInputWeight(i, _weights[i] / Mathf.Max(sum, 0.001f));
                _players[i].SetTime(i == Bark || i == Fall ? Mathf.Min(_times[i], _clips[i].length - 0.001f) : Mathf.Repeat(_times[i], _clips[i].length));
            }
        }

        private void LateUpdate()
        {
            if (_brain == null || _brain.Dead || _weights[Run] > 0.9f) return; // at a gallop nobody sees the difference
            _legs.Fit(MaxStep, 1f - _weights[Run]);
        }

        private void OnDestroy()
        {
            if (_brain != null) _brain.Barked -= StartBark;
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
