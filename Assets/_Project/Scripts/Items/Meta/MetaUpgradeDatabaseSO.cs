using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>All permanent cabin upgrades and the totals they add up to.</summary>
    [CreateAssetMenu(menuName = "Elevator/Items/Meta Upgrade Database", fileName = "MetaUpgrades")]
    public sealed class MetaUpgradeDatabaseSO : ScriptableObject
    {
        public List<MetaUpgradeSO> Upgrades = new List<MetaUpgradeSO>();

        public float MaxHealthBonus
        {
            get
            {
                float total = 0f;
                foreach (MetaUpgradeSO u in Upgrades)
                    if (u != null && u.Kind == MetaUpgradeKind.MaxHealth) total += u.HealthPerLevel * u.Level;
                return total;
            }
        }

        public float ScrapMultiplier
        {
            get
            {
                float percent = 0f;
                foreach (MetaUpgradeSO u in Upgrades)
                    if (u != null && u.Kind == MetaUpgradeKind.ScrapGain) percent += u.ScrapPercentPerLevel * u.Level;
                return 1f + percent / 100f;
            }
        }

        public void CollectStatModifiers(List<StatModifier> result)
        {
            result.Clear();
            foreach (MetaUpgradeSO u in Upgrades)
            {
                if (u == null || u.Kind != MetaUpgradeKind.Stat || u.Level <= 0) continue;
                StatModifier m = u.StatPerLevel;
                result.Add(new StatModifier(m.Stat, m.Type, m.Value * u.Level));
            }
        }
    }
}
