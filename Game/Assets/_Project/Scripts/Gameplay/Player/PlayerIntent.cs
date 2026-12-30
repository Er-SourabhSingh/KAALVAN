using UnityEngine;

namespace Kaalvan.Gameplay.Player
{
    /// <summary>What the player wants to do. It does not say whether touch, keys or a network asked for it.</summary>
    public struct PlayerIntent
    {
        public Vector2 Move;
        public bool Run;
        public bool Crouch;
        public bool Jump;
    }
}
