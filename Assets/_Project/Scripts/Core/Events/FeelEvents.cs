using System;
using UnityEngine;

namespace Elevator.Core.Events
{
    /// <summary>
    /// Fire-and-forget signals for presentation only (HUD flourishes). Gameplay never listens here,
    /// so a missing listener can't break anything.
    /// </summary>
    public static class FeelEvents
    {
        /// <summary>A room that locked the player in was cleared (world centre of the room).</summary>
        public static event Action<Vector3> RoomCleared;

        /// <summary>
        /// The player was just moved to another room (behind the transition black). Short-lived
        /// juice (hit flashes, shakes, screen pulses, slow motion) should snap back to rest here,
        /// so nothing from the old room's last moment carries over half-finished.
        /// </summary>
        public static event Action RoomChanged;


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            RoomCleared = null;
            RoomChanged = null;
        }

        public static void RaiseRoomCleared(Vector3 center) => RoomCleared?.Invoke(center);
        public static void RaiseRoomChanged() => RoomChanged?.Invoke();
    }
}
