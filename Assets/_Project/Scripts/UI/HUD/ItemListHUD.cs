using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Items;
using Elevator.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Tab inventory (Megabonk-style): current weapon, equipped skills, and collected items
    /// grouped with an "xN" count. Rebuilt from events; new pickups pop in.
    /// </summary>
    public sealed class ItemListHUD : MonoBehaviour
    {
        [SerializeField] private StatsChangedChannelSO statsChanged;
        [SerializeField] private ItemCollectedChannelSO itemCollected;
        [SerializeField] private WeaponHudChannelSO weaponChannel;
        [SerializeField] private SkillLoadoutStateSO loadout;
        [SerializeField] private RectTransform container;
        [SerializeField] private RectTransform weaponContainer;
        [SerializeField] private RectTransform skillContainer;

        [Header("Cell Look")]
        [SerializeField] private Sprite frameSprite;
        [SerializeField] private Color frameColor = new Color(0.1f, 0.08f, 0.07f, 0.92f);
        [SerializeField] private Color outlineColor = new Color(1f, 0.82f, 0.45f, 1f);
        [SerializeField] private Vector2 outlineDistance = new Vector2(2f, -2f);
        [SerializeField] private float iconPadding = 8f;

        private readonly List<GameObject> _cells = new List<GameObject>();
        private readonly List<GameObject> _skillCells = new List<GameObject>();
        private GameObject _weaponCell;
        private string _weaponId;

        private void OnEnable()
        {
            if (statsChanged != null) statsChanged.Raised += OnStatsChanged;
            if (itemCollected != null) itemCollected.Raised += OnItemCollected;
            if (weaponChannel != null) weaponChannel.Raised += OnWeapon;
            if (loadout != null) { loadout.SlotChanged += OnSkillSlot; OnSkillSlot(0); }
        }

        private void OnDisable()
        {
            if (statsChanged != null) statsChanged.Raised -= OnStatsChanged;
            if (itemCollected != null) itemCollected.Raised -= OnItemCollected;
            if (weaponChannel != null) weaponChannel.Raised -= OnWeapon;
            if (loadout != null) loadout.SlotChanged -= OnSkillSlot;
        }

        private void OnItemCollected(ItemData item)
        {
            // Stats are rebuilt before this event fires; pop the collected item's cell.
            GameObject cell = _cells.Find(c => c.name == $"ItemCell_{item.Id}");
            if (cell == null) return;
            cell.transform.DOKill(complete: true);
            cell.transform.localScale = Vector3.one * 1.6f;
            cell.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(cell);
        }

        private void OnStatsChanged(StatSnapshot snapshot)
        {
            // Same item picked up twice = one cell with "x2".
            var order = new List<ItemData>();
            var counts = new Dictionary<string, int>();
            foreach (ItemData item in snapshot.Items)
            {
                if (counts.TryGetValue(item.Id, out int n)) counts[item.Id] = n + 1;
                else { counts[item.Id] = 1; order.Add(item); }
            }
            while (_cells.Count > order.Count)
            {
                Destroy(_cells[_cells.Count - 1]);
                _cells.RemoveAt(_cells.Count - 1);
            }
            for (int i = 0; i < order.Count; i++)
            {
                if (i >= _cells.Count) _cells.Add(CreateCell(container));
                int c = counts[order[i].Id];
                Apply(_cells[i], $"ItemCell_{order[i].Id}", order[i].Icon, c > 1 ? "x" + c : "");
            }
        }

        private void OnWeapon(WeaponHudInfo info)
        {
            if (weaponContainer == null || info.Id == _weaponId) return; // combo/reload updates repeat the id
            _weaponId = info.Id;
            if (_weaponCell == null) _weaponCell = CreateCell(weaponContainer);
            Apply(_weaponCell, $"Weapon_{info.Id}", info.Icon, "");
        }

        private void OnSkillSlot(int _)
        {
            if (skillContainer == null || loadout == null) return;
            int shown = 0;
            for (int slot = 0; slot < SkillLoadoutStateSO.SlotCount; slot++)
            {
                SkillData skill = loadout.GetSkill(slot);
                if (skill == null) continue;
                if (shown >= _skillCells.Count) _skillCells.Add(CreateCell(skillContainer));
                _skillCells[shown].SetActive(true);
                Apply(_skillCells[shown], $"Skill_{skill.name}", skill.Icon, "");
                shown++;
            }
            for (int i = shown; i < _skillCells.Count; i++) _skillCells[i].SetActive(false);
        }

        private GameObject CreateCell(RectTransform parent)
        {
            var cell = new GameObject("Cell", typeof(RectTransform));
            cell.transform.SetParent(parent, false);
            // Sharp rim in the outline colour, the frame texture inset inside it.
            var rim = cell.AddComponent<Image>();
            rim.color = outlineColor;
            rim.raycastTarget = false;
            var backGo = new GameObject("Back", typeof(RectTransform));
            backGo.transform.SetParent(cell.transform, false);
            var backRt = (RectTransform)backGo.transform;
            backRt.anchorMin = Vector2.zero;
            backRt.anchorMax = Vector2.one;
            backRt.offsetMin = Vector2.one * 3f;
            backRt.offsetMax = -Vector2.one * 3f;
            var frame = backGo.AddComponent<Image>();
            frame.sprite = frameSprite;
            frame.color = frameColor;
            frame.raycastTarget = false;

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
            var outline = iconGo.AddComponent<Shadow>();
            outline.effectColor = new Color(0.02f, 0.03f, 0.12f, 0.9f); // dark drop so icons read on the blue
            outline.effectDistance = outlineDistance;

            var countGo = new GameObject("Count", typeof(RectTransform));
            countGo.transform.SetParent(cell.transform, false);
            var countRt = (RectTransform)countGo.transform;
            countRt.anchorMin = countRt.anchorMax = countRt.pivot = new Vector2(1f, 0f);
            countRt.anchoredPosition = new Vector2(-2f, 0f);
            countRt.sizeDelta = new Vector2(60f, 26f);
            var count = countGo.AddComponent<TextMeshProUGUI>();
            count.fontSize = 20f;
            count.fontStyle = FontStyles.Bold;
            count.alignment = TextAlignmentOptions.BottomRight;
            count.outlineWidth = 0.25f;
            count.outlineColor = new Color32(0, 0, 0, 255);
            count.raycastTarget = false;
            return cell;
        }

        private static void Apply(GameObject cell, string name, Sprite sprite, string count)
        {
            cell.name = name;
            Image icon = cell.transform.Find("Icon").GetComponent<Image>();
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            cell.transform.Find("Count").GetComponent<TMP_Text>().text = count;
        }
    }
}
