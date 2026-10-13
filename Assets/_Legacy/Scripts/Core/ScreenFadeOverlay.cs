using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ElevatorGame.Core
{
    /// <summary>
    /// Handles full screen black/white fade flashes and scene transitions.
    /// </summary>
    public class ScreenFadeOverlay : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private Image fadeImage;
        [SerializeField] private CanvasGroup canvasGroup;

        private Tween _fadeTween;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (fadeImage == null) fadeImage = GetComponent<Image>();

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
        }

        public void SetColor(Color color)
        {
            if (fadeImage != null)
            {
                color.a = fadeImage.color.a;
                fadeImage.color = color;
            }
        }

        public void FadeIn(float duration = 0.2f, Action onComplete = null)
        {
            _fadeTween?.Kill();
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                _fadeTween = canvasGroup.DOFade(1f, duration)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() => onComplete?.Invoke());
            }
            else if (fadeImage != null)
            {
                fadeImage.raycastTarget = true;
                _fadeTween = fadeImage.DOFade(1f, duration)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() => onComplete?.Invoke());
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        public void FadeOut(float duration = 0.4f, Action onComplete = null)
        {
            _fadeTween?.Kill();
            if (canvasGroup != null)
            {
                _fadeTween = canvasGroup.DOFade(0f, duration)
                    .SetEase(Ease.InQuad)
                    .OnComplete(() =>
                    {
                        canvasGroup.blocksRaycasts = false;
                        onComplete?.Invoke();
                    });
            }
            else if (fadeImage != null)
            {
                _fadeTween = fadeImage.DOFade(0f, duration)
                    .SetEase(Ease.InQuad)
                    .OnComplete(() =>
                    {
                        fadeImage.raycastTarget = false;
                        onComplete?.Invoke();
                    });
            }
            else
            {
                onComplete?.Invoke();
            }
        }

        private void OnDestroy()
        {
            _fadeTween?.Kill();
        }
    }
}
