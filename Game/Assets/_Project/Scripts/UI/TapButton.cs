using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kaalvan.UI
{
    /// <summary>Acts when touched, not when released, so jumping feels immediate.</summary>
    public sealed class TapButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private static readonly Color Calm = new Color(1f, 0.98f, 0.92f, 0.95f), Bright = new Color(1f, 0.70f, 0.32f, 1f);

        private Image _image, _picture;
        private Color _normal;
        private bool _lit;

        public event Action Tapped;

        /// <summary>The picture is coloured while the thing is on.</summary>
        public bool Lit
        {
            get => _lit;
            set
            {
                _lit = value;
                if (_picture != null) _picture.color = value ? Bright : Calm;
            }
        }

        public string Icon { set { if (_picture != null) _picture.sprite = Icons.Get(value); } }

        public void Initialise(Image image, Image picture = null)
        {
            _image = image;
            _picture = picture;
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
