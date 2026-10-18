using System;
using Elevator.Combat;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// Maps Space / Q / E to the three skill slots, runs cooldowns and publishes
    /// state for the HUD. Skills are equipped from data (pre-slotted or card rewards).
    /// </summary>
    public sealed class PlayerSkillController : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private SkillLoadoutStateSO loadoutState;
        [Tooltip("Optional starting skills. Each goes to its own SkillData.Slot.")]
        [SerializeField] private SkillData[] startingSkills = new SkillData[0];

        private readonly SkillData[] _slots = new SkillData[SkillLoadoutStateSO.SlotCount];
        private readonly float[] _cooldownUntil = new float[SkillLoadoutStateSO.SlotCount];
        private Health _health;

        public event Action<SkillSlot, SkillData> SkillCast;
        /// <summary>Slot and remaining cooldown 0..1, raised every frame a cooldown runs.</summary>
        public event Action<SkillSlot, float> CooldownChanged;

        private void Awake()
        {
            _health = GetComponent<Health>();
            foreach (SkillData skill in startingSkills)
            {
                if (skill != null) Equip(skill);
            }
        }

        private void OnEnable()
        {
            input.EnableGameplay();
            input.SkillPressed += OnSkillPressed;
            if (loadoutState != null) loadoutState.EquipRequested += Equip;
        }

        private void OnDisable()
        {
            input.SkillPressed -= OnSkillPressed;
            if (loadoutState != null) loadoutState.EquipRequested -= Equip;
        }

        public SkillData GetSkill(SkillSlot slot) => _slots[(int)slot];

        public void Equip(SkillData skill)
        {
            int i = (int)skill.Slot;
            _slots[i] = skill;
            _cooldownUntil[i] = 0f;
            if (loadoutState != null) loadoutState.SetSkill(i, skill);
        }

        private void Update()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null) continue;
                float remaining = Mathf.Max(0f, _cooldownUntil[i] - Time.time);
                if (loadoutState != null) loadoutState.SetRemaining(i, remaining);
                if (remaining > 0f && _slots[i].Cooldown > 0f)
                {
                    CooldownChanged?.Invoke((SkillSlot)i, remaining / _slots[i].Cooldown);
                }
            }
        }

        private void OnSkillPressed(SkillSlot slot)
        {
            if (Elevator.Core.Timing.GameTime.IsPaused) return;
            int i = (int)slot;
            SkillData skill = _slots[i];
            if (skill == null || Time.time < _cooldownUntil[i]) return;
            if (_health != null && !_health.IsAlive) return;

            if (!skill.Execute(gameObject)) return;

            _cooldownUntil[i] = Time.time + skill.Cooldown;
            SkillCast?.Invoke(slot, skill);
            if (loadoutState != null) loadoutState.NotifyCast(i);
        }
    }
}
