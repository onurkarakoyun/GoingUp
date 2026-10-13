using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElevatorGame.Core
{
    [Serializable]
    public class RunSaveData
    {
        public int currentFloor = 1;
        public int currentHealth = 3;
        public int maxHealth = 3;
        public List<int> unlockedFloors = new List<int> { -2, -1, 1 };
        public List<int> collectedFloorKeys = new List<int>();
        public List<string> passiveBuffs = new List<string>();
        public int coins = 5;
        public int bombs = 1;
        public int keys = 0;
    }

    /// <summary>
    /// Save System that persists run state (floor, health, unlocked keys) ONLY when advancing to a new floor.
    /// Erases data on death to enforce Roguelike permadeath.
    /// </summary>
    public static class SaveSystem
    {
        private const string SAVE_KEY = "ELEVATOR_RUN_SAVE";

        public static RunSaveData CurrentRun { get; private set; } = new RunSaveData();

        static SaveSystem()
        {
            LoadRun();
        }

        public static void SaveRun()
        {
            try
            {
                string json = JsonUtility.ToJson(CurrentRun);
                PlayerPrefs.SetString(SAVE_KEY, json);
                PlayerPrefs.Save();
                Debug.Log($"[SaveSystem] Run saved successfully for Floor {CurrentRun.currentFloor} with {CurrentRun.currentHealth} HP.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to save run: {ex.Message}");
            }
        }

        public static bool LoadRun()
        {
            if (PlayerPrefs.HasKey(SAVE_KEY))
            {
                try
                {
                    string json = PlayerPrefs.GetString(SAVE_KEY);
                    CurrentRun = JsonUtility.FromJson<RunSaveData>(json);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveSystem] Corrupt save file, resetting: {ex.Message}");
                    ResetRun();
                }
            }

            CurrentRun = new RunSaveData();
            return false;
        }

        public static void ResetRun()
        {
            PlayerPrefs.DeleteKey(SAVE_KEY);
            PlayerPrefs.Save();
            CurrentRun = new RunSaveData();
            Debug.Log("[SaveSystem] Run reset. Permadeath enforced.");
        }

        public static void UnlockFloor(int floorNumber)
        {
            if (!CurrentRun.unlockedFloors.Contains(floorNumber))
            {
                CurrentRun.unlockedFloors.Add(floorNumber);
                SaveRun();
            }
        }

        public static bool IsFloorUnlocked(int floorNumber)
        {
            return CurrentRun.unlockedFloors.Contains(floorNumber);
        }

        public static void AddFloorKey(int floorNumber)
        {
            if (!CurrentRun.collectedFloorKeys.Contains(floorNumber))
            {
                CurrentRun.collectedFloorKeys.Add(floorNumber);
                // Unlocks next floor
                UnlockFloor(floorNumber + 1);
            }
        }
    }
}
