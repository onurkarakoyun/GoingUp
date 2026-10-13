using UnityEngine;

namespace Elevator.Core.GameFlow.States
{
    public sealed class HubState : IGameState
    {
        private readonly GameFlowContext _context;

        public HubState(GameFlowContext context) => _context = context;

        public GameState Id => GameState.Hub;

        public async Awaitable EnterAsync()
        {
            await _context.Scenes.LoadContentSceneAsync(_context.Config.HubScene);
        }

        public void Exit() { }
    }
}
