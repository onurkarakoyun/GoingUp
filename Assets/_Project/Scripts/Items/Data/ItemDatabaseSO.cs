using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>All passive items, so saved item ids can be turned back into assets.</summary>
    [CreateAssetMenu(menuName = "Elevator/Items/Item Database", fileName = "ItemDatabase")]
    public sealed class ItemDatabaseSO : ScriptableObject
    {
        public List<ItemData> Items = new List<ItemData>();

        public ItemData Find(string id)
        {
            foreach (ItemData item in Items)
            {
                if (item != null && item.Id == id) return item;
            }
            return null;
        }
    }
}
