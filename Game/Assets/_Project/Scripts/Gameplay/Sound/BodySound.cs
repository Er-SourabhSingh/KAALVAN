using Kaalvan.Data;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Player;
using UnityEngine;

namespace Kaalvan.Gameplay.Sound
{
    /// <summary>What the player hears of himself: each foot on the ground it really touches, and his breath.</summary>
    public sealed class BodySound : MonoBehaviour
    {
        private SoundSet _sounds;
        private Land _land;
        private PlayerMotor _motor;
        private PersonMoves _moves;
        private AudioSource _feet, _calm, _hard;
        private float _lastStride, _effort;

        /// <summary>0 to 1, from the heart.</summary>
        public float Fear { get; set; }
        public int Steps { get; private set; }

        public void Initialise(SoundSet sounds, Land land, PlayerMotor motor, PersonMoves moves)
        {
            _sounds = sounds;
            _land = land;
            _motor = motor;
            _moves = moves;
            _feet = gameObject.AddComponent<AudioSource>();
            _feet.playOnAwake = false;
            _feet.spatialBlend = 0f;
            _calm = ForestSound.Loop(gameObject, sounds.breathCalm, 0f);
            _hard = ForestSound.Loop(gameObject, sounds.breathHard, 0f);
        }

        private void Update()
        {
            if (_motor == null) return;
            float stride = _moves.Stride, speed = _motor.CurrentSpeed;
            bool left = stride < _lastStride, right = _lastStride < 0.5f && stride >= 0.5f;
            if ((left || right) && speed > 0.4f && _motor.Grounded) Step(speed);
            _lastStride = stride;

            // Running fills the lungs in about 12 seconds; rest empties them more slowly.
            _effort = Mathf.MoveTowards(_effort, speed > 4.5f ? 1f : speed > 2.6f ? 0.45f : 0f, Time.deltaTime / (speed > 2.6f ? 12f : 18f));
            float need = Mathf.Max(_effort, Mathf.InverseLerp(0.35f, 1f, Fear) * 0.8f);
            _hard.volume = Mathf.InverseLerp(0.3f, 1f, need) * 0.42f;
            _hard.pitch = Mathf.Lerp(0.85f, 1.12f, need);
            _calm.volume = Mathf.Clamp01(1f - need * 2f) * 0.05f;
        }

        private void Step(float speed)
        {
            Steps++;
            Vector3 p = _motor.Position;
            float loud = _motor.Crouching ? 0.12f : speed < 2.2f ? 0.26f : speed < 4f ? 0.42f : 0.6f;
            _feet.pitch = Random.Range(0.92f, 1.08f);
            _feet.PlayOneShot(SoundSet.Any(Under(p)), loud * Random.Range(0.8f, 1f));
            if (Random.value < 0.04f && GroundCover.At(_land, p.x, p.z).x > 0.4f) _feet.PlayOneShot(SoundSet.Any(_sounds.twig), loud);
        }

        private AudioClip[] Under(Vector3 p)
        {
            Vector4 cover = GroundCover.At(_land, p.x, p.z);
            if (cover.w > 0.5f) return _sounds.stepRock;
            return cover.x > cover.y && cover.x > cover.z ? _sounds.stepLeaves : _sounds.stepSoil;
        }
    }
}
