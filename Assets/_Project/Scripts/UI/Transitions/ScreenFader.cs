using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Scenes;
using Elevator.Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Scene transition overlay. Dark transitions close a circus iris: a gold-rimmed circle shrinks
    /// to the middle of the screen (a little breath out first) and opens again on the other side;
    /// coloured ones (the white flash into a floor) fade. Lives in Bootstrap; driven by GameFlowController.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenFader : ScreenFaderBase
    {
        [SerializeField] private Image overlay;

        [Header("Iris (optional)")]
        [Tooltip("Black square with a see-through circle; black bands round it cover the rest.")]
        [SerializeField] private RectTransform iris;
        [SerializeField] private SoundCue closeSound;
        [Tooltip("Colours darker than this close the iris instead of fading.")]
        [SerializeField, Range(0f, 1f)] private float irisMaxBrightness = 0.25f;
        [SerializeField, Min(0.1f)] private float closeSeconds = 0.7f;
        [SerializeField, Min(0f)] private float holdSeconds = 0.15f;
        [SerializeField, Min(0.1f)] private float openSeconds = 0.75f;

        private CanvasGroup _group;
        private Tween _tween;
        private bool _closed;
        private float _amount;

        private bool HasIris => iris != null;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            SetIris(0f);
        }

        public override void SetOpaque(Color color)
        {
            _tween?.Kill();
            overlay.color = new Color(color.r, color.g, color.b, 1f);
            _group.alpha = 1f;
            SetIris(0f);
            _closed = false;
        }

        public override Awaitable FadeOutAsync(Color color, float duration)
        {
            _tween?.Kill();
            if (HasIris && color.maxColorComponent <= irisMaxBrightness)
            {
                _closed = true;
                overlay.color = new Color(color.r, color.g, color.b, 0f);
                foreach (Image img in iris.GetComponentsInChildren<Image>(true))
                    if (img.name != "Rim") img.color = new Color(color.r, color.g, color.b, 1f);
                _group.alpha = 1f;
                SetIris(0f);
                _tween = DOTween.Sequence()
                    .AppendCallback(() => closeSound.Play())
                    .Append(DOTween.To(() => _amount, SetIris, 1f, Mathf.Max(duration, closeSeconds)).SetEase(Ease.InBack, 1.2f))
                    .Append(DOTween.To(() => overlay.color.a, a => overlay.color = new Color(color.r, color.g, color.b, a), 1f, 0.05f))
                    .AppendInterval(holdSeconds)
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
            if (_closed)
            {
                _closed = false;
                Color c = overlay.color;
                SetIris(1f);
                _tween = DOTween.Sequence()
                    .AppendInterval(holdSeconds)
                    .Append(DOTween.To(() => overlay.color.a, a => overlay.color = new Color(c.r, c.g, c.b, a), 0f, 0.05f))
                    .Append(DOTween.To(() => _amount, SetIris, 0f, Mathf.Max(duration, openSeconds)).SetEase(Ease.OutCubic))
                    .AppendCallback(() => _group.alpha = 0f)
                    .SetUpdate(true).SetLink(gameObject);
                return _tween.AwaitCompletion();
            }
            _tween = DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, duration)
                .SetUpdate(true).SetLink(gameObject);
            return _tween.AwaitCompletion();
        }

        // 0 = open (the circle is wider than the screen), 1 = shut to a point.
        private void SetIris(float amount)
        {
            _amount = amount;
            if (!HasIris) return;
            var canvas = (RectTransform)iris.parent;
            float open = canvas.rect.size.magnitude * 1.08f;
            float d = Mathf.Max(0f, Mathf.LerpUnclamped(open, 0f, amount));
            iris.sizeDelta = new Vector2(d, d);
            iris.gameObject.SetActive(amount > 0.001f);
        }
    }
}
