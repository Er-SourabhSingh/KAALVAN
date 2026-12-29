using UnityEngine;

namespace Kaalvan.Core
{
    /// <summary>What an animal needs to know about something that may be dangerous.</summary>
    public interface IThreat
    {
        Vector3 Position { get; }
        Vector3 ChestPosition { get; }
        Transform Root { get; }
        float CurrentSpeed { get; }
    }
}
