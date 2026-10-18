using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Interaction
{
    /// <summary>
    /// Global switch for in-world mouse interaction (hover + click). A dialogue or modal locks it
    /// so clicks on the UI do not also press things behind it. Reference-counted by owner.
    /// </summary>
    public static class WorldInteraction
    {
        private static readonly HashSet<object> Locks = new HashSet<object>();

        public static bool IsLocked => Locks.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Locks.Clear();

        public static void Lock(object owner)
        {
            if (owner != null) Locks.Add(owner);
        }

        public static void Unlock(object owner)
        {
            if (owner != null) Locks.Remove(owner);
        }
    }
}
