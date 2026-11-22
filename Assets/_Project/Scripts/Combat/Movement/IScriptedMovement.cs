using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Lets a room take over the player's walking (the chess board moves square by square).
    /// While scripted, the body moves at <see cref="ScriptedVelocity"/> and input is ignored.
    /// </summary>
    public interface IScriptedMovement
    {
        bool Scripted { get; set; }
        Vector2 ScriptedVelocity { get; set; }
    }
}
