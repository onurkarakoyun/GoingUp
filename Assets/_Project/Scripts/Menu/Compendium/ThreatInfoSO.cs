using System.Collections.Generic;
using Elevator.Enemies;
using Elevator.Items;
using Elevator.Skills;
using UnityEngine;

namespace Elevator.Menu.Compendium
{
    public enum ThreatTier
    {
        Enemy = 0,
        MiniBoss = 1,
        FinalBoss = 2,
        FloorBoss = 3
    }

    /// <summary>Archive profile of an enemy or boss. Text comes from threat.&lt;Id&gt;.* keys.</summary>
    [CreateAssetMenu(menuName = "Elevator/Compendium/Threat Info", fileName = "Threat_")]
    public sealed class ThreatInfoSO : ScriptableObject
    {
        public string Id = "threat";
        public Sprite Icon;
        public Color IconTint = Color.white;
        public ThreatTier Tier = ThreatTier.Enemy;
        [Tooltip("Source of HP / speed / contact damage. Empty for unknown or redacted entries.")]
        public EnemyDefinitionSO Definition;
        [Tooltip("Shows a silhouette and hides the stats.")]
        public bool Redacted;
    }
}
