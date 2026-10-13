using DG.Tweening;
using ElevatorGame.Combat;
using ElevatorGame.Core;
using UnityEngine;

namespace ElevatorGame.Player
{
    /// <summary>
    /// Steel Cable Harpoon / Hook projectile (Skill E).
    /// Grabs and violently hurls the enemy backwards into the wall.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SteelHookProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 16f;
        [SerializeField] private int initialDamage = 15;
        [SerializeField] private float throwForce = 18f;
        [SerializeField] private float maxDistance = 12f;

        private Vector2 _direction;
        private Vector3 _startPos;
        private bool _hitTarget;

        public void Launch(Vector2 direction)
        {
            _direction = direction.normalized;
            _startPos = transform.position;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
        }

        private void Update()
        {
            if (_hitTarget) return;

            transform.position += (Vector3)(_direction * speed * Time.deltaTime);

            if (Vector2.Distance(_startPos, transform.position) >= maxDistance)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hitTarget) return;

            var enemy = other.GetComponent<EnemyController2D>();
            if (enemy != null && !enemy.IsDead)
            {
                _hitTarget = true;
                CombatJuice.ScreenShake(0.15f, 0.2f);
                CombatJuice.HitStop(0.04f);

                enemy.TakeDamage(initialDamage, _direction);
                enemy.LaunchIntoWall(_direction, throwForce);

                // Small impact scale pop
                transform.DOScale(Vector3.zero, 0.08f).OnComplete(() => Destroy(gameObject));
                return;
            }

            if (other.CompareTag("Wall") || other.CompareTag("Obstacle"))
            {
                _hitTarget = true;
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            DOTween.Kill(transform);
        }
    }
}
