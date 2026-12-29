using Kaalvan.Data;
using Kaalvan.Gameplay.World;
using UnityEngine;

namespace Kaalvan.Gameplay.Animals
{
    /// <summary>Placeholder deer from simple shapes. Head and legs show what it is doing.</summary>
    public sealed class DeerVisual : MonoBehaviour
    {
        private readonly Transform[] _legs = new Transform[4];
        private DeerBrain _brain;
        private Transform _neck, _tail;
        private float _phase, _neckAngle;

        public void Initialise(DeerBrain brain, ForestPalette palette, bool stag)
        {
            _brain = brain;
            transform.localScale = Vector3.one * (stag ? 1.12f : Random.Range(0.88f, 1f));

            ShapeModel.Part(PrimitiveType.Capsule, transform, new Vector3(0f, 0.86f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.36f, 0.52f, 0.42f), palette.deerCoat);
            ShapeModel.Part(PrimitiveType.Capsule, transform, new Vector3(0f, 0.75f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.28f, 0.44f, 0.3f), palette.deerPale);
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var spot = new Vector3(side * 0.165f, 0.9f + (i % 3) * 0.05f, -0.36f + i * 0.052f);
                ShapeModel.Part(PrimitiveType.Sphere, transform, spot, Vector3.zero, Vector3.one * 0.045f, palette.deerPale);
            }

            _neck = new GameObject("Neck").transform;
            _neck.SetParent(transform, false);
            _neck.localPosition = new Vector3(0f, 0.98f, 0.42f);
            ShapeModel.Part(PrimitiveType.Capsule, _neck, new Vector3(0f, 0.24f, 0f), Vector3.zero, new Vector3(0.17f, 0.3f, 0.19f), palette.deerCoat);
            ShapeModel.Part(PrimitiveType.Capsule, _neck, new Vector3(0f, 0.5f, 0.1f), new Vector3(75f, 0f, 0f), new Vector3(0.14f, 0.18f, 0.15f), palette.deerCoat);
            ShapeModel.Part(PrimitiveType.Sphere, _neck, new Vector3(0f, 0.46f, 0.28f), Vector3.zero, Vector3.one * 0.07f, palette.dark);
            for (int side = -1; side <= 1; side += 2)
            {
                ShapeModel.Part(PrimitiveType.Sphere, _neck, new Vector3(side * 0.13f, 0.58f, 0f), new Vector3(0f, 0f, side * -35f), new Vector3(0.14f, 0.07f, 0.04f), palette.deerCoat);
                if (!stag) continue;
                ShapeModel.Part(PrimitiveType.Capsule, _neck, new Vector3(side * 0.12f, 0.8f, -0.05f), new Vector3(-15f, 0f, side * -20f), new Vector3(0.03f, 0.24f, 0.03f), palette.bark);
                ShapeModel.Part(PrimitiveType.Capsule, _neck, new Vector3(side * 0.13f, 0.76f, 0.06f), new Vector3(50f, 0f, side * -15f), new Vector3(0.025f, 0.11f, 0.025f), palette.bark);
            }

            for (int i = 0; i < 4; i++)
                _legs[i] = ShapeModel.Limb(transform, new Vector3(i % 2 == 0 ? -0.12f : 0.12f, 0.8f, i < 2 ? 0.36f : -0.36f), 0.8f, 0.075f, palette.deerCoat);
            _tail = ShapeModel.Limb(transform, new Vector3(0f, 0.98f, -0.5f), 0.2f, 0.07f, palette.deerPale);
        }

        private void Update()
        {
            if (_brain == null) return;
            float dt = Time.deltaTime;
            bool running = _brain.State == DeerState.Flee;
            float neck = _brain.State == DeerState.Graze ? 118f : running ? 38f : _brain.State == DeerState.Walk ? 30f : 5f;
            _neckAngle = Mathf.MoveTowards(_neckAngle, neck, (neck < _neckAngle ? 260f : 80f) * dt);
            _neck.localRotation = Quaternion.Euler(_neckAngle, 0f, 0f);
            _tail.localRotation = Quaternion.Euler(running ? 150f : 20f, 0f, 0f);

            _phase += _brain.Speed * (running ? 1.3f : 4f) * dt;
            float swing = Mathf.Clamp(_brain.Speed * 18f, 0f, running ? 48f : 22f);
            for (int i = 0; i < 4; i++)
            {
                // Walking moves diagonal legs together; running moves front and back pairs.
                float offset = running ? (i < 2 ? 0f : 2.4f) : (i == 0 || i == 3 ? 0f : Mathf.PI);
                _legs[i].localRotation = Quaternion.Euler(Mathf.Sin(_phase + offset) * swing, 0f, 0f);
            }
        }
    }
}
