using DG.Tweening;
using Elevator.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// 100-HP style bar. The fill snaps to the new value; a trailing "chip" bar
    /// drains after a short delay so the lost chunk stays visible.
    /// Listens to a channel only: no reference to the player.
    /// </summary>
    public sealed class HealthBarHUD : MonoBehaviour
    {
        [SerializeField] private HealthChangedChannelSO channel;

        [Header("Bar")]
        [SerializeField] private Image fill;
        [SerializeField] private Image chip;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform shakeTarget;

        [Header("Timing")]
        [SerializeField, Min(0f)] private float chipDelay = 0.35f;
        [SerializeField, Min(0f)] private float chipDrainDuration = 0.4f;

        [Header("Colors")]
        [SerializeField] private Color healthyColor = new Color(0.85f, 0.15f, 0.15f);
        [SerializeField] private Color lowColor = new Color(1f, 0.45f, 0.1f);
        [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;

        private Tween _chipTween;
        private Vector2 _shakeRest;

        private void Awake()
        {
            if (shakeTarget != null) _shakeRest = shakeTarget.anchoredPosition;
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
            float target = args.Normalized;

            fill.fillAmount = target;
            fill.color = target <= lowThreshold ? lowColor : healthyColor;
            if (label != null) label.text = $"{Mathf.CeilToInt(args.Current)} / {Mathf.CeilToInt(args.Max)}";

            _chipTween?.Kill();
            if (chip == null) return;

            if (args.Delta < 0f)
            {
                _chipTween = DOTween.To(() => chip.fillAmount, v => chip.fillAmount = v, target, chipDrainDuration)
                    .SetDelay(chipDelay).SetEase(Ease.OutQuad).SetLink(gameObject);
                Shake();
            }
            else
            {
                chip.fillAmount = target;
            }
        }

        private void Shake()
        {
            if (shakeTarget == null) return;
            shakeTarget.DOKill(complete: true);
            shakeTarget.anchoredPosition = _shakeRest;
            DOTween.Shake(() => (Vector3)shakeTarget.anchoredPosition,
                          v => shakeTarget.anchoredPosition = v,
                          0.25f, 8f, 25, 90f, true, true)
                .SetTarget(shakeTarget)
                .SetLink(gameObject)
                .OnKill(() => shakeTarget.anchoredPosition = _shakeRest);
        }
    }
}
