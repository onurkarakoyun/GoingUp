using UnityEngine;

namespace Elevator.Core.GameFlow.States
{
    /// <summary>
    /// Loads a floor scene. For run floors (1+) it starts a run if needed and
    /// writes the save file: this is the only place the run is saved.
    /// </summary>
    public sealed class FloorState : IGameState
    {
        private readonly GameFlowContext _context;
        private readonly int _floor;

        public FloorState(GameFlowContext context, int floor)
        {
            _context = context;
            _floor = floor;
        }

        public GameState Id => GameState.Floor;
        public int Floor => _floor;

        public async Awaitable EnterAsync()
        {
            if (_context.Config.IsRunFloor(_floor))
            {
                if (!_context.Run.HasActiveRun)
                {
                    _context.Run.BeginNewRun(Random.Range(int.MinValue, int.MaxValue));
                }

                _context.Run.Data.CurrentFloor = _floor;
                _context.Save.Save(_context.Run.Data);
            }

            if (_context.Config.TryGetFloorScene(_floor, out string sceneName))
            {
                await _context.Scenes.LoadContentSceneAsync(sceneName);
            }
            else
            {
                Debug.LogError($"[GameFlow] No scene configured for floor {_floor}.");
            }
        }

        public void Exit() { }
    }
}
