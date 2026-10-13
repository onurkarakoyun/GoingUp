namespace Elevator.Core.GameFlow
{
    public interface IGameState
    {
        GameState Id { get; }
        UnityEngine.Awaitable EnterAsync();
        void Exit();
    }
}
