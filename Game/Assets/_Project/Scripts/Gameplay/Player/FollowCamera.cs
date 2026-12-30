using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Simple third-person camera for the prototype. M2 replaces it with Cinemachine.</summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private float distance = 3.8f;
        [SerializeField] private float height = 1.55f;
        [SerializeField] private float shoulder = 0.35f;
        [SerializeField] private float radius = 0.25f;
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 60f;

        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private Transform _target;
        private float _pitch = 12f;
        private float _currentDistance;
        private float _sunk;

        public float Yaw { get; private set; }
        public float Pitch => _pitch;

        /// <summary>Less than 1 while looking over the sights.</summary>
        public float TurnFactor { get; set; } = 1f;

        /// <summary>The camera sinks with a crouching player.</summary>
        public bool Lowered { get; set; }

        public void Follow(Transform target, float yaw)
        {
            _target = target;
            _currentDistance = distance;
            Yaw = yaw;
            _pitch = 12f;
        }

        /// <summary>x turns right, y looks up.</summary>
        public void Rotate(Vector2 degrees)
        {
            degrees *= TurnFactor;
            Yaw = Mathf.Repeat(Yaw + degrees.x, 360f);
            _pitch = Mathf.Clamp(_pitch - degrees.y, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            Quaternion rotation = Quaternion.Euler(_pitch, Yaw, 0f);
            _sunk = Mathf.MoveTowards(_sunk, Lowered ? 0.5f : 0f, 1.6f * Time.deltaTime);
            Vector3 pivot = _target.position + Vector3.up * (height - _sunk);
            Vector3 focus = pivot + rotation * Vector3.right * Clear(pivot, rotation * Vector3.right, shoulder);
            float free = Clear(focus, rotation * Vector3.back, distance);
            // Move in at once so walls are never seen from inside; move out gently.
            _currentDistance = free < _currentDistance
                ? free : Mathf.MoveTowards(_currentDistance, free, 6f * Time.deltaTime);
            transform.SetPositionAndRotation(focus + rotation * Vector3.back * _currentDistance, rotation);
        }

        private float Clear(Vector3 from, Vector3 direction, float wanted)
        {
            int count = Physics.SphereCastNonAlloc(from, radius, direction, _hits, wanted,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = wanted;
            for (int i = 0; i < count; i++)
                if (!_hits[i].transform.IsChildOf(_target)) best = Mathf.Min(best, _hits[i].distance);
            return best;
        }
    }
}
