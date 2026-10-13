using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Rooms
{
    public readonly struct RoomInfo
    {
        public readonly string Id;
        public readonly Rect Bounds;

        public RoomInfo(string id, Rect bounds)
        {
            Id = id;
            Bounds = bounds;
        }
    }

    [CreateAssetMenu(menuName = "Elevator/Events/Room Entered Channel", fileName = "RoomEnteredChannel")]
    public sealed class RoomEnteredChannelSO : EventChannelSO<RoomInfo> { }
}
