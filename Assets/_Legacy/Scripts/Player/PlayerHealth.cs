using System;
using DG.Tweening;
using ElevatorGame.Combat;
using ElevatorGame.Core;
using ElevatorGame.UI;
using UnityEngine;

namespace ElevatorGame.Player
{
    /// <summary>
    /// Manages Player 3-Heart Health system, invulnerability frames (i-frames),
    /// damage flashing, screen shake, and death callbacks.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health Settings")]
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private int currentHealth = 3;
        [SerializeField] private float invulnerabilityDuration = 1.0f;

        [Header("Feedback References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private HealthHUD healthHUD;
        [SerializeField] private Rigidbody2D rb;

        public event Action<int, int> OnHealthChanged;
        public event Action OnPlayerDied;

        private bool _isInvulnerable;
        private Tween _flashTween;
        private Color _originalColor;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsDead => currentHealth <= 0;
        public bool IsInvulnerable => _isInvulnerable;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer != null) _originalColor = spriteRenderer.color;
            currentHealth = maxHealth;
        }

        private void Start()
        {
            if (healthHUD == null)
            {
                healthHUD = FindAnyObjectByType<HealthHUD>();
            }

            if (healthHUD != null)
            {
                healthHUD.UpdateHearts(currentHealth, maxHealth);
            }
        }

        public void TakeDamage(int amount, Vector2 knockbackDir = default, float knockbackForce = 6f)
        {
            if (_isInvulnerable || IsDead) return;

            currentHealth -= amount;
            if (currentHealth < 0) currentHealth = 0;

            // Health HUD Feedback
            if (healthHUD != null)
            {
                healthHUD.OnDamageTaken(currentHealth, maxHealth);
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            // Screen Shake & Hit-Stop
            CombatJuice.ScreenShake(0.18f, 0.28f);
            CombatJuice.HitStop(0.04f);
            BloodSplatterSpawner.SpawnBlood(transform.position, 0.8f);

            // Knockback
            if (rb != null && knockbackDir != Vector2.zero)
            {
                rb.linearVelocity = knockbackDir.normalized * knockbackForce;
            }

            // Check Death
            if (currentHealth <= 0)
            {
                Die();
            }
            else
            {
                TriggerInvulnerability();
            }
        }

        private void TriggerInvulnerability()
        {
            _isInvulnerable = true;
            _flashTween?.Kill();

            if (spriteRenderer != null)
            {
                // Flashing i-frame animation: 6 loops of 0.1s yoyo = ~1.2 seconds
                _flashTween = spriteRenderer.DOFade(0.3f, 0.1f)
                    .SetLoops(6, LoopType.Yoyo)
                    .OnComplete(() =>
                    {
                        var col = spriteRenderer.color;
                        col.a = _originalColor.a;
                        spriteRenderer.color = col;
                        _isInvulnerable = false;
                    });
            }
            else
            {
                DOVirtual.DelayedCall(invulnerabilityDuration, () => _isInvulnerable = false);
            }
        }

        private void Die()
        {
            _flashTween?.Kill();
            DOTween.Kill(transform);

            var pc = GetComponent<PlayerController2D>();
            if (pc != null) pc.CanMove = false;

            var ps = GetComponent<PlayerShooting2D>();
            if (ps != null) ps.CanShoot = false;

            // Death shrink and callback
            CombatJuice.DeathPop(transform, 0.25f, () =>
            {
                OnPlayerDied?.Invoke();
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.OnGameOver();
                }
            });
        }

        public void ResetHealth()
        {
            currentHealth = maxHealth;
            _isInvulnerable = false;
            _flashTween?.Kill();

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _originalColor;
            }

            transform.localScale = Vector3.one;

            var pc = GetComponent<PlayerController2D>();
            if (pc != null) pc.CanMove = true;

            var ps = GetComponent<PlayerShooting2D>();
            if (ps != null) ps.CanShoot = true;

            if (healthHUD != null)
            {
                healthHUD.ResetHearts(maxHealth);
            }
        }

        private void OnDestroy()
        {
            _flashTween?.Kill();
        }
    }
}
