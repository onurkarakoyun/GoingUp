using System;
using UnityEngine;

namespace Elevator.Core.Save
{
    /// <summary>
    /// Long-term progress that survives death: the scrap bank and the level of each permanent
    /// cabin upgrade. Kept in PlayerPrefs next to RunHistory. Scrap is banked the moment it is
    /// picked up, so dying never loses it.
    /// </summary>
    public static class MetaProgress
    {
        private static string ScrapKey => SaveSlots.Key("meta.scrap");
        private const string LevelPrefix = "meta.upgrade.";
        private static string LevelKey(string id) => SaveSlots.Key(LevelPrefix + id);

        public static int Scrap => PlayerPrefs.GetInt(ScrapKey, 0);

        /// <summary>New bank total.</summary>
        public static event Action<int> ScrapChanged;

        public static void AddScrap(int amount)
        {
            if (amount <= 0) return;
            SetScrap(Scrap + amount);
        }

        public static bool TrySpend(int amount)
        {
            if (amount < 0 || Scrap < amount) return false;
            SetScrap(Scrap - amount);
            return true;
        }

        public static int Level(string upgradeId) => PlayerPrefs.GetInt(LevelKey(upgradeId), 0);

        public static void SetLevel(string upgradeId, int level)
        {
            PlayerPrefs.SetInt(LevelKey(upgradeId), Mathf.Max(0, level));
            PlayerPrefs.Save();
        }

        /// <summary>Back to a fresh install: no scrap, every listed upgrade at level 0.</summary>
        public static void ResetAll(System.Collections.Generic.IEnumerable<string> upgradeIds)
        {
            PlayerPrefs.DeleteKey(ScrapKey);
            foreach (string id in upgradeIds) PlayerPrefs.DeleteKey(LevelKey(id));
            PlayerPrefs.Save();
            ScrapChanged?.Invoke(0);
        }

        private static void SetScrap(int value)
        {
            PlayerPrefs.SetInt(ScrapKey, Mathf.Max(0, value));
            PlayerPrefs.Save();
            ScrapChanged?.Invoke(Scrap);
        }
    }

    /// <summary>Something that leaves scrap behind when it dies (enemies).</summary>
    public interface IScrapSource
    {
        int ScrapReward { get; }
    }
}
