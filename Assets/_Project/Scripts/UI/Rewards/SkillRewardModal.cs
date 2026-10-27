using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Core.Localization;
using Elevator.Core.Timing;
using Elevator.Input;
using Elevator.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Mini-boss reward: 3 skill cards. Each skill lives in its own slot (Space/Q/E);
    /// picking one over an occupied slot asks for "Replace X with Y". Pauses the game while open.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class SkillRewardModal : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private VoidEventChannelSO openTrigger;
        [SerializeField] private SkillPoolSO pool;
        [Tooltip("Current floor gates strong skills (SkillData.MinFloor).")]
        [SerializeField] private Elevator.Core.Save.RunStateSO runState;
        [SerializeField] private SkillLoadoutStateSO loadout;
        [SerializeField] private InputReaderSO input;
        [SerializeField, Min(0f)] private float openDelay = 1.2f;

        [Header("Cards")]
        [SerializeField] private SkillCardView[] cards = new SkillCardView[3];
        [SerializeField] private Button skipButton;

        [Header("Replace Confirmation")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private TMP_Text confirmText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;

        private CanvasGroup _group;
        private SkillData _pending;
        private bool _open;

        public bool IsOpen => _open;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            SetVisible(false, instant: true);

            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                if (cards[i] != null) cards[i].Button.onClick.AddListener(() => OnCardClicked(index));
            }
            if (skipButton != null) skipButton.onClick.AddListener(Close);
            if (confirmButton != null) confirmButton.onClick.AddListener(ConfirmReplace);
            if (backButton != null) backButton.onClick.AddListener(CancelReplace);
        }

        private void OnEnable()
        {
            if (openTrigger != null) openTrigger.Raised += OnTrigger;
        }

        private void OnDisable()
        {
            if (openTrigger != null) openTrigger.Raised -= OnTrigger;
            if (_open) Close();
        }

        private void OnTrigger()
        {
            DOVirtual.DelayedCall(openDelay, Open).SetLink(gameObject);
        }

        public void Open()
        {
            if (_open) return;
            _open = true;

            var equipped = new List<SkillData>();
            for (int i = 0; i < SkillLoadoutStateSO.SlotCount; i++)
            {
                SkillData s = loadout.GetSkill(i);
                if (s != null) equipped.Add(s);
            }

            int floor = runState != null && runState.HasActiveRun ? runState.Data.CurrentFloor : int.MaxValue;
            List<SkillData> offer = pool.Draw(cards.Length, equipped, floor);
            for (int i = 0; i < cards.Length; i++)
            {
                SkillData skill = i < offer.Count ? offer[i] : null;
                SkillData current = skill != null ? loadout.GetSkill((int)skill.Slot) : null;
                cards[i].Show(skill, current);
            }

            if (confirmPanel != null) confirmPanel.SetActive(false);
            GameTime.Pause(this);
            if (input != null) input.DisableGameplay();
            SetVisible(true, instant: false);
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            _pending = null;
            GameTime.Resume(this);
            if (input != null) input.EnableGameplay();
            SetVisible(false, instant: false);
        }

        /// <summary>Test hook: same as clicking card <paramref name="index"/>.</summary>
        public void ChooseCard(int index) => OnCardClicked(index);

        /// <summary>Test hook: same as clicking Confirm in the replace prompt.</summary>
        public void ConfirmPending() => ConfirmReplace();

        private void OnCardClicked(int index)
        {
            SkillData skill = cards[index].Skill;
            if (skill == null) return;

            SkillData current = loadout.GetSkill((int)skill.Slot);
            if (current != null && current != skill)
            {
                _pending = skill;
                confirmText.text = string.Format(Loc.Get("ui.reward.confirm", "Replace {0} with {1} on [{2}]?"),
                    $"<color=#FF7766>{SkillCardView.Name(current)}</color>", $"<color=#77FF88>{SkillCardView.Name(skill)}</color>", SkillData.KeyLabel(skill.Slot));
                confirmPanel.SetActive(true);
                return;
            }

            Equip(skill);
        }

        private void ConfirmReplace()
        {
            if (_pending != null) Equip(_pending);
        }

        private void CancelReplace()
        {
            _pending = null;
            confirmPanel.SetActive(false);
        }

        private void Equip(SkillData skill)
        {
            loadout.RequestEquip(skill);
            Close();
        }

        private void SetVisible(bool visible, bool instant)
        {
            _group.interactable = visible;
            _group.blocksRaycasts = visible;
            _group.DOKill();
            if (instant) _group.alpha = visible ? 1f : 0f;
            else _group.DOFadeCompat(visible ? 1f : 0f, 0.25f);
        }
    }
}
