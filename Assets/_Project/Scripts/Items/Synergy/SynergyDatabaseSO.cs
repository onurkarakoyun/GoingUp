using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Items
{
    [CreateAssetMenu(menuName = "Elevator/Items/Synergy Database", fileName = "SynergyDatabase")]
    public sealed class SynergyDatabaseSO : ScriptableObject
    {
        public List<ItemSynergySO> Synergies = new List<ItemSynergySO>();

        public void CollectActive(IReadOnlyList<ItemData> items, List<ItemSynergySO> result)
        {
            result.Clear();
            foreach (ItemSynergySO s in Synergies) if (s != null && s.IsActive(items)) result.Add(s);
        }
    }
}
