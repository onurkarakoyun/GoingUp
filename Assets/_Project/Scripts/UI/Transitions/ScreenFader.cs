using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Scenes;
using Elevator.Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Scene transition overlay. Dark transitions close a pair of elevator doors over the screen
    /// (and open them on the other side); coloured ones (the white flash into a floor) fade.
    /// Lives in Bootstrap; driven by GameFlowController.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenFader : ScreenFaderBase
    {
        [SerializeField] private Image overlay;

        [Header("Elevator doors (optional)")]
        [SerializeField] private RectTransform doorLeft;
        [SerializeField] private RectTransform doorRight;
        [SerializeField] private SoundCue doorSlam;
        [Tooltip("Colours darker than this close the doors instead of fading.")]
        [SerializeField, Range(0f, 1f)] private float doorMaxBrightness = 0.25f;

        private CanvasGroup _group;
        private Tween _tween;
        private bool _doorsClosed;

        private bool HasDoors => doorLeft != null && doorRight != null;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            SetDoors(0f);
        }

        public override void SetOpaque(Color color)
        {
            _tween?.Kill();
            overlay.color = new Color(color.r, color.g, color.b, 1f);
            _group.alpha = 1f;
            SetDoors(0f);
            _doorsClosed = false;
        }

        public override Awaitable FadeOutAsync(Color color, float duration)
        {
            _tween?.Kill();
            if (HasDoors && color.maxColorComponent <= doorMaxBrightness)
            {
                // Doors slide shut (slightly overshooting), thud, then the screen goes dark behind them.
                _doorsClosed = true;
                overlay.color = new Color(color.r, color.g, color.b, 0f);
                _group.alpha = 1f;
                _tween = DOTween.Sequence()
                    .Append(DOTween.To(() => DoorAmount, SetDoors, 1f, duration * 0.85f).SetEase(Ease.InCubic))
                    .AppendCallback(() => doorSlam.Play())
                    .Append(DOTween.To(() => overlay.color.a, a => overlay.color = new Color(color.r, color.g, color.b, a), 1f, duration * 0.15f))
                    .SetUpdate(true).SetLink(gameObject);
                return _tween.AwaitCompletion();
            }
            overlay.color = new Color(color.r, color.g, color.b, 1f);
            _tween = DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, duration)
                .SetUpdate(true).SetLink(gameObject);
            return _tween.AwaitCompletion();
        }

        public override Awaitable FadeInAsync(float duration)
        {
            _tween?.Kill();
            if (_doorsClosed)
            {
                _doorsClosed = false;
                Color c = overlay.color;
                _tween = DOTween.Sequence()
                    .Append(DOTween.To(() => overlay.color.a, a => overlay.color = new Color(c.r, c.g, c.b, a), 0f, duration * 0.2f))
                    .Append(DOTween.To(() => DoorAmount, SetDoors, 0f, duration).SetEase(Ease.OutCubic))
                    .AppendCallback(() => _group.alpha = 0f)
                    .SetUpdate(true).SetLink(gameObject);
                return _tween.AwaitCompletion();
            }
            _tween = DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, duration)
                .SetUpdate(true).SetLink(gameObject);
            return _tween.AwaitCompletion();
        }

        // 0 = doors open (off screen), 1 = shut in the middle.
        private float _doorAmount;
        private float DoorAmount => _doorAmount;

        private void SetDoors(float amount)
        {
            _doorAmount = amount;
            if (!HasDoors) return;
            float w = ((RectTransform)doorLeft.parent).rect.width * 0.5f;
            doorLeft.anchoredPosition = new Vector2(Mathf.Lerp(-w, 0f, amount), 0f);
            doorRight.anchoredPosition = new Vector2(Mathf.Lerp(w, 0f, amount), 0f);
        }
    }
}
