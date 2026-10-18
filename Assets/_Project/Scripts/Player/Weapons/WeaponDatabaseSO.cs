using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Every weapon in the game (save ids -> assets, weapon room pool).</summary>
    [CreateAssetMenu(menuName = "Elevator/Player/Weapon Database", fileName = "WeaponDatabase")]
    public sealed class WeaponDatabaseSO : ScriptableObject
    {
        public WeaponDataSO Default;
        public List<WeaponDataSO> Weapons = new List<WeaponDataSO>();

        public WeaponDataSO Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (WeaponDataSO w in Weapons) if (w != null && w.Id == id) return w;
            return null;
        }
    }
}
