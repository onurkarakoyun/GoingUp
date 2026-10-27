using System;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Localization;
using Elevator.Core.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.Menu
{
    /// <summary>
    /// Hades-style PLAY screen: four save slot cards. An empty slot starts a new game; a used one
    /// asks "Continue / Start over" (start over asks once more before wiping the slot).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class SaveSlotPanel : MonoBehaviour
    {
        [Serializable]
        public sealed class SlotCard
        {
            public Button Button;
            public GameObject FilledRoot;
            public GameObject EmptyRoot;
            public TMP_Text Details;
            public RectTransform Root;
            public Button DeleteButton;
        }

        [SerializeField] private RectTransform plate;
        [SerializeField] private SlotCard[] cards = new SlotCard[SaveSlots.Count];
        [SerializeField] private Button backButton;

        [Header("Choice popup")]
        [SerializeField] private CanvasGroup popup;
        [SerializeField] private TMP_Text popupTitle;
        [SerializeField] private TMP_Text popupBody;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private TMP_Text restartLabel;
        [SerializeField] private Button popupBackButton;

        [SerializeField] private SoundCue clickSound;

        private CanvasGroup _group;
        private int _pending = -1;
        private bool _confirmWipe;
        private bool _deleteOnly; // popup opened from the card's delete button

        /// <summary>slot, isNewGame. The panel is already closing.</summary>
        public event Action<int, bool> SlotChosen;
        public event Action BackRequested;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = _group.blocksRaycasts = false;
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = i;
                if (cards[i]?.Button != null) cards[i].Button.onClick.AddListener(() => OnCard(slot));
                if (cards[i]?.DeleteButton != null) cards[i].DeleteButton.onClick.AddListener(() => OnDelete(slot));
            }
            if (backButton != null) backButton.onClick.AddListener(() => { clickSound.Play(); BackRequested?.Invoke(); });
            if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
            if (restartButton != null) restartButton.onClick.AddListener(OnRestart);
            if (popupBackButton != null) popupBackButton.onClick.AddListener(() => { clickSound.Play(); ShowPopup(false); });
            ShowPopup(false, instant: true);
            gameObject.SetActive(false);
        }

        private void OnEnable() => Loc.LanguageChanged += Refresh;
        private void OnDisable() => Loc.LanguageChanged -= Refresh;

        public Tween Open()
        {
            gameObject.SetActive(true);
            Refresh();
            ShowPopup(false, instant: true);
            _group.DOKill();
            _group.interactable = _group.blocksRaycasts = true;
            Sequence s = DOTween.Sequence().SetLink(gameObject).SetUpdate(true);
            s.Append(DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.25f));
            if (plate != null)
            {
                plate.localScale = Vector3.one * 0.92f;
                s.Join(plate.DOScale(1f, 0.35f).SetEase(Ease.OutBack));
            }
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform r = cards[i]?.Root;
                if (r == null) continue;
                r.localScale = new Vector3(1f, 0f, 1f);
                s.Insert(0.1f + i * 0.07f, r.DOScaleY(1f, 0.3f).SetEase(Ease.OutBack));
            }
            return s;
        }

        public Tween Close()
        {
            _group.interactable = _group.blocksRaycasts = false;
            _group.DOKill();
            return DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, 0.2f).SetUpdate(true).SetTarget(_group).SetLink(gameObject)
                .OnComplete(() => gameObject.SetActive(false));
        }

        // ------------------------------------------------------------------ cards

        private void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
            {
                SlotCard c = cards[i];
                if (c == null) continue;
                SlotInfo info = SaveSlots.Info(i);
                if (c.FilledRoot != null) c.FilledRoot.SetActive(info.Exists);
                if (c.EmptyRoot != null) c.EmptyRoot.SetActive(!info.Exists);
                if (c.Details != null && info.Exists) c.Details.text = Describe(info);
                if (c.DeleteButton != null) c.DeleteButton.gameObject.SetActive(info.Exists);
            }
        }

        private static string Describe(SlotInfo info)
        {
            string H(string key, string fb) => $"<color=#D97724>{Loc.Get(key, fb)}</color>";
            string place = info.LastFloor > 0
                ? string.Format(Loc.Get("ui.slots.floor", "Floor {0}"), info.LastFloor)
                : Loc.Get("ui.slots.hub", "The Elevator");
            string date = info.LastPlayed == DateTime.MinValue ? "-" : info.LastPlayed.ToString("dd MMM yyyy  HH:mm");
            return $"{H("ui.slots.location", "LOCATION:")}\n{place}\n\n" +
                   $"{H("ui.slots.attempts", "ESCAPE ATTEMPTS:")}\n{info.Attempts}\n\n" +
                   $"{H("ui.slots.scrap", "SCRAP:")}\n{info.Scrap}\n\n" +
                   $"{H("ui.slots.last", "LAST PLAYED:")}\n{date}";
        }

        private void OnCard(int slot)
        {
            clickSound.Play();
            if (!SaveSlots.Exists(slot))
            {
                Choose(slot, true);
                return;
            }
            _pending = slot;
            _confirmWipe = false;
            _deleteOnly = false;
            ShowPopup(true);
        }

        private void OnDelete(int slot)
        {
            clickSound.Play();
            if (!SaveSlots.Exists(slot)) return;
            _pending = slot;
            _confirmWipe = true;
            _deleteOnly = true;
            ShowPopup(true);
        }

        private void OnContinue()
        {
            clickSound.Play();
            if (_confirmWipe)
            {
                // "Keep it": back to the first question (or just close when only deleting).
                if (_deleteOnly) { ShowPopup(false); return; }
                _confirmWipe = false;
                FillPopup();
                return;
            }
            Choose(_pending, false);
        }

        private void OnRestart()
        {
            clickSound.Play();
            if (!_confirmWipe)
            {
                _confirmWipe = true;
                FillPopup();
                return;
            }
            SaveSlots.Delete(_pending);
            if (_deleteOnly)
            {
                ShowPopup(false);
                Refresh();
                return;
            }
            Choose(_pending, true);
        }

        private void Choose(int slot, bool isNew)
        {
            ShowPopup(false);
            SlotChosen?.Invoke(slot, isNew);
        }

        // ------------------------------------------------------------------ popup

        private void ShowPopup(bool on, bool instant = false)
        {
            if (popup == null) return;
            if (on) FillPopup();
            popup.DOKill();
            popup.interactable = popup.blocksRaycasts = on;
            if (instant) popup.alpha = on ? 1f : 0f;
            else DOTween.To(() => popup.alpha, a => popup.alpha = a, on ? 1f : 0f, 0.15f).SetUpdate(true).SetTarget(popup).SetLink(gameObject);
            foreach (SlotCard c in cards)
            {
                if (c?.Button != null) c.Button.interactable = !on;
                if (c?.DeleteButton != null) c.DeleteButton.interactable = !on;
            }
            if (backButton != null) backButton.interactable = !on;
        }

        private void FillPopup()
        {
            int shown = _pending + 1;
            if (popupTitle != null) popupTitle.text = string.Format(Loc.Get("ui.slots.slot", "SLOT {0}"), shown);
            if (_confirmWipe)
            {
                if (popupBody != null) popupBody.text = Loc.Get("ui.slots.wipe.body", "Everything in this slot will be lost: scrap, upgrades, history. Sure?");
                if (continueLabel != null) continueLabel.text = Loc.Get("ui.slots.wipe.no", "KEEP IT");
                if (restartLabel != null) restartLabel.text = Loc.Get("ui.slots.wipe.yes", "YES, WIPE IT");
            }
            else
            {
                if (popupBody != null) popupBody.text = Loc.Get("ui.slots.choice.body", "Continue where you left off, or start over?");
                if (continueLabel != null) continueLabel.text = Loc.Get("ui.slots.continue", "CONTINUE");
                if (restartLabel != null) restartLabel.text = Loc.Get("ui.slots.restart", "START OVER");
            }
        }
    }
}
