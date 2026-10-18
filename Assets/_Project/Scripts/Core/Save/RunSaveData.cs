using System;
using System.Collections.Generic;

namespace Elevator.Core.Save
{
    /// <summary>
    /// Serializable snapshot of an active run. Written only when the player enters a new floor.
    /// Repair items and passive items are stored in separate lists by design (never mixed).
    /// </summary>
    [Serializable]
    public sealed class RunSaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int Seed;
        public int CurrentFloor;

        /// <summary>Last run floor the player escaped from. 0 = none yet.</summary>
        public int HighestClearedFloor;

        /// <summary>0 means "not initialised yet": the player uses its base stats.</summary>
        public float MaxHealth;
        public float CurrentHealth;

        /// <summary>Equipped weapon id (empty = default weapon).</summary>
        public string WeaponId = "";
        public List<string> PassiveItemIds = new List<string>();
        public List<string> RepairItemIds = new List<string>();
        public List<string> SkillIds = new List<string>();
        public List<string> UsedMiniGameIds = new List<string>();

        /// <summary>Run statistics for the summary screen.</summary>
        public int Kills;
        public float PlaySeconds;

        public RunSaveData Clone()
        {
            return new RunSaveData
            {
                Version = Version,
                Seed = Seed,
                CurrentFloor = CurrentFloor,
                HighestClearedFloor = HighestClearedFloor,
                MaxHealth = MaxHealth,
                CurrentHealth = CurrentHealth,
                WeaponId = WeaponId,
                PassiveItemIds = new List<string>(PassiveItemIds),
                RepairItemIds = new List<string>(RepairItemIds),
                SkillIds = new List<string>(SkillIds),
                UsedMiniGameIds = new List<string>(UsedMiniGameIds),
                Kills = Kills,
                PlaySeconds = PlaySeconds
            };
        }
    }
}
