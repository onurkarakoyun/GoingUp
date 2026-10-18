using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Counts kills and play time for the run (kept in the run state across floors) and
    /// remembers what hit the player last. On death it raises the run summary.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class RunStatsTracker : MonoBehaviour
    {
        [SerializeField] private RunStateSO runState;
        [SerializeField] private VoidEventChannelSO enemyDied;
        [SerializeField] private RunSummaryChannelSO summaryChannel;
        [SerializeField] private FloatEventChannelSO escapeTimeLeft;

        private Health _health;
        private PlayerStatManager _stats;
        private PlayerWeapon _weapon;
        private int _kills;
        private float _seconds;
        private string _lastHitBy = "";
        private float _escapeLeft = -1f;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _stats = GetComponent<PlayerStatManager>();
            _weapon = GetComponent<PlayerWeapon>();
        }

        private void Start()
        {
            if (runState != null && runState.HasActiveRun)
            {
                _kills = runState.Data.Kills;
                _seconds = runState.Data.PlaySeconds;
            }
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
            if (enemyDied != null) enemyDied.Raised += OnEnemyDied;
            if (escapeTimeLeft != null) escapeTimeLeft.Raised += OnEscapeTime;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            if (enemyDied != null) enemyDied.Raised -= OnEnemyDied;
            if (escapeTimeLeft != null) escapeTimeLeft.Raised -= OnEscapeTime;
        }

        private void Update()
        {
            if (!_health.IsAlive) return;
            _seconds += Time.deltaTime;
            if (runState != null && runState.HasActiveRun) runState.Data.PlaySeconds = _seconds;
        }

        private void OnEnemyDied()
        {
            _kills++;
            if (runState != null && runState.HasActiveRun) runState.Data.Kills = _kills;
        }

        private void OnEscapeTime(float left) => _escapeLeft = left;

        private void OnDamaged(DamageInfo info, float applied)
        {
            if (info.Source == null) return;
            string n = info.Source.name.Replace("(Clone)", "").Trim();
            _lastHitBy = n.StartsWith("Enemy_") ? n.Substring(6) : n;
        }

        private void OnDied()
        {
            if (summaryChannel == null) return;
            var s = new RunSummary
            {
                Victory = false,
                Floor = runState != null && runState.HasActiveRun ? runState.Data.CurrentFloor : 1,
                Seconds = _seconds,
                Kills = _kills,
                WeaponId = _weapon != null && _weapon.Weapon != null ? _weapon.Weapon.Id : "",
                Cause = _escapeLeft == 0f ? "escape" : _lastHitBy
            };
            if (_stats != null) foreach (var item in _stats.Items) if (item != null) s.ItemIds.Add(item.Id);
            summaryChannel.Raise(s);
        }
    }
}
