using System.Collections.Generic;

namespace Elevator.Core.GameFlow
{
    /// <summary>End-of-run numbers for the summary screen (snapshotted before the run is cleared).</summary>
    public sealed class RunSummary
    {
        public bool Victory;
        public int Floor;
        public float Seconds;
        public int Kills;
        public string WeaponId = "";
        public List<string> ItemIds = new List<string>();
        /// <summary>Threat id that dealt the killing blow, "escape" for the timer, empty if unknown.</summary>
        public string Cause = "";
    }
}
