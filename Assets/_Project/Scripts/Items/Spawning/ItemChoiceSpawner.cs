using System.Collections.Generic;
using Elevator.Core.Interaction;
using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>
    /// Places random passive items on its points when the room starts (upgrade room: 3 points
    /// with a ChoiceGroup = pick 1 of 3; hidden room: 1 point = free item). Only items the
    /// player does not own yet, never the same item twice within one spawner.
    /// </summary>
    public sealed class ItemChoiceSpawner : MonoBehaviour
    {
        [SerializeField] private ItemDatabaseSO pool;
        [SerializeField] private ItemPickup2D pickupPrefab;
        [SerializeField] private RunStateSO runState;
        [SerializeField] private Transform[] points = new Transform[0];
        [SerializeField] private bool spawnOnStart = true;

        private bool _spawned;
        // Items already put out on this floor: two rooms never offer the same item.
        private static readonly HashSet<string> OfferedThisFloor = new HashSet<string>();
        private static int _floorSceneHandle;

        private void Start()
        {
            if (spawnOnStart) Spawn();
        }

        public void Spawn()
        {
            if (_spawned || pool == null || pickupPrefab == null) return;
            _spawned = true;

            List<ItemData> picks = Pick(points.Length);
            for (int i = 0; i < picks.Count; i++)
            {
                ItemPickup2D pickup = Instantiate(pickupPrefab, points[i].position, Quaternion.identity, transform);
                pickup.SetItem(picks[i]);
            }

            var group = GetComponent<ChoiceGroup>();
            if (group != null) group.Refresh();
        }

        private List<ItemData> Pick(int count)
        {
            int handle = gameObject.scene.handle;
            if (handle != _floorSceneHandle)
            {
                _floorSceneHandle = handle;
                OfferedThisFloor.Clear();
            }
            var owned = new HashSet<string>(OfferedThisFloor);
            if (runState != null && runState.HasActiveRun) owned.UnionWith(runState.Data.PassiveItemIds);

            // Never offer what the player already has: fewer plinths fill once the pool runs dry.
            var fresh = new List<ItemData>();
            foreach (ItemData item in pool.Items)
            {
                if (item != null && !owned.Contains(item.Id)) fresh.Add(item);
            }
            Shuffle(fresh);
            if (fresh.Count > count) fresh.RemoveRange(count, fresh.Count - count);
            foreach (ItemData item in fresh) OfferedThisFloor.Add(item.Id);
            return fresh;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
