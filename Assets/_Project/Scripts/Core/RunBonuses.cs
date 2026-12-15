using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core
{
    /// <summary>
    /// Run-wide bonuses that other assemblies read without knowing about the player's items
    /// (set by the player's item effects).
    /// </summary>
    public static class RunBonuses
    {
        /// <summary>Multiplies enemies' chance to drop a candy heart (Double Rewards: 2).</summary>
        public static float DropMultiplier = 1f;
        /// <summary>Floor Search: the minimap shows every room of the floor.</summary>
        public static bool RevealMap;
        /// <summary>Drowsy Cap: seconds a freshly spawned enemy stays asleep.</summary>
        public static float SpawnSleepSeconds;
        /// <summary>Where the player stood on entering each room this floor (Rewinderfly goes back along it).</summary>
        public static readonly List<Vector3> RoomTrail = new List<Vector3>();
        /// <summary>Fight rooms cleared on this floor: enemy damage grows with it.</summary>
        public static int RoomsCleared;
    }
}
