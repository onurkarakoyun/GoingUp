using System.Collections.Generic;
using DG.Tweening;
using Elevator.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Left-side list of collected item icons. Each cell = border frame + icon with an Outline.
    /// Rebuilt from stat snapshots (covers items restored from a save); new pickups pop in.
    /// </summary>
    public sealed class ItemListHUD : MonoBehaviour
    {
        [SerializeField] private StatsChangedChannelSO statsChanged;
        [SerializeField] private ItemCollectedChannelSO itemCollected;
        [SerializeField] private RectTransform container;

        [Header("Cell Look")]
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Color frameColor = new Color(0.1f, 0.08f, 0.07f, 0.92f);
        [SerializeField] private Color outlineColor = new Color(1f, 0.82f, 0.45f, 1f);
        [SerializeField] private Vector2 outlineDistance = new Vector2(2f, -2f);
        [SerializeField] private float iconPadding = 8f;

        private readonly List<GameObject> _cells = new List<GameObject>();
        private ItemData _pendingPop;

        private void OnEnable()
        {
            if (statsChanged != null) statsChanged.Raised += OnStatsChanged;
            if (itemCollected != null) itemCollected.Raised += OnItemCollected;
        }

        private void OnDisable()
        {
            if (statsChanged != null) statsChanged.Raised -= OnStatsChanged;
            if (itemCollected != null) itemCollected.Raised -= OnItemCollected;
        }

        private void OnItemCollected(ItemData item)
        {
            // Stats are rebuilt before this event fires; pop the newest cell.
            if (_cells.Count == 0) return;
            Transform cell = _cells[_cells.Count - 1].transform;
            cell.DOKill(complete: true);
            cell.localScale = Vector3.one * 1.6f;
            cell.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(cell.gameObject);
        }

        private void OnStatsChanged(StatSnapshot snapshot)
        {
            IReadOnlyList<ItemData> items = snapshot.Items;
            while (_cells.Count > items.Count)
            {
                Destroy(_cells[_cells.Count - 1]);
                _cells.RemoveAt(_cells.Count - 1);
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (i >= _cells.Count) _cells.Add(CreateCell());
                ApplyItem(_cells[i], items[i]);
            }
        }

        private GameObject CreateCell()
        {
            var cell = new GameObject("ItemCell", typeof(RectTransform));
            cell.transform.SetParent(container, false);
            var frame = cell.AddComponent<Image>();
            frame.sprite = frameSprite;
            frame.type = Image.Type.Sliced;
            frame.color = frameColor;
            frame.raycastTarget = false;
            var frameOutline = cell.AddComponent<Outline>();
            frameOutline.effectColor = new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.55f);
            frameOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(cell.transform, false);
            var iconRt = (RectTransform)iconGo.transform;
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(iconPadding, iconPadding);
            iconRt.offsetMax = new Vector2(-iconPadding, -iconPadding);
            var icon = iconGo.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var outline = iconGo.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = outlineDistance;
            return cell;
        }

        private static void ApplyItem(GameObject cell, ItemData item)
        {
            cell.name = $"ItemCell_{item.Id}";
            Image icon = cell.transform.GetChild(0).GetComponent<Image>();
            icon.sprite = item.Icon;
            icon.enabled = item.Icon != null;
        }
    }
}
