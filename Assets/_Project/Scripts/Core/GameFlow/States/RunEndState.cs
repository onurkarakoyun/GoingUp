using UnityEngine;

namespace Elevator.Core.GameFlow.States
{
    /// <summary>
    /// Shared end-of-run state (GameOver or Victory): wipes the save (permadeath),
    /// clears run state, then waits so UI can play its sequence.
    /// </summary>
    public sealed class RunEndState : IGameState
    {
        private readonly GameFlowContext _context;
        private readonly GameState _id;
        private readonly float _delaySeconds;

        public RunEndState(GameFlowContext context, GameState id, float delaySeconds)
        {
            _context = context;
            _id = id;
            _delaySeconds = delaySeconds;
        }

        public GameState Id => _id;

        public async Awaitable EnterAsync()
        {
            _context.Save.Delete();
            _context.Run.Clear();
            await Awaitable.WaitForSecondsAsync(_delaySeconds);
        }

        public void Exit() { }
    }
}
