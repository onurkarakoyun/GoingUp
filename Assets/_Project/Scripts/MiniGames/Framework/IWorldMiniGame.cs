using System;

namespace Elevator.MiniGames
{
    /// <summary>
    /// A clickable puzzle console that lives in the world (not a full-screen UI).
    /// The player keeps moving with WASD while solving it with the mouse.
    /// </summary>
    public interface IWorldMiniGame
    {
        string Id { get; }
        bool IsActive { get; }
        bool IsSolved { get; }

        event Action<IWorldMiniGame> Solved;

        /// <summary>Makes the console interactable (called when its room starts).</summary>
        void Activate();
    }
}
