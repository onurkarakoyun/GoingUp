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
        [SerializeField] private Image fill;
        [SerializeField] private Image chip;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private string bossName = "THE WARDEN";
        [SerializeField] private float chipDelay = 0.3f;

        private CanvasGroup _group;
        private bool _visible;
        private Tween _chipTween;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            if (nameLabel != null) nameLabel.text = bossName;
        }

        private void OnEnable()
        {
            if (channel != null) channel.Raised += OnHealthChanged;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= OnHealthChanged;
        }

        private void OnHealthChanged(HealthChangedArgs args)
        {
            if (!_visible && args.Current > 0f)
            {
                _visible = true;
                _group.DOKill();
                _group.DOFadeCompat(1f, 0.4f);
                fill.fillAmount = chip.fillAmount = 1f;
                // Enemies are named "Enemy_<id>": show the localized threat name.
                if (nameLabel != null && args.Source != null)
                {
                    string id = args.Source.name.StartsWith("Enemy_") ? args.Source.name.Substring(6) : args.Source.name;
                    nameLabel.text = Loc.Get($"threat.{id}.name", bossName).ToUpper(
                        new System.Globalization.CultureInfo(Loc.Language == Core.Settings.GameLanguage.Turkish ? "tr-TR" : "en-US"));
                }
            }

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
