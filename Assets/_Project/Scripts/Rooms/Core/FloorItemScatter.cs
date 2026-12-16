using System.Collections.Generic;
using Elevator.Core.Save;
using Elevator.Items;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Floor item drops, as in the level design beat chart: early, regular and puzzle rooms drop
    /// no items (only the enemies' 5% health drops). Each challenge room in <see cref="dropRooms"/>
    /// drops one random item the player does not own yet, and the mini-boss drops its fixed reward.
    /// Replaces the floor's other item offers (old mini-boss offer), so those spawners are switched off;
    /// the item room (<see cref="RoomType.Choice"/>) keeps its 1-of-3 offer.
    /// </summary>
    public sealed class FloorItemScatter : MonoBehaviour
    {
        [SerializeField] private ItemDatabaseSO pool;
        [SerializeField] private ItemPickup2D pickupPrefab;
        [SerializeField] private RunStateSO runState;
        [Tooltip("Challenge rooms: each drops one random item when cleared.")]
        [SerializeField] private RoomController[] dropRooms = new RoomController[0];
        [Tooltip("Mini-boss room and the item it always drops (Delicate Flower).")]
        [SerializeField] private RoomController miniBossRoom;
        [SerializeField] private ItemData miniBossItem;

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
                if (item != null && item != miniBossItem && !owned.Contains(item.Id)) items.Add(item);

            Shuffle(items);
            foreach (ItemData item in items) _items.Enqueue(item);

            foreach (RoomController room in dropRooms) Listen(room);
            if (miniBossItem != null && !owned.Contains(miniBossItem.Id)) Listen(miniBossRoom);
        }

        private void OnDestroy()
        {
            foreach (RoomController room in _rooms)
                if (room != null) room.Cleared -= Drop;
        }

        private void Listen(RoomController room)
        {
            if (room == null || room.State == RoomState.Cleared || _rooms.Contains(room)) return;
            _rooms.Add(room);
            room.Cleared += Drop;
        }

        private void Drop(RoomController room)
        {
            room.Cleared -= Drop;
            ItemData item = room == miniBossRoom ? miniBossItem : _items.Count > 0 ? _items.Dequeue() : null;
            if (item == null) return;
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
