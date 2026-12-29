using UnityEngine;

namespace Kaalvan.Core
{
    /// <summary>Something the player can use with the single interaction button.</summary>
    public interface IInteractable
    {
        string Verb { get; }
        Vector3 Position { get; }
        void Interact();
    }
}
