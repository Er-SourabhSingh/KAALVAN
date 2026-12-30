using UnityEngine;
using UnityEngine.InputSystem;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>The only place that turns touch buttons or keys into intentions.</summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private Vector2 _stick;
        private Vector2 _look;
        private bool _jump;

        public bool RunOn { get; private set; }
        public bool CrouchOn { get; private set; }

        public void SetStick(Vector2 value)
        {
            _stick = Vector2.ClampMagnitude(value, 1f);
            if (_stick == Vector2.zero) RunOn = false;
        }

        public void AddLook(Vector2 degrees) => _look += degrees;
        public void PressJump() => _jump = true;
        /// <summary>Running and crouching end each other.</summary>
        public void ToggleRun()
        {
            RunOn = !RunOn;
            if (RunOn) CrouchOn = false;
        }

        public void ToggleCrouch()
        {
            CrouchOn = !CrouchOn;
            if (CrouchOn) RunOn = false;
        }

        public void Clear()
        {
            _stick = Vector2.zero;
            _look = Vector2.zero;
            _jump = false;
            RunOn = false;
        }

        public PlayerIntent ReadIntent()
        {
            var intent = new PlayerIntent { Move = _stick, Run = RunOn, Jump = _jump, Crouch = CrouchOn };
            _jump = false;

            Keyboard keys = Keyboard.current;
            if (keys == null) return intent;
            if (keys.cKey.wasPressedThisFrame) ToggleCrouch();
            intent.Crouch = CrouchOn && !keys.leftShiftKey.isPressed;
            var move = new Vector2(
                (keys.dKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed ? 1f : 0f),
                (keys.wKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed ? 1f : 0f));
            if (move != Vector2.zero)
                intent.Move = move.normalized * (keys.leftCtrlKey.isPressed ? 0.4f : 1f);
            intent.Run |= keys.leftShiftKey.isPressed;
            intent.Jump |= keys.spaceKey.wasPressedThisFrame;
            return intent;
        }

        public Vector2 ConsumeLook()
        {
            Vector2 look = _look;
            _look = Vector2.zero;
            return look;
        }
    }
}
