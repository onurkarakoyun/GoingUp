using UnityEngine;

namespace Elevator.Items
{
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
    }
}
