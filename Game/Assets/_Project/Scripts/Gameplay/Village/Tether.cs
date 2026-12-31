using UnityEngine;

namespace Kaalvan.Gameplay.Village
{
    /// <summary>The rope from an animal's neck to a peg in the ground.</summary>
    public sealed class Tether : MonoBehaviour
    {
        private const int Points = 7;
        private Transform _neck;
        private Vector3 _peg;
        private LineRenderer _rope;
        private float _below;

        public void Initialise(Transform neck, float below, Vector3 peg, Material rope)
        {
            _neck = neck;
            _below = below;
            _peg = peg;
            _rope = new GameObject("Rope").AddComponent<LineRenderer>();
            _rope.transform.SetParent(transform.parent, false);
            _rope.sharedMaterial = rope;
            _rope.widthMultiplier = 0.018f;
            _rope.positionCount = Points;
            _rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void LateUpdate()
        {
            if (_neck == null) return;
            Vector3 from = _neck.position - Vector3.up * _below;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                Vector3 p = Vector3.Lerp(from, _peg, t) - Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.28f);
                p.y = Mathf.Max(p.y, _peg.y - 0.02f);
                _rope.SetPosition(i, p);
            }
        }
    }
}
