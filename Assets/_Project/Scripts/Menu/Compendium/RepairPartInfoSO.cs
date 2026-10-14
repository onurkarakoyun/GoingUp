using System.Collections.Generic;
using Elevator.Enemies;
using Elevator.Items;
using Elevator.Skills;
using UnityEngine;

namespace Elevator.Menu.Compendium
{
    /// <summary>Elevator repair quest part. Text comes from repair.&lt;Id&gt;.* keys.</summary>
    [CreateAssetMenu(menuName = "Elevator/Compendium/Repair Part Info", fileName = "Repair_")]
    public sealed class RepairPartInfoSO : ScriptableObject
    {
        [Tooltip("Matches ElevatorFloorSO.RequiredRepairItemId.")]
        public string Id = "repair_part";
        public Sprite Icon;
        public int FloorNumber = 2;
    }
}
