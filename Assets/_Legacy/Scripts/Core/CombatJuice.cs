using DG.Tweening;
using UnityEngine;

namespace ElevatorGame.Core
{
    /// <summary>
    /// Centralized combat juice & feedback system providing screen shakes, damage flashes, 
    /// hit squash & stretch, and dynamic punch tweens.
    /// </summary>
    public static class CombatJuice
    {
        private static Tween _cameraShakeTween;

        /// <summary>
        /// Triggers camera shake with customizable duration and strength.
        /// </summary>
        public static void ScreenShake(float duration = 0.12f, float strength = 0.15f, int vibrato = 10, float randomness = 90f)
        {
            var cam = Camera.main;
            if (cam == null) return;

            _cameraShakeTween?.Kill(true);
            _cameraShakeTween = cam.DOShakePosition(duration, strength, vibrato, randomness, true);
        }

        /// <summary>
        /// Flashes target SpriteRenderer to flashColor then reverts back to original color.
        /// </summary>
        public static void DamageFlash(SpriteRenderer sr, Color flashColor, Color originalColor, float flashDuration = 0.05f)
        {
            if (sr == null) return;
            DOTween.Kill(sr);
            sr.color = flashColor;
            sr.DOColor(originalColor, flashDuration).SetEase(Ease.OutQuad);
        }

        /// <summary>
        /// Applies hit squash to the target transform.
        /// </summary>
        public static void HitSquash(Transform target, Vector3 punchScale = default, float duration = 0.15f)
        {
            if (target == null) return;
            if (punchScale == default)
            {
                punchScale = new Vector3(-0.15f, 0.15f, 0f);
            }
            target.DOPunchScale(punchScale, duration, 10, 1f);
        }

        /// <summary>
        /// Applies death shrink pop animation and invokes callback on complete.
        /// </summary>
        public static void DeathPop(Transform target, float duration = 0.2f, System.Action onComplete = null)
        {
            if (target == null) return;
            DOTween.Kill(target);
            target.DOScale(Vector3.zero, duration)
                  .SetEase(Ease.InBack)
                  .OnComplete(() => onComplete?.Invoke());
        }

        /// <summary>
        /// Applies micro frame freeze (hit-stop) for impactful combat crunch.
        /// </summary>
        public static void HitStop(float duration = 0.035f)
        {
            Time.timeScale = 0.05f;
            DOVirtual.DelayedCall(duration, () =>
            {
                Time.timeScale = 1.0f;
            }).SetUpdate(true);
        }
    }
}
