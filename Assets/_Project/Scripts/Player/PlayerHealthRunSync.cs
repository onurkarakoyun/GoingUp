using Elevator.Combat;
using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Bridges the generic Health component and the run state:
    /// restores HP from the run on spawn and writes every change back,
    /// so the next floor-entry save has current values.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(Health))]
    public sealed class PlayerHealthRunSync : MonoBehaviour
    {
        [SerializeField] private RunStateSO runState;
        [SerializeField] private PlayerStatsSO stats;
        [Tooltip("Permanent cabin upgrades: extra max health at the start of a run.")]
        [SerializeField] private Items.MetaUpgradeDatabaseSO metaUpgrades;

        private Health _health;

        private void Awake()
        {
            _health = GetComponent<Health>();

            RunSaveData data = runState != null && runState.HasActiveRun ? runState.Data : null;
            bool hasStoredHealth = data != null && data.MaxHealth > 0f && data.CurrentHealth > 0f;

            if (hasStoredHealth) _health.Initialize(data.MaxHealth, data.CurrentHealth);
            else
            {
                float max = stats.MaxHealth + (metaUpgrades != null ? metaUpgrades.MaxHealthBonus : 0f);
                _health.Initialize(max, max);
            }
        }

        private void OnEnable() => _health.Changed += OnChanged;
        private void OnDisable() => _health.Changed -= OnChanged;

        private void OnChanged(HealthChangedArgs args)
        {
            if (runState == null || !runState.HasActiveRun) return;
            runState.Data.MaxHealth = args.Max;
            runState.Data.CurrentHealth = args.Current;
        }
    }
}
