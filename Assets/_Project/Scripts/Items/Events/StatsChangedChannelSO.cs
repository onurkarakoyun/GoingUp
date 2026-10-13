using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Items
{
    [CreateAssetMenu(menuName = "Elevator/Events/Stats Changed Channel", fileName = "StatsChangedChannel")]
    public sealed class StatsChangedChannelSO : EventChannelSO<StatSnapshot> { }
}
