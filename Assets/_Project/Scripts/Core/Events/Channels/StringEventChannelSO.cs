using UnityEngine;

namespace Elevator.Core.Events
{
    [CreateAssetMenu(menuName = "Elevator/Events/String Event Channel", fileName = "StringEventChannel")]
    public sealed class StringEventChannelSO : EventChannelSO<string> { }
}
