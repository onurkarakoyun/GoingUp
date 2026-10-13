using UnityEngine;

namespace Elevator.Core.GameFlow
{
    /// <summary>Where GameFlow should go when the Bootstrap scene starts.</summary>
    public enum BootEntry
    {
        Home,
        Hub,
        ContinueRun
    }

    /// <summary>
    /// One-shot hand-off used when a scene that needs GameFlow (e.g. the main menu) was
    /// played directly in the editor: it sets the request, loads Bootstrap, and
    /// GameFlowController consumes it on Start instead of going home.
    /// </summary>
    public static class GameFlowBoot
    {
        private static BootEntry _pending = BootEntry.Home;

        public static void Request(BootEntry entry) => _pending = entry;

        public static BootEntry Consume()
        {
            BootEntry entry = _pending;
            _pending = BootEntry.Home;
            return entry;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _pending = BootEntry.Home;
    }
}
