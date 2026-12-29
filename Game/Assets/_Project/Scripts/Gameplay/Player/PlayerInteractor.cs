using System;
using System.Collections.Generic;
using Kaalvan.Core;
using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Finds the one object that the interaction button should use.</summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        private const float CheckInterval = 0.1f;

        private IReadOnlyList<IInteractable> _candidates;
        private Transform _view;
        private float _range;
        private float _timer;

        public IInteractable Current { get; private set; }
        public event Action<IInteractable> CurrentChanged;

        public void Initialise(IReadOnlyList<IInteractable> candidates, Transform view, float range)
        {
            _candidates = candidates;
            _view = view;
            _range = range;
        }

        public void InteractWithCurrent() => Current?.Interact();

        private void Update()
        {
            if (_candidates == null) return;
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = CheckInterval;

            IInteractable best = null;
            float bestAngle = float.MaxValue;
            for (int i = 0; i < _candidates.Count; i++)
            {
                Vector3 p = _candidates[i].Position;
                if ((p - transform.position).sqrMagnitude > _range * _range) continue;
                float angle = Vector3.Angle(_view.forward, p - _view.position);
                if (angle >= bestAngle) continue;
                bestAngle = angle;
                best = _candidates[i];
            }
            if (ReferenceEquals(best, Current)) return;
            Current = best;
            CurrentChanged?.Invoke(best);
        }
    }
}
