using Kaalvan.Core;
using Kaalvan.Data;
using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Moves the character. It receives intentions and never reads an input device.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour, IThreat
    {
        private const float StandHeight = 1.75f, CrouchHeight = 1.25f;

        private PlayerMovementConfig _config;
        private CharacterController _controller;
        private PlayerIntent _intent;
        private Vector3 _horizontal;
        private Vector3 _safePosition;
        private float _vertical;
        private float _viewYaw;
        private float _sinceGrounded;
        private float _sinceJumpAsked = 10f;
        private float _noiseTimer;

        public Vector3 Position => transform.position;
        public Vector3 ChestPosition => transform.position + Vector3.up * (Crouching ? 0.8f : 1.2f);
        public Transform Root => transform;

        /// <summary>Below this height the player is put back on the last safe ground.</summary>
        public float FallLimit { get; set; } = -30f;

        public float CurrentSpeed { get; private set; }
        public bool Grounded => _controller.isGrounded;
        public bool Crouching { get; private set; }

        /// <summary>With the gun at the shoulder he moves slowly and faces where he aims.</summary>
        public bool Aiming { get; set; }

        public void Initialise(PlayerMovementConfig config)
        {
            _config = config;
            _controller = GetComponent<CharacterController>();
            _controller.radius = 0.3f;
            SetHeight(StandHeight);
            _controller.slopeLimit = 45f;
            _controller.stepOffset = 0.35f;
            _controller.minMoveDistance = 0f;
            _safePosition = transform.position;
        }

        public void SetIntent(PlayerIntent intent, float viewYaw)
        {
            _intent = intent;
            _viewYaw = viewYaw;
            if (intent.Jump) _sinceJumpAsked = 0f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_config == null || dt <= 0f) return;

            bool grounded = _controller.isGrounded;
            _sinceGrounded = grounded ? 0f : _sinceGrounded + dt;
            _sinceJumpAsked += dt;

            if (_intent.Crouch != Crouching && (_intent.Crouch || RoomToStand()))
            {
                Crouching = _intent.Crouch;
                SetHeight(Crouching ? CrouchHeight : StandHeight);
            }
            MoveHorizontally(grounded, dt);
            float fall = MoveVertically(grounded, dt);

            Vector3 before = transform.position;
            CollisionFlags hit = _controller.Move(_horizontal * dt + Vector3.up * fall);
            if ((hit & CollisionFlags.Above) != 0 && _vertical > 0f) _vertical = 0f;

            Vector3 moved = transform.position - before;
            moved.y = 0f;
            CurrentSpeed = moved.magnitude / dt;

            MakeNoise(dt);
            RecoverFromFall();
        }

        /// <summary>Moves the person at once, for a new start.</summary>
        public void PutAt(Vector3 point, float yaw)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(point, Quaternion.Euler(0f, yaw, 0f));
            _controller.enabled = true;
            _safePosition = point;
            _horizontal = Vector3.zero;
            _vertical = 0f;
        }

        private void SetHeight(float height)
        {
            _controller.height = height;
            _controller.center = Vector3.up * (height * 0.5f);
        }

        private bool RoomToStand()
        {
            Vector3 head = transform.position + Vector3.up * (CrouchHeight - _controller.radius + 0.02f);
            return !Physics.SphereCast(head, _controller.radius * 0.9f, Vector3.up, out _, StandHeight - CrouchHeight, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void MoveHorizontally(bool grounded, float dt)
        {
            float speed = _config.SpeedFor(_intent.Move.magnitude, _intent.Run && !Aiming, Crouching || Aiming);
            Vector3 direction = Quaternion.Euler(0f, _viewYaw, 0f) *
                                new Vector3(_intent.Move.x, 0f, _intent.Move.y).normalized;
            Vector3 target = direction * speed;
            float rate = speed > 0f ? _config.acceleration : _config.deceleration;
            if (!grounded) rate *= _config.airControl;
            _horizontal = Vector3.MoveTowards(_horizontal, target, rate * dt);

            if (Aiming)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, _viewYaw, 0f), _config.turnSpeed * dt);
            else if (speed > 0f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), _config.turnSpeed * dt);
        }

        /// <summary>Returns the vertical distance for this frame. Averaging start and end speed keeps
        /// the jump height equal at every frame rate.</summary>
        private float MoveVertically(bool grounded, float dt)
        {
            if (grounded && _vertical < 0f) _vertical = -3f;
            if (_sinceJumpAsked <= _config.jumpBuffer && _sinceGrounded <= _config.coyoteTime && _vertical <= 0f)
            {
                _vertical = Mathf.Sqrt(-2f * _config.gravity * _config.jumpHeight);
                _sinceJumpAsked = 10f;
                _sinceGrounded = 10f;
            }
            float start = _vertical;
            _vertical = Mathf.Max(_vertical + _config.gravity * dt, -40f);
            return (start + _vertical) * 0.5f * dt;
        }

        private void MakeNoise(float dt)
        {
            _noiseTimer -= dt;
            if (_noiseTimer > 0f || !_controller.isGrounded) return;
            _noiseTimer = _config.noiseInterval;
            NoiseSystem.Emit(transform.position, _config.NoiseFor(CurrentSpeed, Crouching));
            _safePosition = transform.position;
        }

        private void RecoverFromFall()
        {
            if (transform.position.y > FallLimit) return;
            _controller.enabled = false;
            transform.position = _safePosition + Vector3.up * 0.5f;
            _controller.enabled = true;
            _horizontal = Vector3.zero;
            _vertical = 0f;
        }
    }
}
