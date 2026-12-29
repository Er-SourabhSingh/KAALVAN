using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Acts when touched, not when released, so jumping feels immediate.</summary>
    public sealed class TapButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private Image _image;
        private Color _normal;

        public event Action Tapped;

        public void Initialise(Image image)
        {
            _image = image;
            _normal = image.color;
        }

        public void OnPointerDown(PointerEventData data)
        {
            _image.color = new Color(1f, 1f, 1f, 0.75f);
            Tapped?.Invoke();
        }

        public void OnPointerUp(PointerEventData data) => _image.color = _normal;

        private void OnDisable()
        {
            if (_image != null) _image.color = _normal;
        }
    }
}
