using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Hit juice: color flash, punch scale and optional camera shake request.
    /// Reacts to Health.Damaged only, so it works on any damageable.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class HitFeedback : MonoBehaviour
    {
        [Header("Flash")]
        [SerializeField] private SpriteRenderer flashRenderer;
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField, Min(0f)] private float flashDuration = 0.08f;

        [Header("Squash & Stretch")]
        [SerializeField] private Transform punchTarget;
        [SerializeField] private Vector3 punch = new Vector3(0.25f, -0.2f, 0f);
        [SerializeField, Min(0f)] private float punchDuration = 0.18f;

        [Header("Camera Shake")]
        [SerializeField] private CameraShakeChannelSO cameraShakeChannel;
        [SerializeField] private CameraShakeRequest shake = new CameraShakeRequest(0.2f, 0.25f);

        [Header("Audio")]
        [SerializeField] private SoundCue hitSound;

        private Health _health;
        private Color _baseColor;
        private Vector3 _baseScale;
        private Tween _flashTween;

        public CameraShakeChannelSO CameraShakeChannel
        {
            get => cameraShakeChannel;
            set => cameraShakeChannel = value;
        }

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (punchTarget == null) punchTarget = transform;
            if (flashRenderer != null) _baseColor = flashRenderer.color;
            _baseScale = punchTarget.localScale;
        }

        private void OnEnable() => _health.Damaged += OnDamaged;
        private void OnDisable() => _health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo info, float applied)
        {
            Flash();
            Punch();
            hitSound.Play();
            if (cameraShakeChannel != null) cameraShakeChannel.Raise(shake);
        }

        private void Flash()
        {
            if (flashRenderer == null) return;

            bool flashing = _flashTween != null && _flashTween.IsActive();
            if (!flashing) _baseColor = flashRenderer.color; // tint may be set at runtime (enemy definitions)
            _flashTween?.Kill();
            float alpha = flashRenderer.color.a; // keep alpha owned by i-frame blink
            Color flash = new Color(flashColor.r, flashColor.g, flashColor.b, alpha);
            flashRenderer.color = flash;

            _flashTween = DOVirtual.DelayedCall(flashDuration, () =>
            {
                Color restore = _baseColor;
                restore.a = flashRenderer.color.a;
                flashRenderer.color = restore;
            }).SetLink(gameObject);
        }

        private void Punch()
        {
            punchTarget.DOKill(complete: true);
            punchTarget.localScale = _baseScale;
            punchTarget.DOPunchScale(punch, punchDuration, 8, 0.6f).SetLink(gameObject);
        }
    }
}
