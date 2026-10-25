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

        public bool IsVanished => _visibleAt > 0f;

        private void Awake()
        {
            _stats = GetComponent<PlayerStatManager>();
            _health = GetComponent<Health>();
            _registrant = GetComponent<TargetRegistrant>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            ScrapDropper.RunMultiplier = 1f;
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
            ScrapDropper.RunMultiplier = 1f;
        }

        private void OnStatsChanged(StatSnapshot _)
        {
            ScrapDropper.RunMultiplier = Mathf.Pow(2f, _stats.CountEffect(ItemEffect.DoubleRewards));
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
            if (_registrant != null) _registrant.enabled = false; // enemies lose their target
            Fade(vanishAlpha);
        }

        private void Reappear()
        {
            _visibleAt = -1f;
            if (_registrant != null) _registrant.enabled = true;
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
