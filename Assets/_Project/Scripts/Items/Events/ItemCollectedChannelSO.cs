using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Items
{
    [CreateAssetMenu(menuName = "Elevator/Events/Item Collected Channel", fileName = "ItemCollectedChannel")]
    public sealed class ItemCollectedChannelSO : EventChannelSO<ItemData> { }
}
