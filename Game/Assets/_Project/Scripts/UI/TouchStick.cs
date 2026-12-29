using Kaalvan.Gameplay.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Kaalvan.UI
{
    /// <summary>Joystick that waits, faint, in the corner and moves to where the thumb lands. It follows only the finger that started it.</summary>
    public sealed class TouchStick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        private const int NoFinger = int.MinValue;
        private const float IdleAlpha = 0.45f;
        private static readonly Vector2 Home = new Vector2(260f, 240f); // from the lower-left corner

        private PlayerInputReader _input;
        private RectTransform _area, _ring, _knob;
        private CanvasGroup _look;
        private Vector2 _start;
        private float _radius;
        private int _finger = NoFinger;

        public void Initialise(PlayerInputReader input, RectTransform ring, RectTransform knob, float radius)
        {
            _input = input;
            _area = (RectTransform)transform;
            _ring = ring;
            _knob = knob;
            _radius = radius;
            _look = _ring.gameObject.AddComponent<CanvasGroup>();
            _look.blocksRaycasts = false;
            Rest();
        }

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

        public void OnPointerDown(PointerEventData data)
        {
            if (_finger != NoFinger) return;
            _finger = data.pointerId;
            _start = ToLocal(data);
            _ring.localPosition = _start;
            _knob.localPosition = Vector3.zero;
            _look.alpha = 1f;
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != _finger) return;
            Vector2 offset = Vector2.ClampMagnitude(ToLocal(data) - _start, _radius);
            _knob.localPosition = offset;
            _input.SetStick(offset / _radius);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == _finger) Release();
        }

        public void Release()
        {
            _finger = NoFinger;
            Rest();
            if (_input != null) _input.SetStick(Vector2.zero);
        }

        /// <summary>The screen size is known only after layout, and changes when the phone turns.</summary>
        private void OnRectTransformDimensionsChange()
        {
            if (_finger == NoFinger) Rest();
        }

        private void Rest()
        {
            if (_look == null) return;
            _ring.localPosition = _area.rect.min + Home;
            _knob.localPosition = Vector3.zero;
            _look.alpha = IdleAlpha;
        }

        private Vector2 ToLocal(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, data.position, data.pressEventCamera, out Vector2 p);
            return p;
        }
    }
}
