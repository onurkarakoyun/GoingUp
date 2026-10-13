using UnityEngine;

namespace Elevator.Core.GameFlow.States
{
    public sealed class MainMenuState : IGameState
    {
        private readonly GameFlowContext _context;

        public MainMenuState(GameFlowContext context) => _context = context;

        public GameState Id => GameState.MainMenu;

        public async Awaitable EnterAsync()
        {
            await _context.Scenes.LoadContentSceneAsync(_context.Config.MainMenuScene);
        }

        public void Exit() { }
    }
}
