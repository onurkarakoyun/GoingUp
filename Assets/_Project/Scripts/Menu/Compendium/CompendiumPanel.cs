using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Localization;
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
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int tab = i;
                if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => OnTabClicked((CompendiumTab)tab));
            }
            if (backButton != null) backButton.onClick.AddListener(OnBack);
            panel.anchoredPosition = hiddenPos;
            gameObject.SetActive(false);
        }

        private void OnEnable() => Loc.LanguageChanged += RefreshTexts;
        private void OnDisable() => Loc.LanguageChanged -= RefreshTexts;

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
            openSound.Play();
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
            if (playSound) cardSound.Play();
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
            detailStats.text = e.Details();
            detailBody.text = e.Body();
            if (detailScroll != null) detailScroll.verticalNormalizedPosition = 1f;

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

        private void RefreshTexts()
        {
            if (!_open) return;
            foreach (CompendiumCardView c in _cards) if (c.gameObject.activeSelf) c.RefreshText();
            RefreshDetail();
        }
    }
}
