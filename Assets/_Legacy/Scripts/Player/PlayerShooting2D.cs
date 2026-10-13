using DG.Tweening;
using ElevatorGame.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElevatorGame.Player
{
    /// <summary>
    /// Handles 4-directional tear shooting (Arrow keys / Mouse) with body recoil punch animation.
    /// </summary>
    public class PlayerShooting2D : MonoBehaviour
    {
        [Header("Projectile Settings")]
        [SerializeField] private GameObject tearPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float fireRate = 0.28f; // Interval between tears
        [SerializeField] private float tearSpeed = 11f;
        [SerializeField] private int tearDamage = 10;

        [Header("Recoil Juice")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private float recoilDistance = 0.15f;
        [SerializeField] private float recoilDuration = 0.12f;

        private float _lastFireTime;
        private bool _canShoot = true;
        private Tween _recoilTween;

        public bool CanShoot
        {
            get => _canShoot;
            set => _canShoot = value;
        }

        private void Awake()
        {
            if (visualTransform == null) visualTransform = transform;
            if (firePoint == null) firePoint = transform;
        }

        private void Update()
        {
            if (!_canShoot) return;

            Vector2 shootDir = GetShootingDirection();
            if (shootDir != Vector2.zero && Time.time >= _lastFireTime + fireRate)
            {
                Shoot(shootDir);
            }
        }

        private Vector2 GetShootingDirection()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.isPressed) return Vector2.up;
                if (keyboard.downArrowKey.isPressed) return Vector2.down;
                if (keyboard.leftArrowKey.isPressed) return Vector2.left;
                if (keyboard.rightArrowKey.isPressed) return Vector2.right;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Vector3 mousePos = mouse.position.ReadValue();
                    mousePos.z = Mathf.Abs(cam.transform.position.z);
                    Vector3 worldPos = cam.ScreenToWorldPoint(mousePos);
                    Vector2 diff = (Vector2)(worldPos - transform.position);

                    if (diff.sqrMagnitude > 0.05f)
                    {
                        return diff.normalized;
                    }
                }
            }

            return Vector2.zero;
        }

        private void Shoot(Vector2 direction)
        {
            _lastFireTime = Time.time;

            // Spawn projectile
            if (tearPrefab != null)
            {
                Vector3 spawnPos = firePoint.position + (Vector3)(direction * 0.3f);
                var tearObj = Instantiate(tearPrefab, spawnPos, Quaternion.identity);
                var projectile = tearObj.GetComponent<TearProjectile>();
                if (projectile != null)
                {
                    projectile.Launch(direction, tearSpeed, tearDamage);
                }
            }

            // Recoil animation
            if (visualTransform != null)
            {
                _recoilTween?.Kill(true);
                Vector3 punchVec = (Vector3)(-direction * recoilDistance);
                _recoilTween = visualTransform.DOPunchPosition(punchVec, recoilDuration, 8, 0.5f);
            }
        }

        private void OnDestroy()
        {
            _recoilTween?.Kill();
        }
    }
}
