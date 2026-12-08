using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.Timing;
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
        [Tooltip("The visual jolts this far (world units) away from the hit, then springs back.")]
        [SerializeField, Min(0f)] private float recoilDistance = 0.14f;

        [Header("Camera Shake")]
        [SerializeField] private CameraShakeChannelSO cameraShakeChannel;
        [SerializeField] private CameraShakeRequest shake = new CameraShakeRequest(0.2f, 0.25f);
        [Tooltip("Camera punch (world units) the way the hit pushed us; 0 = a plain shake.")]
        [SerializeField, Min(0f)] private float kick;

        [Header("Hit Stop")]
        [Tooltip("Freeze on a hit (seconds), grown up to x2 for heavy hits. 0 = none.")]
        [SerializeField, Min(0f)] private float hitStop;
        [Tooltip("Damage at which a hit counts as heavy: full hit stop x2 and a stronger shake.")]
        [SerializeField, Min(1f)] private float heavyDamage = 18f;

        [Header("Audio")]
        [SerializeField] private SoundCue hitSound;

        private Health _health;
        private Color _baseColor;
        private Vector3 _baseScale;
        private Vector3 _basePosition;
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
            _basePosition = punchTarget.localPosition;
        }

        private void OnEnable()
        {
            _health.Damaged += OnDamaged;
            FeelEvents.RoomChanged += Settle;
        }

        private void OnDisable()
        {
            _health.Damaged -= OnDamaged;
            FeelEvents.RoomChanged -= Settle;
        }

        /// <summary>Room change mid-hit: finish the flash and the jolt now, back to the resting look.</summary>
        private void Settle()
        {
            if (_flashTween != null && _flashTween.IsActive())
            {
                _flashTween.Kill();
                if (flashRenderer != null)
                {
                    Color restore = _baseColor;
                    restore.a = flashRenderer.color.a;
                    flashRenderer.color = restore;
                }
            }
            if (punchTarget == null) return;
            punchTarget.DOKill(complete: true);
            punchTarget.localScale = _baseScale;
            punchTarget.localPosition = _basePosition;
        }

        private void OnDamaged(DamageInfo info, float applied)
        {
            Flash();
            Punch(info.Direction);
            hitSound.Play();
            float heavy = Mathf.Clamp01(applied / heavyDamage); // 0 = a scratch, 1 = a heavy blow
            if (hitStop > 0f) GameTime.HitStop(hitStop * (1f + heavy));
            if (cameraShakeChannel == null) return;
            CameraShakeRequest request = shake;
            request.Strength *= 1f + heavy * 0.6f;
            if (kick > 0f && info.Direction.sqrMagnitude > 0.0001f)
                request = request.WithKick(info.Direction.normalized * kick * (0.7f + heavy * 0.6f));
            cameraShakeChannel.Raise(request);
        }

        private void Flash()
        {
            if (flashRenderer == null) return;

            bool flashing = _flashTween != null && _flashTween.IsActive();
            // Tint may be set at runtime (enemy definitions), but never take the flash colour itself as
            // the base: that is how the body used to stay red after overlapping hits / heals.
            Color now = flashRenderer.color;
            bool looksFlashed = Mathf.Abs(now.r - flashColor.r) < 0.05f && Mathf.Abs(now.g - flashColor.g) < 0.05f && Mathf.Abs(now.b - flashColor.b) < 0.05f;
            if (!flashing && !looksFlashed) _baseColor = now;
            _flashTween?.Kill();
            float alpha = flashRenderer.color.a; // keep alpha owned by i-frame blink
            Color flash = new Color(flashColor.r, flashColor.g, flashColor.b, alpha);
            flashRenderer.color = flash;

            _flashTween = DOVirtual.DelayedCall(flashDuration, () =>
            {
                Color restore = _baseColor;
                restore.a = flashRenderer.color.a;
                flashRenderer.color = restore;
            }, ignoreTimeScale: true).SetLink(gameObject); // also ends during pauses and hit stops
        }

        private static float SafeScale(float v) => Mathf.Abs(v) < 0.2f ? (v < 0f ? -0.2f : 0.2f) : v;

        private void Punch(Vector2 direction)
        {
            punchTarget.DOKill(complete: true);
            punchTarget.localScale = _baseScale;
            punchTarget.localPosition = _basePosition;
            punchTarget.DOPunchScale(punch, punchDuration, 8, 0.6f).SetLink(gameObject);
            if (recoilDistance > 0f && direction.sqrMagnitude > 0.0001f && punchTarget != transform)
            {
                // Punch works in the parent's local space: undo the parent scale so the jolt is in world units.
                Vector3 s = punchTarget.parent != null ? punchTarget.parent.lossyScale : Vector3.one;
                // Signed: a mirrored parent (flipped enemy rig) has negative x scale; clamping that to 0.01
                // used to blow the jolt up 100x and shake the body left-right on every hit.
                Vector3 kick = new Vector3(direction.x / SafeScale(s.x), direction.y / SafeScale(s.y), 0f) * recoilDistance;
                punchTarget.DOPunchPosition(kick, punchDuration * 0.9f, 4, 0.4f).SetLink(gameObject);
            }
        }
    }
}
