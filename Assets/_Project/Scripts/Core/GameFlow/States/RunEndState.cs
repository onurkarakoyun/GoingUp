using UnityEngine;

namespace Elevator.Core.GameFlow.States
{
    /// <summary>
    /// Shared end-of-run state (GameOver or Victory): wipes the save (permadeath),
    /// clears run state, then waits (or until skipped) so the summary screen can be read.
    /// </summary>
    public sealed class RunEndState : IGameState
    {
        private readonly GameFlowContext _context;
        private readonly GameState _id;
        private readonly float _delaySeconds;
        private readonly System.Func<bool> _skip;

        /// <param name="skip">Polled every frame; true ends the wait early (summary CONTINUE).</param>
        public RunEndState(GameFlowContext context, GameState id, float delaySeconds, System.Func<bool> skip = null)
        {
            _context = context;
            _id = id;
            _delaySeconds = delaySeconds;
            _skip = skip;
        }

        public GameState Id => _id;

        public async Awaitable EnterAsync()
        {
            _context.Save.Delete();
            _context.Run.Clear();
            float ends = Time.unscaledTime + _delaySeconds;
            while (Time.unscaledTime < ends && (_skip == null || !_skip())) await Awaitable.NextFrameAsync();
        }

        public void Exit() { }
    }
}
