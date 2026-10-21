using System;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// Runtime mirror of the player's 3 skill slots and cooldowns.
    /// Written by PlayerSkillController, read by the HUD (no direct reference between them).
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Skill Loadout State", fileName = "SkillLoadoutState")]
    public sealed class SkillLoadoutStateSO : ScriptableObject
    {
        public const int SlotCount = 3;

        [NonSerialized] private readonly SkillData[] _skills = new SkillData[SlotCount];
        [NonSerialized] private readonly float[] _remaining = new float[SlotCount];

        public event Action<int> SlotChanged;
        public event Action<int> SkillCast;
        /// <summary>UI (e.g. reward cards) asks the player's controller to equip a skill.</summary>
        public event Action<SkillData> EquipRequested;

        private void OnEnable()
        {
            Array.Clear(_skills, 0, SlotCount);
            Array.Clear(_remaining, 0, SlotCount);
        }

        public SkillData GetSkill(int slot) => _skills[slot];
        public float GetRemaining(int slot) => _remaining[slot];

        /// <summary>0 = ready, 1 = just cast.</summary>
        public float GetCooldown01(int slot)
        {
            SkillData skill = _skills[slot];
            if (skill == null || skill.Cooldown <= 0f) return 0f;
            return Mathf.Clamp01(_remaining[slot] / skill.Cooldown);
        }

        public void SetSkill(int slot, SkillData skill)
        {
            _skills[slot] = skill;
            _remaining[slot] = 0f;
            SlotChanged?.Invoke(slot);
        }

        /// <summary>Empties every slot (new player / new run); the HUD refreshes.</summary>
        public void ClearAll()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                _skills[i] = null;
                _remaining[i] = 0f;
                SlotChanged?.Invoke(i);
            }
        }

        public void SetRemaining(int slot, float seconds) => _remaining[slot] = Mathf.Max(0f, seconds);

        public void NotifyCast(int slot) => SkillCast?.Invoke(slot);

        public void RequestEquip(SkillData skill)
        {
            if (skill != null) EquipRequested?.Invoke(skill);
        }
    }
}
