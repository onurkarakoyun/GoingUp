using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>Escape countdown with a red alarm pulse. Hidden outside the escape phase.</summary>
    public sealed class EscapeTimerHUD : MonoBehaviour
    {
        private int _shownSeconds = int.MinValue;

        [SerializeField] private FloatEventChannelSO timeLeft;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Image alarmOverlay;
        [SerializeField] private MinimapHUD minimap;
        [SerializeField, Min(1f)] private float urgentBelow = 30f;

        private bool _shown;
        private Tween _pulse;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
            if (alarmOverlay != null) alarmOverlay.color = new Color(0.8f, 0f, 0f, 0f);
        }

        private void OnEnable()
        {
            if (timeLeft != null) timeLeft.Raised += OnTime;
            Loc.LanguageChanged += RefreshTitle;
        }

        private void RefreshTitle()
        {
            if (titleText != null) titleText.text = Loc.Get("ui.escape.title", "GET TO THE ELEVATOR!");
        }

        private void OnDisable()
        {
            if (timeLeft != null) timeLeft.Raised -= OnTime;
            Loc.LanguageChanged -= RefreshTitle;
        }

        private void OnTime(float seconds)
        {
            if (seconds < 0f)
            {
                Show(false);
                return;
            }
            if (!_shown) Show(true);

            int s = Mathf.CeilToInt(seconds);
            if (timerText != null && s != _shownSeconds)
            {
                _shownSeconds = s; // new text only once a second
                timerText.text = $"{s / 60}:{s % 60:00}";
                timerText.color = seconds <= urgentBelow ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.85f, 0.6f);
            }
        }

        private void Show(bool on)
        {
            _shown = on;
            if (group != null) DOTween.To(() => group.alpha, a => group.alpha = a, on ? 1f : 0f, 0.3f).SetLink(gameObject);
            if (titleText != null) titleText.text = Loc.Get("ui.escape.title", "GET TO THE ELEVATOR!");
            if (minimap != null) minimap.BlinkStart(on);

            _pulse?.Kill();
            if (alarmOverlay == null) return;
            if (on)
            {
                alarmOverlay.color = new Color(0.8f, 0f, 0f, 0f);
                _pulse = DOTween.To(() => alarmOverlay.color.a, a => alarmOverlay.color = new Color(0.8f, 0f, 0f, a), 0.16f, 0.5f)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            }
            else alarmOverlay.color = new Color(0.8f, 0f, 0f, 0f);
        }
    }
}
