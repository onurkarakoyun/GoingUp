using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Rooms
{
    public readonly struct RoomInfo
    {
        public readonly string Id;
        public readonly Rect Bounds;
        /// <summary>Camera half-height for this room; 0 keeps the camera's default.</summary>
        public readonly float CameraSize;

        public RoomInfo(string id, Rect bounds, float cameraSize = 0f)
        {
            Id = id;
            Bounds = bounds;
            CameraSize = cameraSize;
        }
    }

    [CreateAssetMenu(menuName = "Elevator/Events/Room Entered Channel", fileName = "RoomEnteredChannel")]
    public sealed class RoomEnteredChannelSO : EventChannelSO<RoomInfo> { }
}
