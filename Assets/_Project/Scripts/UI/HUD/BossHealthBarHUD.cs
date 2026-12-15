using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>Top-of-screen boss bar. Appears on the boss's first health broadcast, fades out on death.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BossHealthBarHUD : MonoBehaviour
    {
        [SerializeField] private HealthChangedChannelSO channel;
        [Tooltip("Boss id raised by the boss room when the fight starts.")]
        [SerializeField] private Elevator.Core.Events.StringEventChannelSO bossIntroChannel;
        [SerializeField] private Image fill;
        [SerializeField] private Image chip;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private string bossName = "THE WARDEN";
        [SerializeField] private float chipDelay = 0.3f;

        private CanvasGroup _group;
        private bool _visible;
        private Tween _chipTween;
        private string _bossId;
        private Vector2 _rest;
        private Tween _intro;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _rest = ((RectTransform)transform).anchoredPosition;
            if (nameLabel != null) nameLabel.text = bossName;
        }

        private void OnEnable()
        {
            if (channel != null) channel.Raised += OnHealthChanged;
            if (bossIntroChannel != null) bossIntroChannel.Raised += OnBossIntro;
            Loc.LanguageChanged += RefreshName;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= OnHealthChanged;
            if (bossIntroChannel != null) bossIntroChannel.Raised -= OnBossIntro;
            Loc.LanguageChanged -= RefreshName;
        }

        private void OnBossIntro(string id)
        {
            _bossId = id;
            RefreshName();
        }

        // Drops in from the top edge, the bar fills up like a gauge and the name types itself out.
        private void PlayIntro(float target)
        {
            var rt = (RectTransform)transform;
            rt.anchoredPosition = _rest + new Vector2(0f, 420f);
            fill.fillAmount = chip.fillAmount = 0f;
            int chars = nameLabel != null ? nameLabel.text.Length : 0;
            if (nameLabel != null) nameLabel.maxVisibleCharacters = 0;
            _intro = DOTween.Sequence()
                .Append(DOTween.To(() => rt.anchoredPosition, p => rt.anchoredPosition = p, _rest, 0.55f).SetEase(Ease.OutBack))
                .Append(DOTween.To(() => fill.fillAmount, v => fill.fillAmount = chip.fillAmount = v, target, 0.9f).SetEase(Ease.OutCubic))
                .Join(DOTween.To(() => 0, v => { if (nameLabel != null) nameLabel.maxVisibleCharacters = v; }, chars, 0.6f))
                .AppendCallback(() => { if (nameLabel != null) nameLabel.maxVisibleCharacters = 99999; })
                .SetUpdate(true).SetLink(gameObject);
        }

        private void RefreshName()
        {
            if (nameLabel == null || string.IsNullOrEmpty(_bossId)) return;
            var culture = new System.Globalization.CultureInfo(Loc.Language == Core.Settings.GameLanguage.Turkish ? "tr-TR" : "en-US");
            nameLabel.text = Loc.Get($"threat.{_bossId}.name", bossName).ToUpper(culture);
        }

        private void OnHealthChanged(HealthChangedArgs args)
        {
            if (!_visible && args.Current > 0f)
            {
                _visible = true;
                _group.DOKill();
                _group.DOFadeCompat(1f, 0.4f);
                fill.fillAmount = chip.fillAmount = 1f;
                // The boss room names the fight; without it fall back to the health source ("Enemy_<id>").
                if (bossIntroChannel == null && args.Source != null)
                {
                    _bossId = args.Source.name.StartsWith("Enemy_") ? args.Source.name.Substring(6) : args.Source.name;
                }
                RefreshName();
                PlayIntro(args.Normalized);
                return;
            }

            _intro?.Complete(); // a hit during the intro snaps it to the end
            fill.fillAmount = args.Normalized;
            _chipTween?.Kill();
            _chipTween = DOTween.To(() => chip.fillAmount, v => chip.fillAmount = v, args.Normalized, 0.35f)
                .SetDelay(chipDelay).SetLink(gameObject);

            if (args.Current <= 0f && _visible)
            {
                _visible = false;
                _group.DOKill();
                _group.DOFadeCompat(0f, 0.6f, 1f);
            }
        }
    }

    internal static class CanvasGroupTweenExtensions
    {
        /// <summary>CanvasGroup fade without the DOTween UI module.</summary>
        public static Tween DOFadeCompat(this CanvasGroup group, float alpha, float duration, float delay = 0f)
        {
            return DOTween.To(() => group.alpha, a => group.alpha = a, alpha, duration)
                .SetDelay(delay).SetUpdate(true).SetTarget(group).SetLink(group.gameObject);
        }
    }
}
