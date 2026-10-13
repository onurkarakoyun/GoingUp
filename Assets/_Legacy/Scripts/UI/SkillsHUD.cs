using System;
using DG.Tweening;
using ElevatorGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElevatorGame.UI
{
    [System.Serializable]
    public class SkillSlotUI
    {
        public string keyName;
        public Image iconImage;
        public Image cooldownOverlay;
        public TextMeshProUGUI keyLabel;
        public TextMeshProUGUI cooldownText;

        [HideInInspector] public bool wasReady = true;
    }

    /// <summary>
    /// HUD interface displaying active skill cooldowns for Q (EMP), E (Hook), and Space (Dash).
    /// </summary>
    public class SkillsHUD : MonoBehaviour
    {
        [Header("Skill Reference")]
        [SerializeField] private PlayerSkills playerSkills;

        [Header("Skill Slots (0: Q, 1: E, 2: Space)")]
        [SerializeField] private SkillSlotUI slotQ = new SkillSlotUI { keyName = "Q" };
        [SerializeField] private SkillSlotUI slotE = new SkillSlotUI { keyName = "E" };
        [SerializeField] private SkillSlotUI slotSpace = new SkillSlotUI { keyName = "SPACE" };

        private void Awake()
        {
            if (playerSkills == null) playerSkills = FindFirstObjectByType<PlayerSkills>();
        }

        private void Start()
        {
            if (playerSkills == null) playerSkills = FindFirstObjectByType<PlayerSkills>();
        }

        private void Update()
        {
            if (playerSkills == null)
            {
                playerSkills = FindFirstObjectByType<PlayerSkills>();
                if (playerSkills == null) return;
            }

            // Update Q
            UpdateSlot(slotQ, playerSkills.QCooldownPercent);

            // Update E
            UpdateSlot(slotE, playerSkills.ECooldownPercent);

            // Update Space
            UpdateSlot(slotSpace, playerSkills.SpaceCooldownPercent);
        }

        private void UpdateSlot(SkillSlotUI slot, float progressPercent)
        {
            if (slot == null) return;

            bool isReady = progressPercent >= 1.0f;

            if (slot.cooldownOverlay != null)
            {
                // Inverted fill: 1 when on full cooldown, 0 when ready
                slot.cooldownOverlay.fillAmount = 1.0f - progressPercent;
            }

            if (slot.cooldownText != null)
            {
                slot.cooldownText.gameObject.SetActive(!isReady);
            }

            // Ready punch effect when transitioning from cooling to ready
            if (isReady && !slot.wasReady)
            {
                slot.wasReady = true;
                if (slot.iconImage != null)
                {
                    slot.iconImage.transform.DOPunchScale(Vector3.one * 0.25f, 0.2f);
                }
            }
            else if (!isReady)
            {
                slot.wasReady = false;
            }
        }
    }
}
