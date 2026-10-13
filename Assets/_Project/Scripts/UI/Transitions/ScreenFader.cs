using DG.Tweening;
using Elevator.Core.Scenes;
using Elevator.Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>Full-screen overlay fade. Lives in Bootstrap; driven by GameFlowController.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenFader : ScreenFaderBase
    {
        [SerializeField] private Image overlay;

        private CanvasGroup _group;
        private Tween _tween;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        public override void SetOpaque(Color color)
        {
            _tween?.Kill();
            overlay.color = new Color(color.r, color.g, color.b, 1f);
            _group.alpha = 1f;
        }

        public override Awaitable FadeOutAsync(Color color, float duration)
        {
            _tween?.Kill();
            overlay.color = new Color(color.r, color.g, color.b, 1f);
            _tween = DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, duration)
                .SetUpdate(true).SetLink(gameObject);
            return _tween.AwaitCompletion();
        }

        public override Awaitable FadeInAsync(float duration)
        {
            _tween?.Kill();
            _tween = DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, duration)
                .SetUpdate(true).SetLink(gameObject);
            return _tween.AwaitCompletion();
        }
    }
}
