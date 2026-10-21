using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>Raised when a synergy becomes active (toast banner).</summary>
    [CreateAssetMenu(menuName = "Elevator/Events/Synergy Channel", fileName = "SynergyActivated")]
    public sealed class SynergyChannelSO : EventChannelSO<ItemSynergySO> { }
}
