using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Items;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Synergy effects that aren't part of the weapon (Second Wind: heal every few kills).</summary>
    [RequireComponent(typeof(PlayerStatManager), typeof(Health))]
    public sealed class PlayerSynergyEffects : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO enemyDied;
        [SerializeField, Min(1)] private int secondWindKills = 8;
        [SerializeField, Min(0f)] private float secondWindHeal = 6f;

        private PlayerStatManager _stats;
        private Health _health;
        private int _kills;

        private void Awake()
        {
            _stats = GetComponent<PlayerStatManager>();
            _health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            if (enemyDied != null) enemyDied.Raised += OnEnemyDied;
        }

        private void OnDisable()
        {
            if (enemyDied != null) enemyDied.Raised -= OnEnemyDied;
        }

        private void OnEnemyDied()
        {
            if (!_stats.Has(SynergySpecial.SecondWind)) return;
            _kills++;
            if (_kills % secondWindKills == 0) _health.Heal(secondWindHeal);
        }
    }
}
