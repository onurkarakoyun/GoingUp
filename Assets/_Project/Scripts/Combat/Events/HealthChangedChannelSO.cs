using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Combat
{
    [CreateAssetMenu(menuName = "Elevator/Events/Health Changed Channel", fileName = "HealthChangedChannel")]
    public sealed class HealthChangedChannelSO : EventChannelSO<HealthChangedArgs> { }
}
