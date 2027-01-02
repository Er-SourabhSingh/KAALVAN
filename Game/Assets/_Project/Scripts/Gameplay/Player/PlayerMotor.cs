using Kaalvan.Core;
using Kaalvan.Data;
using Kaalvan.Gameplay.World;
using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>Moves the character. It receives intentions and never reads an input device.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour, IThreat
    {
        private const float StandHeight = 1.75f, CrouchHeight = 1.25f;
        private const float ClimbSpeed = 0.75f, HandReach = 0.95f, Chest = 0.24f;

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
        public bool Grounded => Tree != null || _controller.isGrounded;

        /// <summary>The tree he is on, or null.</summary>
        public Trunk Tree { get; private set; }
        /// <summary>Metres that his feet are above the foot of the tree.</summary>
        public float Climbed { get; private set; }
        /// <summary>He stands in the fork and has his hands free.</summary>
        public bool Perched => Tree != null && Climbed >= Tree.Perch - 0.02f;
        public float ClimbRate { get; private set; }
        /// <summary>Middle and half width of the built land. He cannot leave it.</summary>
        public Vector2 LandMiddle { get; set; }
        public float LandHalf { get; set; } = float.MaxValue;
        /// <summary>True while he pushes against the end of the land.</summary>
        public bool AtTheEnd { get; private set; }
        private float _round;
        /// <summary>He climbs down by himself until the stick is pushed up.</summary>
        public bool GoingDown { get; set; }
        /// <summary>Ground where he can stand if the game is opened again here.</summary>
        public Vector3 StandPlace => Tree == null ? transform.position : Tree.Foot + new Vector3(Mathf.Sin(_round), 0f, Mathf.Cos(_round)) * (Tree.RadiusAt(0.6f) + 0.45f);
        public bool Crouching { get; private set; }

        /// <summary>He lies on the ground. Pushing the stick makes him stand up.</summary>
        public bool Prone { get; private set; }

        public void LieDown(float yaw)
        {
            if (Tree != null) return;
            Prone = true;
            _horizontal = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public void StandUp() => Prone = false;

        /// <summary>With the gun at the shoulder he moves slowly and faces where he aims.</summary>
        public bool Aiming { get; set; }
        /// <summary>A starving man cannot run.</summary>
        public bool MayRun { get; set; } = true;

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

            if (Tree != null) { Climb(dt); return; }
            if (Prone)
            {
                if (!Aiming && _intent.Move.magnitude > 0.5f) StandUp();
                _intent.Move = Vector2.zero;
                _intent.Jump = false;
                _sinceJumpAsked = 10f;
            }
            bool grounded = _controller.isGrounded;
            _sinceGrounded = grounded ? 0f : _sinceGrounded + dt;

            if (_intent.Crouch != Crouching && (_intent.Crouch || RoomToStand()))
            {
                Crouching = _intent.Crouch;
                SetHeight(Crouching ? CrouchHeight : StandHeight);
            }
            MoveHorizontally(grounded, dt);
            StayOnTheLand();
            float fall = MoveVertically(grounded, dt);
            _sinceJumpAsked += dt; // after it was looked at: one long frame must not swallow the jump

            Vector3 before = transform.position;
            CollisionFlags hit = _controller.Move(_horizontal * dt + Vector3.up * fall);
            if ((hit & CollisionFlags.Above) != 0 && _vertical > 0f) _vertical = 0f;

            Vector3 moved = transform.position - before;
            moved.y = 0f;
            CurrentSpeed = moved.magnitude / dt;

            MakeNoise(dt);
            RecoverFromFall();
        }

        private void StayOnTheLand()
        {
            float x = transform.position.x - LandMiddle.x, z = transform.position.z - LandMiddle.y;
            AtTheEnd = false;
            if (Mathf.Abs(x) > LandHalf && x * _horizontal.x > 0f) { _horizontal.x = 0f; AtTheEnd = true; }
            if (Mathf.Abs(z) > LandHalf && z * _horizontal.z > 0f) { _horizontal.z = 0f; AtTheEnd = true; }
        }

        // ---------------------------------------------------------------- trees

        public Trunk TreeInReach => Tree == null && _controller.isGrounded ? Obstacles.TreeNear(transform.position, HandReach) : null;

        public bool TakeHold()
        {
            Trunk tree = TreeInReach;
            if (tree == null) return false;
            Vector3 gap = transform.position - tree.Middle(0.6f);
            _round = Mathf.Atan2(gap.x, gap.z);
            Tree = tree;
            Climbed = 0.15f;
            Crouching = Aiming = GoingDown = Prone = false;
            SetHeight(StandHeight);
            _controller.enabled = false;
            _horizontal = Vector3.zero;
            _vertical = 0f;
            return true;
        }

        /// <summary>Steps off at the bottom, or lets go.</summary>
        public void LetGo()
        {
            if (Tree == null) return;
            Tree = null;
            Crouching = false;
            _controller.enabled = true;
            _safePosition = transform.position;
        }

        private void Climb(float dt)
        {
            float push = _intent.Move.magnitude > 0.2f ? _intent.Move.y : 0f;
            if (push > 0f) GoingDown = false;
            if (GoingDown) push = -1f;
            if (Aiming) push = 0f;
            ClimbRate = Mathf.MoveTowards(ClimbRate, push * ClimbSpeed, 3f * dt);
            Climbed = Mathf.Min(Tree.Perch, Climbed + ClimbRate * dt);
            if (Climbed <= 0.02f && push < 0f) { LetGo(); return; }
            Climbed = Mathf.Max(0f, Climbed);
            Crouching = Perched;
            CurrentSpeed = 0f;
            // Up in the fork he leans with his back against the stem and faces where he looks; below it he hangs at its side.
            if (Perched) _round = Mathf.MoveTowardsAngle(_round * Mathf.Rad2Deg, _viewYaw, 260f * dt) * Mathf.Deg2Rad;
            else if (Mathf.Abs(_intent.Move.x) > 0.5f && _intent.Move.magnitude > 0.2f) _round -= _intent.Move.x * 0.9f * dt; // round the trunk
            Vector3 side = new Vector3(Mathf.Sin(_round), 0f, Mathf.Cos(_round));
            Vector3 p = Tree.Middle(Climbed + 0.9f) + side * (Tree.RadiusAt(Climbed + 0.9f) + (Perched ? 0.19f : Chest));
            p.y = Tree.Foot.y + Climbed;
            transform.position = Vector3.MoveTowards(transform.position, p, 2.6f * dt);
            Quaternion look = Perched ? Quaternion.Euler(0f, _viewYaw, 0f) : Quaternion.LookRotation(-side);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 320f * dt);
        }

        /// <summary>Moves the person at once, for a new start.</summary>
        public void PutAt(Vector3 point, float yaw)
        {
            Tree = null;
            Prone = false;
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
            float speed = _config.SpeedFor(_intent.Move.magnitude, _intent.Run && MayRun && !Aiming, Crouching || Aiming);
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
