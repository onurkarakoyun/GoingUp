using Elevator.Core.Timing;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>Bosses only: the player's hits land with a tiny freeze so they feel heavy.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class BossHitStop : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float freezeSeconds = 0.05f;
        [Tooltip("Rapid hits (multi-shot) don't stack freezes.")]
        [SerializeField, Min(0f)] private float cooldown = 0.25f;

        private Health _health;
        private float _readyAt;

        private void Awake() => _health = GetComponent<Health>();
        private void OnEnable() => _health.Damaged += OnDamaged;
        private void OnDisable() => _health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo info, float amount)
        {
            if (info.SourceFaction != Faction.Player || !_health.IsAlive) return;
            if (Time.unscaledTime < _readyAt) return;
            _readyAt = Time.unscaledTime + cooldown;
            GameTime.HitStop(freezeSeconds);
        }
    }
}
