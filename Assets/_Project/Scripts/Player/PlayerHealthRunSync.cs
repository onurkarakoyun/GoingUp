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

        private Health _health;

        private void Awake()
        {
            _health = GetComponent<Health>();

            RunSaveData data = runState != null && runState.HasActiveRun ? runState.Data : null;
            bool hasStoredHealth = data != null && data.MaxHealth > 0f && data.CurrentHealth > 0f;

            if (hasStoredHealth) _health.Initialize(data.MaxHealth, data.CurrentHealth);
            else _health.Initialize(stats.MaxHealth, stats.MaxHealth);

            if (TryGetComponent(out InvulnerabilityWindow iFrames))
            {
                iFrames.Duration = stats.InvulnerabilitySeconds;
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
