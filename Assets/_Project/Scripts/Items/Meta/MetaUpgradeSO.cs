using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Items
{
    public enum MetaUpgradeKind
    {
        /// <summary>Adds max health at the start of every run.</summary>
        MaxHealth = 0,
        /// <summary>Adds a stat modifier per level.</summary>
        Stat = 1,
        /// <summary>More scrap per pickup.</summary>
        ScrapGain = 2
    }

    /// <summary>
    /// One permanent cabin repair bought from the operator with scrap. Its level lives in
    /// MetaProgress (PlayerPrefs), so it carries over every run.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Items/Meta Upgrade", fileName = "Upgrade_")]
    public sealed class MetaUpgradeSO : ScriptableObject
    {
        public string Id = "upgrade";
        public MetaUpgradeKind Kind;
        [Tooltip("Scrap cost of each level, in order. Its length is the max level.")]
        public int[] Costs = { 25, 50, 90 };
        [Header("Per level")]
        public float HealthPerLevel = 10f;
        public StatModifier StatPerLevel;
        [Tooltip("Percent more scrap per level.")]
        public float ScrapPercentPerLevel = 25f;

        public string NameKey => $"upgrade.{Id}.name";
        public string DescKey => $"upgrade.{Id}.desc";

        public int MaxLevel => Costs != null ? Costs.Length : 0;
        public int Level => Mathf.Min(MetaProgress.Level(Id), MaxLevel);
        public bool IsMaxed => Level >= MaxLevel;
        public int NextCost => IsMaxed ? 0 : Costs[Level];

        public bool TryBuy()
        {
            if (IsMaxed || !MetaProgress.TrySpend(NextCost)) return false;
            MetaProgress.SetLevel(Id, Level + 1);
            return true;
        }
    }
}
