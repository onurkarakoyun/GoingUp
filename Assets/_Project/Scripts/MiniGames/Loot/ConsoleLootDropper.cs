using System.Collections.Generic;
using DG.Tweening;
using Elevator.Items;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// When its console is solved, ejects a random passive item onto the floor next to it.
    /// Items are not repeated within the same floor scene.
    /// </summary>
    [RequireComponent(typeof(WorldMiniGameBase))]
    public sealed class ConsoleLootDropper : MonoBehaviour
    {
        [SerializeField] private ItemDatabaseSO itemPool;
        [SerializeField] private ItemPickup2D pickupPrefab;
        [SerializeField] private Vector2 dropOffset = new Vector2(0f, -1.6f);
        [SerializeField] private float jumpPower = 1.2f;
        [SerializeField] private float jumpDuration = 0.5f;

        private static readonly HashSet<string> DroppedThisFloor = new HashSet<string>();
        private static int _floorSceneHandle = -1;

        private WorldMiniGameBase _game;

        private void Awake() => _game = GetComponent<WorldMiniGameBase>();
        private void OnEnable() => _game.Solved += OnSolved;
        private void OnDisable() => _game.Solved -= OnSolved;

        private void OnSolved(IWorldMiniGame _) => Drop();

        public ItemPickup2D Drop()
        {
            ItemData item = PickItem();
            if (item == null || pickupPrefab == null) return null;

            Vector3 start = transform.position;
            Vector3 target = start + (Vector3)dropOffset;
            ItemPickup2D pickup = Instantiate(pickupPrefab, start, Quaternion.identity, transform.parent);
            pickup.SetItem(item);

            // Collider off during the eject arc so it cannot be grabbed mid-air.
            var col = pickup.GetComponent<Collider2D>();
            col.enabled = false;
            pickup.transform.DOJump(target, jumpPower, 1, jumpDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(pickup.gameObject)
                .OnComplete(() => { if (col != null) col.enabled = true; });
            return pickup;
        }

        private ItemData PickItem()
        {
            int handle = gameObject.scene.handle;
            if (handle != _floorSceneHandle)
            {
                _floorSceneHandle = handle;
                DroppedThisFloor.Clear();
            }

            var candidates = new List<ItemData>();
            foreach (ItemData item in itemPool.Items)
            {
                if (item != null && !DroppedThisFloor.Contains(item.Id)) candidates.Add(item);
            }
            if (candidates.Count == 0) candidates.AddRange(itemPool.Items); // pool exhausted: allow repeats

            if (candidates.Count == 0) return null;
            ItemData pick = candidates[Random.Range(0, candidates.Count)];
            DroppedThisFloor.Add(pick.Id);
            return pick;
        }
    }
}
