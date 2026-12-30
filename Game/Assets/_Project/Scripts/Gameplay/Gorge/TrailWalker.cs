using System.Collections.Generic;
using Kaalvan.Core;
using UnityEngine;

namespace Kaalvan.Gameplay.Gorge
{
    /// <summary>Moves an animal along the trail at the exact speed of its walk animation, so the feet stay planted.</summary>
    public sealed class TrailWalker : MonoBehaviour, IThreat
    {
        private const float BodyLength = 1.1f;

        private Land _land;
        private Vector3[] _path;
        private float _speed, _along;
        private int _way = 1;

        /// <summary>Metres walked from the start of the path.</summary>
        public float Along => _along;

        public Vector3 Position => transform.position;
        public Vector3 ChestPosition => transform.position + Vector3.up * 0.65f;
        public Transform Root => transform;
        public float CurrentSpeed => _speed;

        public void Initialise(Land land, IReadOnlyList<Vector3> path, float speed, float start)
        {
            _land = land;
            _path = new Vector3[path.Count];
            for (int i = 0; i < _path.Length; i++) _path[i] = path[i];
            _speed = speed;
            _along = start;
            Place();
        }

        public void Restart(float along)
        {
            _along = along;
            Place();
        }

        private void Update()
        {
            if (_path == null) return;
            _along += _speed * _way * Time.deltaTime;
            float end = _path.Length - 4f;
            if (_along > end || _along < 3f)
            {
                _along = Mathf.Clamp(_along, 3f, end);
                _way = -_way; // the turn itself has no animation yet; it happens out of sight, at the ends
            }
            Place();
        }

        private void Place()
        {
            Vector3 front = At(_along + _way * BodyLength / 2f), back = At(_along - _way * BodyLength / 2f);
            Vector3 middle = (front + back) / 2f;
            transform.SetPositionAndRotation(middle, Quaternion.LookRotation(front - back, Vector3.up));
        }

        private Vector3 At(float metres)
        {
            // An average over a metre removes the corners of the path.
            Vector3 sum = Vector3.zero;
            for (int k = -2; k <= 2; k++)
            {
                float t = Mathf.Clamp(metres + k * 0.5f, 0f, _path.Length - 1.001f);
                int i = (int)t;
                sum += Vector3.Lerp(_path[i], _path[i + 1], t - i);
            }
            sum /= 5f;
            sum.y = _land.Height(sum.x, sum.z);
            return sum;
        }
    }
}
