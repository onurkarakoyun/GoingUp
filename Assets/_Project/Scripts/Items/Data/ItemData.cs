using UnityEngine;

namespace Elevator.Items
{
    /// <summary>Non-stat passive effects an item can carry (handled by PlayerItemEffects / the weapon).</summary>
    [System.Flags]
    public enum ItemEffect
    {
        None = 0,
        /// <summary>Ranged weapons fire two extra side shots per stack.</summary>
        ExtraProjectiles = 1 << 0,
        /// <summary>Enemies drop their rewards (candy hearts) twice as often.</summary>
        DoubleDrops = 1 << 1,
        /// <summary>Taking damage turns you invisible for a moment (recharges).</summary>
        VanishOnHit = 1 << 2
    }

    /// <summary>
    /// Passive run-buff item. Only stat modifiers for now; event-driven effects
    /// (e.g. Broken Watch time slow) plug in later as separate effect assets.
    /// Never used for elevator repair parts (those have their own type).
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Items/Item Data", fileName = "Item_")]
    public sealed class ItemData : ScriptableObject
    {
        [Tooltip("Stable id used by the save file. Do not change after shipping.")]
        public string Id = "item";
        public string ItemName = "Item";
        public Sprite Icon;
        [TextArea(2, 4)] public string Description;
        public StatModifier[] Modifiers = new StatModifier[0];
        [Tooltip("Families this item belongs to. Two items of a family unlock that family's synergy.")]
        public ItemTag Tags;
        [Tooltip("Passive effects beyond stats.")]
        public ItemEffect Effects;
        [Tooltip("Active power this item hands over (a SkillData): picking the item equips it on its key.")]
        public ScriptableObject GrantsSkill;
    }
}
