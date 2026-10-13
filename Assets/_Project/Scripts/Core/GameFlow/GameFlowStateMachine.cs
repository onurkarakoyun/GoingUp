using System;
using UnityEngine;

namespace Elevator.Core.GameFlow
{
    /// <summary>
    /// Minimal async state machine. Rejects new transitions while one is in progress
    /// so double-clicks or duplicate events cannot load two scenes at once.
    /// </summary>
    public sealed class GameFlowStateMachine
    {
        private IGameState _current;
        private bool _isTransitioning;

        public IGameState Current => _current;
        public bool IsTransitioning => _isTransitioning;

        public event Action<GameState> StateChanged;

        public async Awaitable ChangeStateAsync(IGameState next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));

            if (_isTransitioning)
            {
                Debug.LogWarning($"[GameFlow] Ignored transition to {next.Id}: another transition is running.");
                return;
            }

            _isTransitioning = true;
            try
            {
                _current?.Exit();
                _current = next;
                await next.EnterAsync();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                _isTransitioning = false;
            }

            StateChanged?.Invoke(next.Id);
        }
    }
}
