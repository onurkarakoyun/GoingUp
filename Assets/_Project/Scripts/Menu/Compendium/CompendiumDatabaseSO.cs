using System.Collections.Generic;
using Elevator.Enemies;
using Elevator.Items;
using Elevator.Player;
using Elevator.Skills;
using UnityEngine;

namespace Elevator.Menu.Compendium
{
    /// <summary>Everything the archive shows. Filled automatically by Build All from the project's assets.</summary>
    [CreateAssetMenu(menuName = "Elevator/Compendium/Database", fileName = "CompendiumDatabase")]
    public sealed class CompendiumDatabaseSO : ScriptableObject
    {
        public List<SkillData> Skills = new List<SkillData>();
        public List<ItemData> Items = new List<ItemData>();
        public List<WeaponDataSO> Weapons = new List<WeaponDataSO>();
        public List<RepairPartInfoSO> RepairParts = new List<RepairPartInfoSO>();
        public List<MiniGameInfoSO> MiniGames = new List<MiniGameInfoSO>();
        public List<ThreatInfoSO> Threats = new List<ThreatInfoSO>();
    }
}
