using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>Item families. An item can belong to several.</summary>
    [Flags]
    public enum ItemTag
    {
        None = 0,
        Electric = 1 << 0,
        Metal = 1 << 1,
        Swift = 1 << 2,
        Guard = 1 << 3
    }

    /// <summary>Special behaviour a synergy switches on (read by the weapon and friends).</summary>
    public enum SynergySpecial
    {
        None = 0,
        /// <summary>Every third landed sword hit arcs to another nearby enemy.</summary>
        ChainSpark = 1,
        /// <summary>Sword hits knock enemies much further back.</summary>
        HeavyBlows = 2,
        /// <summary>Every few kills heal a little.</summary>
        SecondWind = 3
    }

    /// <summary>
    /// Tag synergy: holding <see cref="Required"/> items of <see cref="Tag"/> unlocks the bonus.
    /// New items join automatically once they carry the tag.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Items/Item Synergy", fileName = "Synergy_")]
    public sealed class ItemSynergySO : ScriptableObject
    {
        public string Id = "synergy";
        public ItemTag Tag = ItemTag.Electric;
        [Min(1)] public int Required = 2;
        public Sprite Icon;
        public Color Color = Color.white;
        public StatModifier[] Bonus = new StatModifier[0];
        public SynergySpecial Special;

        public string NameKey => $"synergy.{Id}.name";
        public string DescKey => $"synergy.{Id}.desc";

        public bool IsActive(IReadOnlyList<ItemData> items)
        {
            int n = 0;
            foreach (ItemData item in items) if (item != null && (item.Tags & Tag) != 0) n++;
            return n >= Required;
        }
    }
}
