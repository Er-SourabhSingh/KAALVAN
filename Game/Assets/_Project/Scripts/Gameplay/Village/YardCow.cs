using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Kaalvan.Gameplay.Village
{
    /// <summary>A cow tied in the yard. She eats, lifts her head, chews and drives flies away; nothing else.</summary>
    public sealed class YardCow : MonoBehaviour
    {
        /// <summary>The model is made at half size (cow.py).</summary>
        public const float Size = 2f;
        public static readonly string[] Moves = { "Stand", "Eat" };

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private float _eats, _wanted, _next;
        private Transform _neck;
        private LineRenderer _rope;
        private Vector3 _peg;

        public void Initialise(AnimationClip[] moves, Vector3 peg, Material rope, float start)
        {
            Animator animator = TryGetComponent(out Animator a) ? a : gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            _graph = PlayableGraph.Create("Cow");
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            for (int i = 0; i < 2; i++)
            {
                AnimationClipPlayable clip = AnimationClipPlayable.Create(_graph, moves[i]);
                clip.SetTime(start);
                _graph.Connect(clip, 0, _mixer, i);
            }
            AnimationPlayableOutput.Create(_graph, "Cow", animator).SetSourcePlayable(_mixer);
            _graph.Play();
            _wanted = _eats = start > 3f ? 1f : 0f;
            _next = 6f + start;
            _peg = peg;
            foreach (Transform t in GetComponentsInChildren<Transform>()) if (t.name == "neck2") _neck = t;
            _rope = new GameObject("Rope").AddComponent<LineRenderer>();
            _rope.transform.SetParent(transform.parent, false);
            _rope.sharedMaterial = rope;
            _rope.widthMultiplier = 0.018f;
            _rope.positionCount = 7;
            _rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Update()
        {
            if (_neck == null) return;
            if ((_next -= Time.deltaTime) < 0f)
            {
                _wanted = 1f - _wanted;
                _next = Random.Range(12f, 30f);
            }
            _eats = Mathf.MoveTowards(_eats, _wanted, Time.deltaTime / 1.6f);
            float e = Mathf.SmoothStep(0f, 1f, _eats);
            _mixer.SetInputWeight(0, 1f - e);
            _mixer.SetInputWeight(1, e);
        }

        private void LateUpdate()
        {
            if (_neck == null) return;
            Vector3 from = _neck.position - Vector3.up * 0.10f;
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                Vector3 p = Vector3.Lerp(from, _peg, t) - Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.28f);
                p.y = Mathf.Max(p.y, _peg.y - 0.02f);
                _rope.SetPosition(i, p);
            }
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
