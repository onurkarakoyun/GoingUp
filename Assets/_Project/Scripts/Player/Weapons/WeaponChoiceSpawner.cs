using System.Collections.Generic;
using Elevator.Core.Interaction;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Weapon room: fills its pedestals with random weapons the player is not holding.</summary>
    public sealed class WeaponChoiceSpawner : MonoBehaviour
    {
        [SerializeField] private WeaponDatabaseSO database;
        [SerializeField] private WeaponPedestal[] pedestals = new WeaponPedestal[0];

        private void Start()
        {
            var holder = FindFirstObjectByType<PlayerWeapon>();
            string current = holder != null && holder.Weapon != null ? holder.Weapon.Id : database.Default != null ? database.Default.Id : "";

            var pool = new List<WeaponDataSO>();
            foreach (WeaponDataSO w in database.Weapons) if (w != null && w.Id != current) pool.Add(w);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            for (int i = 0; i < pedestals.Length; i++)
            {
                if (pedestals[i] == null) continue;
                if (i < pool.Count) pedestals[i].SetWeapon(pool[i]);
                else pedestals[i].gameObject.SetActive(false);
            }

            var group = GetComponent<ChoiceGroup>();
            if (group != null) group.Refresh();
        }
    }
}
