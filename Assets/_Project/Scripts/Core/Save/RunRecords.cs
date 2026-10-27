using UnityEngine;

namespace Elevator.Core.Save
{
    /// <summary>Personal bests shown as "New record!" on the end-of-run screen (per save slot).</summary>
    public static class RunRecords
    {
        /// <summary>Stores value if it beats the record (higher is better). True when it is a new record.</summary>
        public static bool Submit(string id, float value)
        {
            string key = SaveSlots.Key("record." + id);
            bool had = PlayerPrefs.HasKey(key);
            float best = PlayerPrefs.GetFloat(key, 0f);
            if (had && value <= best) return false;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            return had && value > 0f; // the very first run sets the bar without shouting about it
        }
    }
}
