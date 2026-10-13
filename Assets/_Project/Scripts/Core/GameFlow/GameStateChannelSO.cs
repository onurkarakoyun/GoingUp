using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Core.GameFlow
{
    [CreateAssetMenu(menuName = "Elevator/Events/Game State Channel", fileName = "GameStateChannel")]
    public sealed class GameStateChannelSO : EventChannelSO<GameState> { }
}
