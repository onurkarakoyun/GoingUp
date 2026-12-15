using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Core.Localization;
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

        [Header("Hover Tooltip")]
        [SerializeField] private TMP_FontAsset titleFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private float tooltipWidth = 380f;

        private readonly List<GameObject> _cells = new List<GameObject>();
        private readonly List<GameObject> _skillCells = new List<GameObject>();
        private GameObject _weaponCell;
        private string _weaponId;

        // What each cell shows on hover: localization key prefix plus fallbacks.
        private readonly Dictionary<GameObject, (string key, string name, string desc)> _info =
            new Dictionary<GameObject, (string, string, string)>();
        private RectTransform _tip;
        private TMP_Text _tipTitle, _tipBody;
        private GameObject _hovered;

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
                _info.Remove(_cells[_cells.Count - 1]);
                Destroy(_cells[_cells.Count - 1]);
                _cells.RemoveAt(_cells.Count - 1);
            }
            for (int i = 0; i < order.Count; i++)
            {
                if (i >= _cells.Count) _cells.Add(CreateCell(container));
                int c = counts[order[i].Id];
                Apply(_cells[i], $"ItemCell_{order[i].Id}", order[i].Icon, c > 1 ? "x" + c : "");
                _info[_cells[i]] = ($"item.{order[i].Id}", order[i].ItemName, order[i].Description);
            }
        }

        private void OnWeapon(WeaponHudInfo info)
        {
            if (weaponContainer == null || info.Id == _weaponId) return; // combo/reload updates repeat the id
            _weaponId = info.Id;
            if (_weaponCell == null) _weaponCell = CreateCell(weaponContainer);
            Apply(_weaponCell, $"Weapon_{info.Id}", info.Icon, "");
            _info[_weaponCell] = ($"weapon.{info.Id}", info.FallbackName, "");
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
                _info[_skillCells[shown]] = ($"skill.{skill.name}", skill.SkillName, skill.Description);
                shown++;
            }
            for (int i = shown; i < _skillCells.Count; i++) _skillCells[i].SetActive(false);
        }

        // ------------------------------------------------------------------ hover tooltip

        private void Update()
        {
            Vector2 screen = default;
            GameObject hit = Visible() ? CellUnderMouse(out screen) : null;
            if (hit == null)
            {
                if (_tip != null) _tip.gameObject.SetActive(false);
                _hovered = null;
                return;
            }
            if (_tip == null) BuildTip();
            if (hit != _hovered)
            {
                _hovered = hit;
                var (key, name, desc) = _info[hit];
                _tipTitle.text = Loc.Upper(Loc.Get(key + ".name", name));
                string body = Loc.Get(key + ".desc", desc);
                _tipBody.text = body;
                _tipBody.gameObject.SetActive(!string.IsNullOrEmpty(body));
                _tip.gameObject.SetActive(true);
                _tip.SetAsLastSibling();
                LayoutRebuilder.ForceRebuildLayoutImmediate(_tip);
            }
            PlaceTip(screen);
        }

        // Tab held: the overlay groups fade this panel in.
        private bool Visible()
        {
            CanvasGroup g = GetComponentInParent<CanvasGroup>();
            return g == null || g.alpha > 0.6f;
        }

        private GameObject CellUnderMouse(out Vector2 screen)
        {
            screen = default;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return null;
            screen = mouse.position.ReadValue();
            Camera cam = UiCamera();
            foreach (KeyValuePair<GameObject, (string, string, string)> kv in _info)
            {
                if (kv.Key == null || !kv.Key.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)kv.Key.transform, screen, cam)) return kv.Key;
            }
            return null;
        }

        private Camera UiCamera()
        {
            Canvas c = GetComponentInParent<Canvas>();
            c = c != null ? c.rootCanvas : null;
            return c == null || c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        }

        private void PlaceTip(Vector2 screen)
        {
            var canvasRt = (RectTransform)_tip.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, UiCamera(), out Vector2 local);
            Rect r = canvasRt.rect;
            Vector2 size = _tip.rect.size;
            // Right of and below the cursor; flipped when it would leave the screen.
            float x = local.x + 24f, y = local.y - 24f;
            if (x + size.x > r.xMax - 12f) x = local.x - 24f - size.x;
            if (y - size.y < r.yMin + 12f) y = local.y + 24f + size.y;
            _tip.anchoredPosition = new Vector2(x, y);
        }

        private void BuildTip()
        {
            Canvas root = GetComponentInParent<Canvas>().rootCanvas;
            var go = new GameObject("Eşya_İpucu", typeof(RectTransform));
            _tip = (RectTransform)go.transform;
            _tip.SetParent(root.transform, false);
            _tip.anchorMin = _tip.anchorMax = new Vector2(0.5f, 0.5f);
            _tip.pivot = new Vector2(0f, 1f);
            // Same card as the puzzle guide: navy plate with a thin blue rim.
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.035f, 0.05f, 0.19f, 0.95f);
            bg.raycastTarget = false;
            var rim = go.AddComponent<Outline>();
            rim.effectColor = new Color(0.55f, 0.7f, 1f, 0.85f);
            rim.effectDistance = new Vector2(2f, -2f);
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 14, 16);
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fit = go.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _tip.sizeDelta = new Vector2(tooltipWidth, 0f);
            _tipTitle = TipText("Başlık", titleFont, 26f, new Color(0.55f, 0.7f, 1f));
            _tipBody = TipText("Gövde", bodyFont, 21f, new Color(0.84f, 0.89f, 0.96f));
            go.SetActive(false);
        }

        private TMP_Text TipText(string name, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_tip, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.enableWordWrapping = true;
            t.raycastTarget = false;
            return t;
        }

        private void OnDestroy()
        {
            if (_tip != null) Destroy(_tip.gameObject);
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
