using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Save;
using Elevator.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Top-left row of the items picked up this run: rebuilt from the run state on load, and each
    /// new pickup pops in at the end (repeats stack with a ×N badge). Listens to the channel only.
    /// </summary>
    public sealed class ItemBarHUD : MonoBehaviour
    {
        [SerializeField] private ItemCollectedChannelSO itemCollected;
        [SerializeField] private RunStateSO runState;
        [SerializeField] private ItemDatabaseSO database;
        [SerializeField] private RectTransform row;
        [SerializeField] private Sprite slotFrame;
        [SerializeField, Min(16f)] private float slotSize = 64f;
        [SerializeField, Min(0f)] private float gap = 8f;
        [SerializeField, Min(1)] private int perRow = 4;

        private static readonly Color SlotColor = new Color(0.08f, 0.04f, 0.07f, 0.65f);

        private readonly List<(ItemData item, RectTransform slot, TMP_Text count, int n)> _slots = new List<(ItemData, RectTransform, TMP_Text, int)>();

        private void Start()
        {
            if (runState == null || !runState.HasActiveRun || database == null) return;
            foreach (string id in runState.Data.PassiveItemIds)
            {
                ItemData item = database.Find(id);
                if (item != null) Add(item, animate: false);
            }
        }

        private void OnEnable()
        {
            if (itemCollected != null) itemCollected.Raised += OnCollected;
        }

        private void OnDisable()
        {
            if (itemCollected != null) itemCollected.Raised -= OnCollected;
        }

        private void OnCollected(ItemData item)
        {
            if (item != null) Add(item, animate: true);
        }

        private void Add(ItemData item, bool animate)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].item != item) continue;
                var s = _slots[i];
                s.n++;
                _slots[i] = s;
                s.count.text = s.n + "x";
                s.count.gameObject.SetActive(true);
                if (animate) Pop(s.slot);
                return;
            }

            int index = _slots.Count;
            var go = new GameObject(item.Id, typeof(RectTransform));
            go.transform.SetParent(row, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(slotSize, slotSize);
            rt.anchoredPosition = new Vector2((index % perRow) * (slotSize + gap), -(index / perRow) * (slotSize + gap));

            var back = go.AddComponent<Image>();
            back.color = SlotColor;
            back.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(rt, false);
            var icon = iconGo.AddComponent<Image>();
            icon.sprite = item.Icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var irt = icon.rectTransform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.one * slotSize * 0.14f; irt.offsetMax = -Vector2.one * slotSize * 0.14f;

            if (slotFrame != null)
            {
                var frameGo = new GameObject("Frame", typeof(RectTransform));
                frameGo.transform.SetParent(rt, false);
                var frame = frameGo.AddComponent<Image>();
                frame.sprite = slotFrame;
                frame.type = Image.Type.Sliced;
                frame.pixelsPerUnitMultiplier = 5f;
                frame.raycastTarget = false;
                var frt = frame.rectTransform;
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
                frt.offsetMin = -Vector2.one * 4f; frt.offsetMax = Vector2.one * 4f;
            }

            var countGo = new GameObject("Count", typeof(RectTransform));
            countGo.transform.SetParent(rt, false);
            var count = countGo.AddComponent<TextMeshProUGUI>();
            // Repeats: "2x" stamped right on the picture.
            count.fontSize = slotSize * 0.5f;
            count.alignment = TextAlignmentOptions.Center;
            count.color = new Color(1f, 0.95f, 0.8f);
            count.outlineWidth = 0.35f;
            count.outlineColor = new Color32(30, 8, 12, 255);
            count.raycastTarget = false;
            var crt = count.rectTransform;
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            countGo.SetActive(false);

            _slots.Add((item, rt, count, 1));
            if (animate) Pop(rt);
        }

        // Pops in with an overshoot and a brief warm flash.
        private void Pop(RectTransform slot)
        {
            slot.DOKill(true);
            slot.localScale = Vector3.one * 0.2f;
            slot.DOScale(1f, 0.35f).SetEase(Ease.OutBack, 2.2f).SetUpdate(true).SetLink(slot.gameObject);
            var back = slot.GetComponent<Image>();
            if (back == null) return;
            DOTween.Kill(back);
            back.color = new Color(1f, 0.85f, 0.45f, 0.95f);
            DOTween.To(() => back.color, c => back.color = c, SlotColor, 0.45f).SetTarget(back).SetUpdate(true).SetLink(slot.gameObject);
        }
    }
}
