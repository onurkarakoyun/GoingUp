using DG.Tweening;
using UnityEngine;

namespace ElevatorGame.Combat
{
    /// <summary>
    /// Isaac-style tear projectile that travels linearly, damages enemies, and pops on impact.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TearProjectile : MonoBehaviour
    {
        [Header("Projectile Properties")]
        [SerializeField] private float lifeTime = 3.5f;
        [SerializeField] private int damage = 10;
        [SerializeField] private float speed = 10f;

        private Vector2 _velocity;
        private bool _isDestroyed;
        private Rigidbody2D _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_rb != null)
            {
                _rb.gravityScale = 0f;
            }
        }

        public void Launch(Vector2 direction, float projSpeed, int projDamage)
        {
            speed = projSpeed;
            damage = projDamage;
            _velocity = direction.normalized * speed;

            if (_rb != null)
            {
                _rb.linearVelocity = _velocity;
            }

            Destroy(gameObject, lifeTime);
        }

        private void Update()
        {
            if (_isDestroyed) return;

            if (_rb == null)
            {
                transform.position += (Vector3)(_velocity * Time.deltaTime);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isDestroyed) return;

            // Hit Enemy
            var enemy = other.GetComponent<EnemyController2D>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage, _velocity.normalized);
                PopAndDestroy();
                return;
            }

            // Hit Wall or Obstacle
            if (other.CompareTag("Wall") || other.CompareTag("Obstacle") || other.gameObject.layer == LayerMask.NameToLayer("Default"))
            {
                // Don't pop on player or trigger zones
                if (!other.CompareTag("Player") && !other.isTrigger)
                {
                    PopAndDestroy();
                }
            }
        }

        private void PopAndDestroy()
        {
            _isDestroyed = true;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            // Small pop animation before destroy
            transform.DOScale(Vector3.zero, 0.08f)
                .SetEase(Ease.InQuad)
                .OnComplete(() => Destroy(gameObject));
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
        }
    }
}
