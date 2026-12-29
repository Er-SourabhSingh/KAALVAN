using Kaalvan.Gameplay.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Kaalvan.UI
{
    /// <summary>Dragging on the right side turns the camera. Uses physical distance, not pixels.</summary>
    public sealed class TouchLook : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        private const int NoFinger = int.MinValue;
        private const float DegreesPerDp = 0.25f;

        private PlayerInputReader _input;
        private int _finger = NoFinger;

        public float Sensitivity { get; set; } = 1f;

        public void Initialise(PlayerInputReader input) => _input = input;
        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        public void OnPointerDown(PointerEventData data)
        {
            if (_finger == NoFinger) _finger = data.pointerId;
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != _finger) return;
            float dpi = Screen.dpi > 1f ? Screen.dpi : 160f;
            _input.AddLook(data.delta * (160f / dpi) * DegreesPerDp * Sensitivity);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == _finger) Release();
        }

        public void Release() => _finger = NoFinger;
    }
}
