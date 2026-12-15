using UnityEngine;

namespace Elevator.Core.Save
{
    /// <summary>How the last trip away from the hub ended (what the operator comments on).</summary>
    public enum TripOutcome
    {
        None = 0,
        Died = 1,
        Escaped = 2,
        Returned = 3,
        /// <summary>Finished the tutorial.</summary>
        Trained = 4
    }

    /// <summary>
    /// Long-term player history kept in PlayerPrefs (survives runs and sessions): deaths,
    /// escapes, hub visits and the outcome of the last trip. GameFlow records; the hub reads.
    /// </summary>
    public static class RunHistory
    {
        private static string DeathsKey => SaveSlots.Key("history.deaths");
        private static string EscapesKey => SaveSlots.Key("history.escapes");
        private static string VisitsKey => SaveSlots.Key("history.hubVisits");
        private static string OutcomeKey => SaveSlots.Key("history.lastOutcome");
        private static string FloorKey => SaveSlots.Key("history.lastFloor");
        private static string FirstPlayKey => SaveSlots.Key("history.firstPlayDone");
        private static string RepairKey => SaveSlots.Key("history.repairItems");

        public static int Deaths => PlayerPrefs.GetInt(DeathsKey, 0);
        public static int Escapes => PlayerPrefs.GetInt(EscapesKey, 0);
        public static int HubVisits => PlayerPrefs.GetInt(VisitsKey, 0);
        public static int LastFloor => PlayerPrefs.GetInt(FloorKey, 0);
        public static TripOutcome PendingOutcome => (TripOutcome)PlayerPrefs.GetInt(OutcomeKey, 0);

        /// <summary>Forget deaths, escapes, hub visits and the last trip (progress reset).</summary>
        public static void ResetAll()
        {
            foreach (string k in new[] { DeathsKey, EscapesKey, VisitsKey, OutcomeKey, FloorKey, FirstPlayKey, RepairKey }) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// True exactly once, for a player who has never reached the hub: the first Play goes to
        /// the tutorial. Marks it used, so quitting mid-tutorial does not force it again.
        /// </summary>
        public static bool TakeFirstPlay()
        {
            if (PlayerPrefs.GetInt(FirstPlayKey, 0) == 1 || HubVisits > 0) return false;
            PlayerPrefs.SetInt(FirstPlayKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>
        /// Floor buttons (repair items) brought home once stay installed in the elevator for good,
        /// even after the run that found them ends.
        /// </summary>
        public static bool HasRepairItem(string id) =>
            !string.IsNullOrEmpty(id) && System.Array.IndexOf(PlayerPrefs.GetString(RepairKey, "").Split(','), id) >= 0;

        public static void RecordRepairItem(string id)
        {
            if (string.IsNullOrEmpty(id) || HasRepairItem(id)) return;
            string list = PlayerPrefs.GetString(RepairKey, "");
            PlayerPrefs.SetString(RepairKey, list.Length == 0 ? id : list + "," + id);
            PlayerPrefs.Save();
        }

        public static void RecordDeath(int floor) => Record(TripOutcome.Died, DeathsKey, floor);
        public static void RecordEscape(int floor) => Record(TripOutcome.Escaped, EscapesKey, floor);

        public static void RecordTutorial()
        {
            PlayerPrefs.SetInt(OutcomeKey, (int)TripOutcome.Trained);
            PlayerPrefs.SetInt(FloorKey, -2);
            PlayerPrefs.Save();
        }

        public static void RecordReturn(int floor)
        {
            PlayerPrefs.SetInt(OutcomeKey, (int)TripOutcome.Returned);
            PlayerPrefs.SetInt(FloorKey, floor);
            PlayerPrefs.Save();
        }

        /// <summary>Returns the last trip outcome once and clears it; counts the hub visit.</summary>
        public static TripOutcome TakeOutcome()
        {
            var outcome = PendingOutcome;
            PlayerPrefs.SetInt(OutcomeKey, 0);
            PlayerPrefs.SetInt(VisitsKey, HubVisits + 1);
            PlayerPrefs.Save();
            return outcome;
        }

        private static void Record(TripOutcome outcome, string counterKey, int floor)
        {
            PlayerPrefs.SetInt(counterKey, PlayerPrefs.GetInt(counterKey, 0) + 1);
            PlayerPrefs.SetInt(OutcomeKey, (int)outcome);
            PlayerPrefs.SetInt(FloorKey, floor);
            PlayerPrefs.Save();
        }
    }
}
