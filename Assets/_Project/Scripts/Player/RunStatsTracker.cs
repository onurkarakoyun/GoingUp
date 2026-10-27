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
        [SerializeField] private DamageNumberChannelSO damageNumbers;

        private Health _health;
        private PlayerStatManager _stats;
        private PlayerWeapon _weapon;
        private int _kills;
        private float _seconds;
        private string _lastHitBy = "";
        private float _escapeLeft = -1f;
        private float _taken, _highest, _healed;
        private int _scrap, _rooms;
        private readonly System.Collections.Generic.Dictionary<string, float> _damageBy = new System.Collections.Generic.Dictionary<string, float>();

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
            if (damageNumbers != null) damageNumbers.Raised += OnNumber;
            FeelEvents.ScrapCollected += OnScrap;
            FeelEvents.RoomCleared += OnRoomCleared;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
            if (enemyDied != null) enemyDied.Raised -= OnEnemyDied;
            if (escapeTimeLeft != null) escapeTimeLeft.Raised -= OnEscapeTime;
            if (damageNumbers != null) damageNumbers.Raised -= OnNumber;
            FeelEvents.ScrapCollected -= OnScrap;
            FeelEvents.RoomCleared -= OnRoomCleared;
        }

        private void OnNumber(DamageNumberEvent e)
        {
            if (e.TargetFaction == Faction.Player)
            {
                if (e.IsHeal) _healed += e.Amount;
            }
            else if (!e.IsHeal) _highest = Mathf.Max(_highest, e.Amount);
        }

        private void OnScrap(Vector3 _, int amount) => _scrap += amount;
        private void OnRoomCleared(Vector3 _) => _rooms++;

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
            _taken += applied;
            _damageBy.TryGetValue(_lastHitBy, out float sum);
            _damageBy[_lastHitBy] = sum + applied;
        }

        /// <summary>Rooms that lock (and so can be cleared) in this scene, for the progress bar.</summary>
        private static int CountRooms()
        {
            int n = 0;
            foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (m.GetType().Name == "RoomClearFeedback") n++;
            return n;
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
                Cause = _escapeLeft == 0f ? "escape" : _lastHitBy,
                DamageTaken = _taken,
                HighestHit = _highest,
                Healed = _healed,
                ScrapCollected = _scrap,
                RoomsCleared = _rooms,
                RoomsTotal = CountRooms()
            };
            if (_damageBy.TryGetValue(s.Cause, out float nem)) s.NemesisDamage = nem;
            if (_stats != null) foreach (var item in _stats.Items) if (item != null) s.ItemIds.Add(item.Id);
            summaryChannel.Raise(s);
        }
    }
}
