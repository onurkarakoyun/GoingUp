using System;
using DG.Tweening;
using ElevatorGame.Core;
using ElevatorGame.Player;
using UnityEngine;

namespace ElevatorGame.Combat
{
    /// <summary>
    /// Isaac-style Basic Chaser enemy AI with rich combat juice:
    /// Damage Flash, Knockback, Hit Squash, Screen Shake, and Death Pop.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class EnemyController2D : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] private int maxHealth = 30; // 3 hits from tears (10 dmg each)
        [SerializeField] private int currentHealth = 30;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private int touchDamage = 1;
        [SerializeField] private float touchKnockbackForce = 7f;

        [Header("Juice Settings")]
        [SerializeField] private Color damageFlashColor = Color.red;
        [SerializeField] private float knockbackForce = 6f;
        [SerializeField] private float knockbackDuration = 0.12f;
        [SerializeField] private SpriteRenderer spriteRenderer;

        public event Action<EnemyController2D> OnEnemyDied;

        private Rigidbody2D _rb;
        private Transform _playerTransform;
        private Color _originalColor = Color.white;
        private bool _isKnockedBack;
        private bool _isDead;
        private Tween _flashTween;
        private Tween _knockbackTween;

        private Transform _targetOverride;
        private bool _isStunned;
        private bool _isLaunchedToWall;
        private Tween _stunTween;

        public bool IsDead => _isDead;
        public bool IsStunned => _isStunned;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.linearDamping = 6f;

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) _originalColor = spriteRenderer.color;

            currentHealth = maxHealth;
        }

        private void Start()
        {
            FindPlayer();
        }

        private void FindPlayer()
        {
            var player = FindAnyObjectByType<PlayerController2D>();
            if (player != null)
            {
                _playerTransform = player.transform;
            }
        }

        public void Stun(float duration)
        {
            if (_isDead) return;

            _isStunned = true;
            _rb.linearVelocity = Vector2.zero;

            if (spriteRenderer != null)
            {
                _flashTween?.Kill();
                spriteRenderer.color = new Color(0.35f, 0.85f, 1f, 1f); // Electric Blue Stun
            }

            _stunTween?.Kill();
            _stunTween = DOVirtual.DelayedCall(duration, () =>
            {
                _isStunned = false;
                if (spriteRenderer != null && !_isDead)
                {
                    spriteRenderer.color = _originalColor;
                }
            });
        }

        public void SetTargetOverride(Transform overrideTarget, float duration)
        {
            _targetOverride = overrideTarget;
            DOVirtual.DelayedCall(duration, () =>
            {
                if (_targetOverride == overrideTarget)
                {
                    _targetOverride = null;
                }
            });
        }

        public void LaunchIntoWall(Vector2 direction, float force = 14f)
        {
            if (_isDead) return;
            _isLaunchedToWall = true;
            _rb.linearVelocity = direction.normalized * force;
            DOVirtual.DelayedCall(0.5f, () => _isLaunchedToWall = false);
        }

        private void FixedUpdate()
        {
            if (_isDead || _isKnockedBack || _isStunned) return;

            Transform target = _targetOverride != null ? _targetOverride : _playerTransform;
            if (target == null)
            {
                FindPlayer();
                return;
            }

            // Move towards target (Player or Mirror Decoy)
            Vector2 toTarget = (target.position - transform.position);
            if (toTarget.sqrMagnitude > 0.1f)
            {
                _rb.linearVelocity = toTarget.normalized * moveSpeed;
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>
        /// Applies damage, knockback, damage flash, floating damage text, blood splatter, hit-stop, hit squash, and screen shake.
        /// </summary>
        public void TakeDamage(int damage, Vector2 hitDirection)
        {
            if (_isDead) return;

            currentHealth -= damage;

            // 1. Floating Combat Text (-damage drifting upward)
            FloatingTextManager.SpawnDamage(transform.position, damage);

            // 2. Damage Flash: Enemy turns bright red then eases back to normal
            if (spriteRenderer != null)
            {
                _flashTween?.Kill();
                spriteRenderer.color = Color.red;
                _flashTween = spriteRenderer.DOColor(_originalColor, 0.12f).SetEase(Ease.OutQuad);
            }

            // 3. Hit Squash: DOPunchScale
            transform.DOPunchScale(new Vector3(-0.2f, 0.2f, 0f), 0.15f, 10, 1f);

            // 4. Hit-Stop micro crunch
            CombatJuice.HitStop(0.035f);

            // 5. Floor Blood Splatter
            BloodSplatterSpawner.SpawnBlood(transform.position, 0.75f);

            // 6. Screen Shake
            CombatJuice.ScreenShake(0.1f, 0.14f, 10, 90f);

            // 7. Knockback: push back in direction of bullet
            ApplyKnockback(hitDirection);

            // 8. Check Death
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private void ApplyKnockback(Vector2 direction)
        {
            _isKnockedBack = true;
            _rb.linearVelocity = direction.normalized * knockbackForce;

            _knockbackTween?.Kill();
            _knockbackTween = DOVirtual.DelayedCall(knockbackDuration, () =>
            {
                _isKnockedBack = false;
            });
        }

        private void Die()
        {
            _isDead = true;
            _rb.linearVelocity = Vector2.zero;
            _knockbackTween?.Kill();
            _flashTween?.Kill();

            // Bigger blood splatter on death
            BloodSplatterSpawner.SpawnBlood(transform.position, 1.5f);

            // Death Screen Shake
            CombatJuice.ScreenShake(0.16f, 0.22f);

            // Disable colliders so it doesn't block player or other projectiles
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            OnEnemyDied?.Invoke(this);

            // 6. Death Effect: shrink & pop with InBack
            transform.DOScale(Vector3.zero, 0.2f)
                .SetEase(Ease.InBack)
                .OnComplete(() =>
                {
                    Destroy(gameObject);
                });
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_isLaunchedToWall && (collision.gameObject.CompareTag("Wall") || collision.gameObject.CompareTag("Obstacle")))
            {
                _isLaunchedToWall = false;
                TakeDamage(25, -collision.relativeVelocity.normalized);
                Stun(1.0f);
                CombatJuice.ScreenShake(0.2f, 0.25f);
                BloodSplatterSpawner.SpawnBlood(transform.position, 1.2f);
                Debug.Log("[Enemy] Duvara çarptırıldı! (Wall Slam Damage)");
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandlePlayerContact(collision.collider);
        }

        private void OnTriggerStay2D(Collider2D collider)
        {
            HandlePlayerContact(collider);
        }

        private void HandlePlayerContact(Collider2D other)
        {
            if (_isDead) return;

            var playerHealth = other.GetComponent<PlayerHealth>();
            if (playerHealth != null && !playerHealth.IsDead)
            {
                Vector2 pushDirection = (other.transform.position - transform.position).normalized;
                playerHealth.TakeDamage(touchDamage, pushDirection, touchKnockbackForce);

                // Rebound enemy slightly
                ApplyKnockback(-pushDirection * 0.5f);
            }
        }

        private void OnDestroy()
        {
            _flashTween?.Kill();
            _knockbackTween?.Kill();
            DOTween.Kill(transform);
        }
    }
}
