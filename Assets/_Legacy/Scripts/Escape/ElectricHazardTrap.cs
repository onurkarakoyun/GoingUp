using DG.Tweening;
using ElevatorGame.Core;
using ElevatorGame.MiniGame;
using ElevatorGame.Player;
using UnityEngine;

namespace ElevatorGame.Escape
{
    /// <summary>
    /// Electric hazard trap that activates during the escape phase.
    /// Deals periodic shock damage to player if touched.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ElectricHazardTrap : MonoBehaviour
    {
        [Header("Trap Visuals")]
        [SerializeField] private SpriteRenderer trapRenderer;
        [SerializeField] private Color idleColor = new Color(0.3f, 0.1f, 0.1f, 0.4f);
        [SerializeField] private Color activeColor = new Color(1f, 0.15f, 0.15f, 0.95f);
        [SerializeField] private float pulseSpeed = 0.4f;

        [Header("Damage Settings")]
        [SerializeField] private int shockDamage = 1;
        [SerializeField] private float damageCooldown = 1.0f;

        private bool _isActive;
        private float _lastDamageTime = -99f;
        private Tween _pulseTween;

        private void Awake()
        {
            if (trapRenderer == null) trapRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            SetTrapActive(false);
        }

        public void SetTrapActive(bool active)
        {
            _isActive = active;

            if (trapRenderer != null)
            {
                _pulseTween?.Kill();
                if (active)
                {
                    trapRenderer.color = activeColor;
                    _pulseTween = trapRenderer.DOFade(0.35f, pulseSpeed)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetEase(Ease.InOutSine);
                }
                else
                {
                    trapRenderer.color = idleColor;
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!_isActive) return;
            if (Time.time < _lastDamageTime + damageCooldown) return;

            var player = other.GetComponent<PlayerController2D>();
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                if (health != null && !health.IsInvulnerable)
                {
                    _lastDamageTime = Time.time;
                    health.TakeDamage(shockDamage);
                    CombatJuice.ScreenShake(0.15f, 0.2f);
                    FloatingCombatPopup.Show(player.transform.position, "-ELEKTRİK ÇARPMASI! ⚡", Color.red);
                }
            }
        }

        private void OnDestroy()
        {
            _pulseTween?.Kill();
        }
    }
}
