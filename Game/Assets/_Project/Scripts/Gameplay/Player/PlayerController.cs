using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Connects input, camera and motor.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerController : MonoBehaviour
    {
        private PlayerInputReader _input;
        private PlayerMotor _motor;
        private FollowCamera _camera;

        public void Initialise(PlayerInputReader input, PlayerMotor motor, FollowCamera followCamera)
        {
            _input = input;
            _motor = motor;
            _camera = followCamera;
        }

        private void Update()
        {
            if (_motor == null || Time.timeScale <= 0f) return;
            _camera.Rotate(_input.ConsumeLook());
            _camera.Lowered = _motor.Crouching || _motor.Prone;
            _motor.SetIntent(_input.ReadIntent(), _camera.Yaw);
        }
    }
}
