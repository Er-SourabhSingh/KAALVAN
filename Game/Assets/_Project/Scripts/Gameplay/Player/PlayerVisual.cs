using Kaalvan.Data;
using Kaalvan.Gameplay.World;
using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Placeholder person whose arms and legs swing with real movement speed.</summary>
    public sealed class PlayerVisual : MonoBehaviour
    {
        private PlayerMotor _motor;
        private Transform _body, _legL, _legR, _armL, _armR;
        private float _phase, _swing;

        public void Initialise(PlayerMotor motor, ForestPalette palette)
        {
            _motor = motor;
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            ShapeModel.Part(PrimitiveType.Capsule, _body, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.42f, 0.36f, 0.28f), palette.jacket);
            ShapeModel.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 1.62f, 0f), Vector3.zero, new Vector3(0.22f, 0.26f, 0.24f), palette.skin);
            ShapeModel.Part(PrimitiveType.Sphere, _body, new Vector3(0f, 1.7f, -0.02f), Vector3.zero, new Vector3(0.25f, 0.17f, 0.27f), palette.dark);
            ShapeModel.Part(PrimitiveType.Capsule, _body, new Vector3(0f, 1.47f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.12f, 0.16f, 0.2f), palette.deerPale);
            ShapeModel.Part(PrimitiveType.Cube, _body, new Vector3(0f, 1.2f, -0.24f), Vector3.zero, new Vector3(0.34f, 0.44f, 0.18f), palette.trousers);
            _legL = ShapeModel.Limb(_body, new Vector3(-0.1f, 0.88f, 0f), 0.86f, 0.17f, palette.trousers);
            _legR = ShapeModel.Limb(_body, new Vector3(0.1f, 0.88f, 0f), 0.86f, 0.17f, palette.trousers);
            _armL = ShapeModel.Limb(_body, new Vector3(-0.27f, 1.42f, 0f), 0.62f, 0.12f, palette.jacket);
            _armR = ShapeModel.Limb(_body, new Vector3(0.27f, 1.42f, 0f), 0.62f, 0.12f, palette.jacket);
        }

        private void Update()
        {
            if (_motor == null) return;
            float speed = _motor.CurrentSpeed;
            float wanted = _motor.Grounded ? Mathf.Clamp(speed * 11f, 0f, 48f) : 25f;
            _swing = Mathf.MoveTowards(_swing, wanted, 220f * Time.deltaTime);
            _phase += (1.5f + speed * 1.9f) * Time.deltaTime;
            float s = Mathf.Sin(_phase) * _swing;
            _legL.localRotation = Quaternion.Euler(s, 0f, 0f);
            _legR.localRotation = Quaternion.Euler(-s, 0f, 0f);
            _armL.localRotation = Quaternion.Euler(-s * 0.7f, 0f, -6f);
            _armR.localRotation = Quaternion.Euler(s * 0.7f, 0f, 6f);
            _body.localPosition = Vector3.up * Mathf.Abs(Mathf.Cos(_phase)) * _swing * 0.0008f;
            _body.localRotation = Quaternion.Euler(Mathf.Clamp(speed * 1.6f, 0f, 9f), 0f, 0f);
        }
    }
}
