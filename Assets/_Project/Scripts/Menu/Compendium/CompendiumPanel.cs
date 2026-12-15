using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Localization;
using Elevator.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.Menu.Compendium
{
    /// <summary>
    /// "Elevator Field Manual": 4 category tabs, a scrollable card grid (left) and an
    /// inspector page (right). Slides in/out with unscaled DOTween so it also works paused.
    /// </summary>
    public sealed class CompendiumPanel : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private CompendiumDatabaseSO database;

        [Header("Panel")]
        [SerializeField] private RectTransform panel;
        [Tooltip("Soft light behind the book; a sibling, so it is shown only while the panel is.")]
        [SerializeField] private GameObject backGlow;
        [SerializeField] private Vector2 shownPos = Vector2.zero;
        [SerializeField] private Vector2 hiddenPos = new Vector2(0f, -1150f);

        [Header("Tabs (Skills, Weapons, Items, Mini-Games, Threats)")]
        [SerializeField] private Button[] tabButtons = new Button[5];
        [SerializeField] private Color tabSelected = new Color(0.85f, 0.47f, 0.14f);
        [SerializeField] private Color tabIdle = new Color(0.25f, 0.2f, 0.17f);
        [Tooltip("Optional drawn tab states (sprite swap instead of a tint).")]
        [SerializeField] private Sprite tabIdleSprite;
        [SerializeField] private Sprite tabSelectedSprite;

        [Header("Grid")]
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private RectTransform gridContent;
        [SerializeField] private CompendiumCardView cardTemplate;

        [Header("Inspector")]
        [SerializeField] private GameObject detailRoot;
        [SerializeField] private TMP_Text emptyLabel;
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailBadge;
        [SerializeField] private TMP_Text detailStats;
        [SerializeField] private TMP_Text detailBody;
        [SerializeField] private ScrollRect detailScroll;

        [Header("Close")]
        [SerializeField] private Button backButton;

        [Header("Audio")]
        [SerializeField] private SoundCue openSound;
        [SerializeField] private SoundCue closeSound;
        [SerializeField] private SoundCue tabSound;
        [SerializeField] private SoundCue cardSound;

        private readonly List<CompendiumCardView> _cards = new List<CompendiumCardView>();
        private List<CompendiumEntry> _entries = new List<CompendiumEntry>();
        private CompendiumTab _tab = CompendiumTab.Weapons;
        private int _selected = -1;
        private bool _open;

        /// <summary>BACK pressed. The owner decides when to call Close (menu sequencing).</summary>
        public event Action BackRequested;

        public bool IsOpen => _open;
        public CompendiumTab CurrentTab => _tab;
        public int EntryCount => _entries.Count;

        private void Awake()
        {
            if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);
            Restyle();
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int tab = i;
                if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => OnTabClicked((CompendiumTab)tab));
            }
            if (backButton != null) backButton.onClick.AddListener(OnBack);
            panel.anchoredPosition = hiddenPos;
            gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ look

        private static readonly Color PlateFill = new Color(0.03f, 0.05f, 0.07f, 0.4f); // see-through so the manual book pages show
        private static readonly Color PlateRim = new Color(0.91f, 0.76f, 0.48f, 0.03f); // linear blending: even a faint gold rim tints the whole plate
        private RectTransform _badge;

        /// <summary>
        /// Calmer layout, done in code so every scene with the manual gets it without a rebuild:
        /// the patterned plates become dark rounded ones with a thin gold rim, the grid is sized
        /// to fill its plate exactly (no tiles under the edge), the cards get the clean tile look
        /// and the inspector's texts shrink or trim instead of spilling.
        /// </summary>
        private void Restyle()
        {
            if (scroll != null)
            {
                // Icons sit straight on the book's left page.
                if (scroll.transform.parent.TryGetComponent(out Image listPlate)) listPlate.enabled = false;
                var srt = (RectTransform)scroll.transform;
                srt.offsetMin = new Vector2(18f, 18f);
                srt.offsetMax = new Vector2(-18f, -18f);
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 30f;
            }
            if (gridContent != null)
            {
                var grid = gridContent.GetComponent<GridLayoutGroup>();
                if (grid != null && scroll != null)
                {
                    const int cols = 3;
                    const float pad = 10f, gap = 20f;
                    float width = ((RectTransform)scroll.transform.parent).rect.width - 36f;
                    float cell = Mathf.Floor((width - pad * 2f - gap * (cols - 1)) / cols);
                    grid.padding = new RectOffset((int)pad, (int)pad, (int)pad, (int)pad);
                    grid.spacing = new Vector2(gap, gap);
                    grid.cellSize = new Vector2(cell, cell);
                    grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    grid.constraintCount = cols;
                    grid.childAlignment = TextAnchor.UpperLeft;
                }
            }
            if (cardTemplate != null) cardTemplate.ApplyStyle();

            if (detailRoot != null)
            {
                // The inspector sits straight on the book page: no plate, no icon box, only a soft glow.
                if (detailRoot.transform.parent.TryGetComponent(out Image detailPlate)) detailPlate.enabled = false;
                if (detailIcon != null && detailIcon.transform.parent != null)
                {
                    Transform frame = detailIcon.transform.parent;
                    var fi = frame.GetComponent<Image>();
                    if (fi != null) fi.enabled = false;
                    Transform back = frame.Find("Simge_Arkaplan");
                    if (back != null)
                    {
                        var b = back.GetComponent<Image>();
                        if (b != null) b.enabled = false;
                    }
                    Image glow = NewImage(frame, "Simge_Işığı", UiShapes.SoftDot, new Color(0.45f, 0.6f, 1f, 0.3f));
                    glow.transform.SetSiblingIndex(detailIcon.transform.GetSiblingIndex());
                    glow.rectTransform.anchorMin = Vector2.zero; glow.rectTransform.anchorMax = Vector2.one;
                    glow.rectTransform.offsetMin = new Vector2(-10f, -10f); glow.rectTransform.offsetMax = new Vector2(10f, 10f);
                    var irt = detailIcon.rectTransform;
                    irt.offsetMin = new Vector2(30f, 30f); irt.offsetMax = new Vector2(-30f, -30f);
                }
                if (detailTitle != null)
                {
                    detailTitle.color = TextLight;
                    detailTitle.enableAutoSizing = true;
                    detailTitle.fontSizeMin = 24f; detailTitle.fontSizeMax = 40f;
                    detailTitle.textWrappingMode = TextWrappingModes.NoWrap;
                    detailTitle.overflowMode = TextOverflowModes.Ellipsis;
                }
                if (detailBadge != null && detailBadge.transform.parent != null)
                {
                    _badge = (RectTransform)detailBadge.transform.parent;
                    var bi = _badge.GetComponent<Image>();
                    if (bi != null) { bi.sprite = UiShapes.Rounded; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 1.6f; bi.color = new Color(0.12f, 0.18f, 0.75f, 1f); }
                    _badge.sizeDelta = new Vector2(_badge.sizeDelta.x, 32f);
                    detailBadge.enableAutoSizing = false;
                    detailBadge.fontSize = 17f;
                    detailBadge.color = TextLight;
                    detailBadge.characterSpacing = 6f;
                    detailBadge.textWrappingMode = TextWrappingModes.NoWrap;
                    detailBadge.alignment = TextAlignmentOptions.Center;
                }
                if (detailStats != null)
                {
                    detailStats.color = TextBody;
                    detailStats.enableAutoSizing = true;
                    detailStats.fontSizeMin = 15f; detailStats.fontSizeMax = 22f;
                    detailStats.overflowMode = TextOverflowModes.Ellipsis;
                }
                Transform rule = detailRoot.transform.Find("Gövde_Çizgi");
                if (rule != null)
                {
                    var ri = rule.GetComponent<Image>();
                    if (ri != null) ri.color = new Color(0.55f, 0.7f, 1f, 0.35f);
                if (detailBody != null) detailBody.color = TextBody;
                }
                if (detailScroll != null)
                {
                    detailScroll.horizontal = false;
                    detailScroll.movementType = ScrollRect.MovementType.Clamped;
                    detailScroll.scrollSensitivity = 30f;
                }
            }
        }

        // Text colours of the blue menu bars, so the manual reads like the rest of the UI.
        private static readonly Color TextLight = new Color(0.95f, 0.96f, 1f, 1f);
        private static readonly Color TextBody = new Color(0.84f, 0.89f, 0.96f, 1f);

        /// <summary>Dark rounded plate with a thin gold rim in place of a patterned sign.</summary>
        private static void Plate(RectTransform rt)
        {
            if (rt == null) return;
            var img = rt.GetComponent<Image>();
            if (img == null) return;
            img.sprite = UiShapes.Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.7f; // a little rounder at this size
            img.color = PlateRim;
            Image fill = NewImage(rt, "Plaka_Dolgu", UiShapes.Rounded, PlateFill);
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 0.7f;
            fill.transform.SetAsFirstSibling();
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(2f, 2f); fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
        }

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private void OnEnable()
        {
            Loc.LanguageChanged += RefreshTexts;
            if (backGlow != null) backGlow.SetActive(true);
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= RefreshTexts;
            if (backGlow != null) backGlow.SetActive(false);
        }

        // ------------------------------------------------------------------ open / close

        public Tween Open()
        {
            gameObject.SetActive(true);
            _open = true;
            SetInteractable(false);
            ShowTab(_tab);
            panel.DOKill();
            panel.anchoredPosition = hiddenPos;
            panel.localScale = Vector3.one * 0.92f;
            // No sound on opening the manual (removed by request).
            return DOTween.Sequence()
                .Append(DOTween.To(() => panel.anchoredPosition, v => panel.anchoredPosition = v, shownPos, 0.55f).SetEase(Ease.OutBack))
                .Join(DOTween.To(() => panel.localScale, v => panel.localScale = v, Vector3.one, 0.55f).SetEase(Ease.OutBack))
                .OnComplete(() => SetInteractable(true))
                .SetTarget(panel).SetUpdate(true).SetLink(gameObject);
        }

        public Tween Close()
        {
            SetInteractable(false);
            panel.DOKill();
            closeSound.Play();
            return DOTween.Sequence()
                .Append(DOTween.To(() => panel.anchoredPosition, v => panel.anchoredPosition = v, hiddenPos, 0.4f).SetEase(Ease.InBack))
                .Join(DOTween.To(() => panel.localScale, v => panel.localScale = v, Vector3.one * 0.92f, 0.4f).SetEase(Ease.InQuad))
                .OnComplete(() =>
                {
                    _open = false;
                    gameObject.SetActive(false);
                })
                .SetTarget(panel).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Esc / gamepad back: same as the BACK button, ignored while the panel animates.</summary>
        public void PressBack()
        {
            if (backButton == null || backButton.interactable) OnBack();
        }

        private void OnBack()
        {
            if (!_open) return;
            BackRequested?.Invoke();
        }

        private void SetInteractable(bool on)
        {
            foreach (Button b in tabButtons) if (b != null) b.interactable = on;
            if (backButton != null) backButton.interactable = on;
            foreach (CompendiumCardView c in _cards) c.GetComponent<Button>().interactable = on;
        }

        // ------------------------------------------------------------------ tabs / cards

        private void OnTabClicked(CompendiumTab tab)
        {
            if (tab == _tab) return;
            tabSound.Play();
            ShowTab(tab);
        }

        public void ShowTab(CompendiumTab tab)
        {
            _tab = tab;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (tabButtons[i] == null) continue;
                tabButtons[i].image.color = i == (int)tab ? tabSelected : tabIdle;
                if (tabIdleSprite != null && tabSelectedSprite != null)
                    tabButtons[i].image.sprite = i == (int)tab ? tabSelectedSprite : tabIdleSprite;
            }

            _entries = CompendiumEntries.Build(database, tab);
            while (_cards.Count < _entries.Count)
            {
                CompendiumCardView card = Instantiate(cardTemplate, gridContent);
                card.name = $"Card_{_cards.Count}";
                _cards.Add(card);
            }
            for (int i = 0; i < _cards.Count; i++)
            {
                bool used = i < _entries.Count;
                _cards[i].gameObject.SetActive(used);
                if (used) _cards[i].Bind(_entries[i], i, OnCardClicked);
            }
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            Select(_entries.Count > 0 ? 0 : -1, playSound: false);
        }

        private void OnCardClicked(CompendiumCardView card)
        {
            if (card.Index == _selected) return;
            Select(card.Index, playSound: true);
        }

        public void Select(int index, bool playSound)
        {
            _selected = index;
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].gameObject.activeSelf) _cards[i].SetSelected(i == index);
            }
            // No card sound of its own: the card is a button and every button plays the shared click.
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            bool has = _selected >= 0 && _selected < _entries.Count;
            if (detailRoot != null) detailRoot.SetActive(has);
            if (emptyLabel != null)
            {
                emptyLabel.gameObject.SetActive(!has);
                emptyLabel.text = Loc.Get("ui.archive.empty");
            }
            if (!has) return;

            CompendiumEntry e = _entries[_selected];
            detailIcon.sprite = e.Icon;
            detailIcon.color = e.Icon != null ? e.IconTint : new Color(0f, 0f, 0f, 0f);
            detailIcon.preserveAspect = true;
            CompendiumCardView.Tilt(detailIcon.rectTransform, e.IconAngle);
            detailTitle.text = e.Title();
            detailBadge.text = e.Badge();
            if (_badge != null)
            {
                // Pill fits its word.
                detailBadge.ForceMeshUpdate();
                _badge.sizeDelta = new Vector2(Mathf.Clamp(detailBadge.preferredWidth + 34f, 90f, 360f), _badge.sizeDelta.y);
                _badge.gameObject.SetActive(!string.IsNullOrEmpty(detailBadge.text));
            }
            detailStats.text = e.Details();
            detailBody.text = e.Body();
            if (detailScroll != null) detailScroll.verticalNormalizedPosition = 1f;
            PopIcon();

            RectTransform rt = detailRoot != null ? (RectTransform)detailRoot.transform : null;
            if (rt != null)
            {
                rt.DOKill();
                CanvasGroup g = detailRoot.GetComponent<CanvasGroup>();
                if (g != null)
                {
                    g.alpha = 0f;
                    DOTween.To(() => g.alpha, a => g.alpha = a, 1f, 0.18f).SetTarget(rt).SetUpdate(true).SetLink(detailRoot);
                }
            }
        }

        /// <summary>The picked entry's icon pops in: small and turned a little, then settles with a bounce.</summary>
        private void PopIcon()
        {
            if (detailIcon == null || !_open) return;
            Transform frame = detailIcon.transform.parent;
            if (frame == null) return;
            frame.DOKill();
            frame.localScale = Vector3.one * 0.82f;
            frame.localRotation = Quaternion.Euler(0f, 0f, -6f);
            DOTween.Sequence()
                .Append(frame.DOScale(1f, 0.32f).SetEase(Ease.OutBack, 2.2f))
                .Join(frame.DOLocalRotate(Vector3.zero, 0.38f).SetEase(Ease.OutElastic, 1.1f, 0.5f))
                .SetTarget(frame).SetUpdate(true).SetLink(frame.gameObject);
            Transform glow = frame.Find("Simge_Işığı");
            if (glow != null)
            {
                glow.DOKill();
                glow.localScale = Vector3.one * 1.35f;
                glow.DOScale(1f, 0.45f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(glow.gameObject);
            }
        }

        private void RefreshTexts()
        {
            if (!_open) return;
            foreach (CompendiumCardView c in _cards) if (c.gameObject.activeSelf) c.RefreshText();
            RefreshDetail();
        }
    }
}
