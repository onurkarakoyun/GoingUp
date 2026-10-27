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

        // Detail column (this floor attempt)
        public float DamageTaken;
        public float HighestHit;
        public float Healed;
        public int ScrapCollected;
        public int RoomsCleared;
        public int RoomsTotal;
        /// <summary>Damage the killer's kind dealt to the player this run (the nemesis card).</summary>
        public float NemesisDamage;
    }

    /// <summary>Implemented by the UI cutscene overlay so Core can play story beats without referencing UI.</summary>
    public interface ICutscenePlayer
    {
        UnityEngine.Awaitable PlayIfNew(UnityEngine.ScriptableObject cutscene);
    }
}
