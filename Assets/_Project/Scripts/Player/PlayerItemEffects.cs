using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Targeting;
using Elevator.Items;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Item effects that live on the player: Golden Ticket (double scrap from enemies) and
    /// Vanishing Act (getting hit makes you invisible for a moment: enemies lose track of you).
    /// </summary>
    [RequireComponent(typeof(PlayerStatManager), typeof(Health))]
    public sealed class PlayerItemEffects : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float vanishSeconds = 3f;
        [Tooltip("Recharge before the next hit can trigger it again.")]
        [SerializeField, Min(0f)] private float vanishCooldown = 12f;
        [SerializeField, Range(0f, 1f)] private float vanishAlpha = 0.3f;

        private PlayerStatManager _stats;
        private Health _health;
        private TargetRegistrant _registrant;
        private SpriteRenderer[] _renderers;
        private float _readyAt;
        private float _visibleAt = -1f;
        private Transform _decoy;

        public bool IsVanished => _visibleAt > 0f;

        private void Awake()
        {
            _stats = GetComponent<PlayerStatManager>();
            _health = GetComponent<Health>();
            _registrant = GetComponent<TargetRegistrant>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        private void OnEnable()
        {
            _stats.OnStatsChanged += OnStatsChanged;
            _health.Damaged += OnDamaged;
            OnStatsChanged(_stats.Snapshot);
        }

        private void OnDisable()
        {
            _stats.OnStatsChanged -= OnStatsChanged;
            _health.Damaged -= OnDamaged;
            if (IsVanished) Reappear();
            Elevator.Core.RunBonuses.DropMultiplier = 1f;
        }

        private void OnStatsChanged(StatSnapshot _)
        {
            Elevator.Core.RunBonuses.DropMultiplier = _stats.CountEffect(ItemEffect.DoubleDrops) > 0 ? 2f : 1f;
        }

        private void OnDamaged(DamageInfo info, float amount)
        {
            if (IsVanished || Time.time < _readyAt || !_health.IsAlive) return;
            if (_stats.CountEffect(ItemEffect.VanishOnHit) == 0) return;
            Vanish();
        }

        private void Vanish()
        {
            _visibleAt = Time.time + vanishSeconds;
            _readyAt = Time.time + vanishCooldown;
            // Enemies lose track of you: they chase the spot where you vanished instead of
            // freezing (a null target makes every behaviour stand still).
            if (_registrant != null && _registrant.Registry != null)
            {
                _decoy = new GameObject("VanishDecoy").transform;
                _decoy.position = transform.position;
                _registrant.Registry.Register(_decoy, _registrant.Priority + 1);
            }
            Fade(vanishAlpha);
        }

        private void Reappear()
        {
            _visibleAt = -1f;
            if (_decoy != null)
            {
                if (_registrant != null && _registrant.Registry != null) _registrant.Registry.Unregister(_decoy);
                Destroy(_decoy.gameObject);
                _decoy = null;
            }
            Fade(1f);
        }

        private void Update()
        {
            if (IsVanished && Time.time >= _visibleAt) Reappear();
        }

        private void Fade(float alpha)
        {
            foreach (SpriteRenderer sr in _renderers)
            {
                if (sr == null || sr.name == "Shadow") continue;
                // Delayed so the hit flash (which restores the colour) finishes first.
                DOTween.To(() => sr.color.a, a => { Color k = sr.color; k.a = a; sr.color = k; }, alpha, 0.2f)
                    .SetDelay(0.18f).SetLink(gameObject);
            }
        }
    }
}
