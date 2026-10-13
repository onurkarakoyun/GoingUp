using System;

namespace ElevatorGame.MiniGame
{
    /// <summary>
    /// Interface for in-world clickable mini-games.
    /// </summary>
    public interface IMiniGame
    {
        bool IsCompleted { get; }
        event Action OnMiniGameCompleted;
        void ResetMiniGame();
    }
}
