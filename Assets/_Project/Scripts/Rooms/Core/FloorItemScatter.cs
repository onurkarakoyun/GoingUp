using System.Collections.Generic;
using Elevator.Core.Save;
using Elevator.Items;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Floor item drops: every item in the pool the player does not own yet is shuffled, and each
    /// room the player clears drops the next one in its middle (one item per room, each item once),
    /// until the items run out. Only rooms up to <see cref="maxColumn"/> on
    /// the map grid take part (the boss side stays empty), never the start, boss or secret rooms.
    /// Replaces the floor's other item offers (mini-boss reward), so those spawners are switched off;
    /// the item room (<see cref="RoomType.Choice"/>) keeps its 1-of-3 offer.
    /// </summary>
    public sealed class FloorItemScatter : MonoBehaviour
    {
        [SerializeField] private ItemDatabaseSO pool;
        [SerializeField] private ItemPickup2D pickupPrefab;
        [SerializeField] private RunStateSO runState;
        [Tooltip("Rightmost map column (Cell.x) whose rooms can hold an item.")]
        [SerializeField] private int maxColumn = 6;

        private readonly Queue<ItemData> _items = new Queue<ItemData>();
        private readonly List<RoomController> _rooms = new List<RoomController>();

        private void Awake()
        {
            // Every item drops exactly once from the rooms; the old item offers would hand out extras.
            foreach (ItemChoiceSpawner s in FindObjectsByType<ItemChoiceSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // The item room is the level's reward room: its 1-of-3 offer stays.
                RoomController owner = s.GetComponentInParent<RoomController>(true);
                if (owner != null && owner.Type == RoomType.Choice) continue;
                s.enabled = false;
                // A pick-1-of-3 room loses its "choose one" heading too (a mini-boss sign stays).
                if (s.GetComponent<Elevator.Core.Interaction.ChoiceGroup>() == null || s.transform.parent == null) continue;
                foreach (Transform child in s.transform.parent)
                    if (child.GetComponent<TMPro.TMP_Text>() != null) child.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (pool == null || pickupPrefab == null) return;

            var owned = new HashSet<string>();
            if (runState != null && runState.HasActiveRun) owned.UnionWith(runState.Data.PassiveItemIds);
            var items = new List<ItemData>();
            foreach (ItemData item in pool.Items)
                if (item != null && !owned.Contains(item.Id)) items.Add(item);

            Shuffle(items);
            foreach (ItemData item in items) _items.Enqueue(item);

            // Every eligible room still to be cleared drops the next item, so clearing rooms always pays.
            foreach (RoomController room in FindObjectsByType<RoomController>(FindObjectsSortMode.None))
            {
                if (!Eligible(room) || room.State == RoomState.Cleared) continue;
                _rooms.Add(room);
                room.Cleared += Drop;
            }
            if (_rooms.Count < _items.Count)
                Debug.LogWarning($"[FloorItemScatter] {_items.Count} items but only {_rooms.Count} rooms: {_items.Count - _rooms.Count} will not drop.");
        }

        private void OnDestroy()
        {
            foreach (RoomController room in _rooms)
                if (room != null) room.Cleared -= Drop;
        }

        private bool Eligible(RoomController room) =>
            room.Cell.x <= maxColumn
            && room.Type != RoomType.Hub
            && room.Type != RoomType.EndBoss
            && room.Type != RoomType.Treasure
            && room.Type != RoomType.Choice
            // A room that already offers something (weapon pedestal) gets no item on top.
            // Item-offer spawners don't count: Awake switched them all off, so their rooms
            // (the mini-boss) drop a floor item instead of standing empty.
            && room.GetComponentInChildren<Elevator.Core.Interaction.IChoiceOption>(true) == null;

        private void Drop(RoomController room)
        {
            room.Cleared -= Drop;
            if (_items.Count == 0) return;
            ItemData item = _items.Dequeue();
            ItemPickup2D pickup = Instantiate(pickupPrefab, room.Bounds.center, Quaternion.identity, room.transform);
            pickup.SetItem(item);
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
