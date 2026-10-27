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

        /// <summary>Scrap picked up at a world position (amount).</summary>
        public static event Action<Vector3, int> ScrapCollected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            RoomCleared = null;
            ScrapCollected = null;
        }

        public static void RaiseRoomCleared(Vector3 center) => RoomCleared?.Invoke(center);
        public static void RaiseScrapCollected(Vector3 world, int amount) => ScrapCollected?.Invoke(world, amount);
    }
}
