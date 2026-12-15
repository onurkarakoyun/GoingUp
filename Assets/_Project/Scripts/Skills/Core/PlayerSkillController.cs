using System;
using Elevator.Combat;
using Elevator.Core.Save;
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
        [Tooltip("Skills picked this run are saved here and restored on the next floor.")]
        [SerializeField] private RunStateSO runState;
        [Tooltip("Lookup for restoring saved skills by asset name.")]
        [SerializeField] private SkillPoolSO pool;

        private readonly SkillData[] _slots = new SkillData[SkillLoadoutStateSO.SlotCount];
        private readonly float[] _cooldownUntil = new float[SkillLoadoutStateSO.SlotCount];
        private Health _health;
        private Elevator.Player.PlayerStatManager _stats;

        public event Action<SkillSlot, SkillData> SkillCast;
        /// <summary>Slot and remaining cooldown 0..1, raised every frame a cooldown runs.</summary>
        public event Action<SkillSlot, float> CooldownChanged;

        private void Awake()
        {
            _health = GetComponent<Health>();

            // The loadout asset lives across scenes: wipe what an earlier player (or an earlier
            // run) left in it, then rebuild from this run's save.
            if (loadoutState != null) loadoutState.ClearAll();
            RestoreFromRun();
            foreach (SkillData skill in startingSkills)
            {
                if (skill != null) Equip(skill);
            }
        }

        private void RestoreFromRun()
        {
            if (runState == null || !runState.HasActiveRun || pool == null) return;
            foreach (string id in runState.Data.SkillIds.ToArray())
            {
                SkillData skill = pool.Skills.Find(s => s != null && s.name == id);
                if (skill != null) Equip(skill, save: false);
            }
        }

        private void OnEnable()
        {
            input.EnableGameplay();
            input.SkillPressed += OnSkillPressed;
            if (loadoutState != null) loadoutState.EquipRequested += Equip;
            if (_stats == null) _stats = GetComponent<Elevator.Player.PlayerStatManager>();
            if (_stats != null) _stats.OnItemCollected += OnItemCollected;
        }

        private void OnDisable()
        {
            input.SkillPressed -= OnSkillPressed;
            if (loadoutState != null) loadoutState.EquipRequested -= Equip;
            if (_stats != null) _stats.OnItemCollected -= OnItemCollected;
        }

        // Items that hand over an active power (ice, shield, slow time, traps, bell).
        private void OnItemCollected(Elevator.Items.ItemData item)
        {
            if (item != null && item.GrantsSkill is SkillData skill) Equip(skill);
        }

        public SkillData GetSkill(SkillSlot slot) => _slots[(int)slot];

        public void Equip(SkillData skill) => Equip(skill, save: true);

        private void Equip(SkillData skill, bool save)
        {
            if (skill == null) return;
            int i = (int)skill.Slot;
            SkillData previous = _slots[i];
            _slots[i] = skill;
            _cooldownUntil[i] = 0f;
            if (loadoutState != null) loadoutState.SetSkill(i, skill);

            if (!save || runState == null || !runState.HasActiveRun) return;
            var ids = runState.Data.SkillIds;
            if (previous != null) ids.Remove(previous.name);
            if (!ids.Contains(skill.name)) ids.Add(skill.name);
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
            if (skill.SingleUse) Unequip(i);
        }

        private void Unequip(int i)
        {
            SkillData skill = _slots[i];
            _slots[i] = null;
            _cooldownUntil[i] = 0f;
            if (loadoutState != null) loadoutState.SetSkill(i, null);
            if (skill != null && runState != null && runState.HasActiveRun) runState.Data.SkillIds.Remove(skill.name);
            // The item that handed the power over is used up too.
            if (skill != null && _stats != null)
            {
                foreach (Elevator.Items.ItemData item in _stats.Items)
                {
                    if (item != null && item.GrantsSkill == skill) { _stats.RemoveItem(item); break; }
                }
            }
        }
    }
}
