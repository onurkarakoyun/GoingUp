using UnityEngine;

namespace Elevator.Core.GameFlow.States
{
    /// <summary>
    /// Escape phase runs inside the already-loaded floor scene. The floor's escape
    /// controller reacts to the GameState channel; no scene change happens here.
    /// </summary>
    public sealed class EscapeState : IGameState
    {
        public GameState Id => GameState.Escape;

        public Awaitable EnterAsync() => CompletedAwaitable.Instance();

        public void Exit() { }
    }
}
