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
        [SerializeField] private Sprite slotTexture; // grunge bar texture, same as the skill diamonds
        [SerializeField, Min(16f)] private float slotSize = 64f;
        [SerializeField, Min(0f)] private float gap = 8f;
        [SerializeField, Min(1)] private int perRow = 4;

        private static readonly Color SlotColor = new Color(0.07f, 0.1f, 0.42f, 0.97f); // menu-bar blue
        private static readonly Color RimColor = new Color(0.55f, 0.7f, 1f, 1f);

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
            ItemData.Removed += OnRemoved;
        }

        private void OnDisable()
        {
            if (itemCollected != null) itemCollected.Raised -= OnCollected;
            ItemData.Removed -= OnRemoved;
        }

        // A used-up item leaves the bar; the rest close the gap.
        private void OnRemoved(ItemData item)
        {
            int i = _slots.FindIndex(s => s.item == item);
            if (i < 0) return;
            var s = _slots[i];
            if (s.n > 1)
            {
                s.n--;
                _slots[i] = s;
                s.count.text = s.n + "x";
                s.count.gameObject.SetActive(s.n > 1);
                return;
            }
            Destroy(s.slot.gameObject);
            _slots.RemoveAt(i);
            for (int k = 0; k < _slots.Count; k++)
                _slots[k].slot.anchoredPosition = new Vector2((k % perRow) * (slotSize + gap), -(k / perRow) * (slotSize + gap));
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

            // Sharp ice-blue rim with the grunge texture inside, like the skill diamonds.
            var rim = go.AddComponent<Image>();
            rim.color = RimColor;
            rim.raycastTarget = false;
            var backGo = new GameObject("Back", typeof(RectTransform));
            backGo.transform.SetParent(rt, false);
            var back = backGo.AddComponent<Image>();
            back.sprite = slotTexture;
            back.color = SlotColor;
            back.raycastTarget = false;
            var brt = back.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.one * 3f; brt.offsetMax = -Vector2.one * 3f;

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(rt, false);
            var icon = iconGo.AddComponent<Image>();
            icon.sprite = item.Icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var shadow = iconGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.03f, 0.12f, 0.9f);
            shadow.effectDistance = new Vector2(2f, -2f);
            var irt = icon.rectTransform;
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.one * slotSize * 0.1f; irt.offsetMax = -Vector2.one * slotSize * 0.1f;

            var countGo = new GameObject("Count", typeof(RectTransform));
            countGo.transform.SetParent(rt, false);
            var count = countGo.AddComponent<TextMeshProUGUI>();
            // Repeats: "2x" stamped right on the picture.
            count.fontSize = slotSize * 0.5f;
            count.alignment = TextAlignmentOptions.Center;
            count.color = new Color(1f, 0.95f, 0.8f);
            count.outlineWidth = 0.35f;
            count.outlineColor = new Color32(8, 10, 40, 255);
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
            var rim = slot.GetComponent<Image>();
            if (rim == null) return;
            DOTween.Kill(rim);
            rim.color = Color.white;
            DOTween.To(() => rim.color, c => rim.color = c, RimColor, 0.45f).SetTarget(rim).SetUpdate(true).SetLink(slot.gameObject);
        }
    }
}
