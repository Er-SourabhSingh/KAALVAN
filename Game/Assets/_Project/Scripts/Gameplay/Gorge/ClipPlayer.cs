using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>Plays one looping animation without an Animator Controller asset.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class ClipPlayer : MonoBehaviour
    {
        private PlayableGraph _graph;

        public void Play(AnimationClip clip)
        {
            if (_graph.IsValid()) _graph.Destroy();
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            AnimationPlayableUtilities.PlayClip(animator, clip, out _graph);
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
