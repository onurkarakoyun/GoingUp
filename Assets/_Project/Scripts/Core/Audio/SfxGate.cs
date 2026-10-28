using System;
using UnityEngine;

namespace Elevator.Core.Audio
{
    /// <summary>
    /// Silences every sound effect while held (cutscenes: music only). Reference-counted by owner;
    /// the audio manager drops new effects and cuts the ones playing when it closes.
    /// </summary>
    public static class SfxGate
    {
        private static readonly System.Collections.Generic.HashSet<object> Holders = new System.Collections.Generic.HashSet<object>();

        public static bool Muted => Holders.Count > 0;
        public static event Action<bool> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Holders.Clear();
            Changed = null;
        }

        public static void Hold(object owner)
        {
            if (owner == null || !Holders.Add(owner)) return;
            if (Holders.Count == 1) Changed?.Invoke(true);
        }

        public static void Release(object owner)
        {
            if (owner == null || !Holders.Remove(owner)) return;
            if (Holders.Count == 0) Changed?.Invoke(false);
        }
    }
}
