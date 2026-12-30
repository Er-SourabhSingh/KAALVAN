using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Kaalvan.Gameplay.Animals
{
    public enum TigressMove { Walk, Stand, Run, Threat, Leap, Lie, Dead }

    /// <summary>Blends the tigress's movements. Walking and running take their time from the speed, so the feet do not slide.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class TigressMoves : MonoBehaviour
    {
        public static readonly string[] Names = Enum.GetNames(typeof(TigressMove));
        public const float WalkMade = 0.85f, RunMade = 9f;

        private readonly float[] _weights = new float[7];
        private readonly float[] _times = new float[7];
        private AnimationClip[] _clips;
        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable[] _players;
        private FourLegs _legs;

        public TigressMove Move { get; private set; }
        public float Speed { get; set; }

        /// <summary>Off on the rock, where the ground below is not what she lies on.</summary>
        public bool FitFeet { get; set; } = true;

        public void Initialise(AnimationClip[] clips, Func<float, float, float> ground)
        {
            _clips = clips;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // the bones also decide where a bullet hits
            _graph = PlayableGraph.Create("Tigress");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mixer = AnimationMixerPlayable.Create(_graph, clips.Length);
            _players = new AnimationClipPlayable[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                _players[i] = AnimationClipPlayable.Create(_graph, clips[i]);
                _players[i].SetSpeed(0d);
                _graph.Connect(_players[i], 0, _mixer, i);
            }
            AnimationPlayableOutput.Create(_graph, "Tigress", animator).SetSourcePlayable(_mixer);
            _graph.Play();
            _legs = new FourLegs(transform, ground);
            _weights[0] = 1f;
        }

        public void Play(TigressMove move)
        {
            if (move == Move) return;
            Move = move;
            if (move == TigressMove.Leap || move == TigressMove.Dead) _times[(int)move] = 0f;
        }

        private static bool Once(int i) => i == (int)TigressMove.Leap || i == (int)TigressMove.Dead;

        private void Update()
        {
            if (_clips == null) return;
            float dt = Time.deltaTime, sum = 0f;
            for (int i = 0; i < _clips.Length; i++)
            {
                _weights[i] = Mathf.MoveTowards(_weights[i], i == (int)Move ? 1f : 0f, (Once(i) ? 8f : 3.5f) * dt);
                sum += _weights[i];
                _times[i] += dt * (i == (int)TigressMove.Walk ? Speed / WalkMade : i == (int)TigressMove.Run ? Speed / RunMade : 1f);
            }
            for (int i = 0; i < _clips.Length; i++)
            {
                _mixer.SetInputWeight(i, _weights[i] / Mathf.Max(sum, 0.001f));
                _players[i].SetTime(Once(i) ? Mathf.Min(_times[i], _clips[i].length - 0.001f) : Mathf.Repeat(_times[i], _clips[i].length));
            }
        }

        private void LateUpdate()
        {
            if (_clips != null && FitFeet && _weights[(int)TigressMove.Run] < 0.9f) _legs.Fit(0.25f, 1f - _weights[(int)TigressMove.Run]);
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
