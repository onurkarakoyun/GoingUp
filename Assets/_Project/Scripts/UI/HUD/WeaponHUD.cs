using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Bottom-left weapon panel: icon, name, combo pips (melee) or a reload bar (ranged).
    /// Driven entirely by the weapon HUD channel.
    /// </summary>
    public sealed class WeaponHUD : MonoBehaviour
    {
        [SerializeField] private WeaponHudChannelSO channel;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private Image[] pips = new Image[0];
        [SerializeField] private Image reloadFill;
        [SerializeField] private Color pipOff = new Color(0.25f, 0.22f, 0.2f, 0.9f);
        [SerializeField] private Color pipOn = new Color(1f, 0.82f, 0.45f, 1f);
        [SerializeField] private Color pipFinisher = new Color(1f, 0.45f, 0.25f, 1f);

        private string _id;
        private string _fallback;
        private Tween _reload;

        private void OnEnable()
        {
            if (channel != null) channel.Raised += OnInfo;
            Loc.LanguageChanged += RefreshName;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= OnInfo;
            Loc.LanguageChanged -= RefreshName;
        }

        private void OnInfo(WeaponHudInfo info)
        {
            if (info.Id != _id)
            {
                _id = info.Id;
                _fallback = info.FallbackName;
                if (icon != null)
                {
                    icon.sprite = info.Icon;
                    icon.enabled = info.Icon != null;
                    icon.preserveAspect = true;
                    icon.transform.DOKill(complete: true);
                    icon.transform.DOPunchScale(Vector3.one * 0.4f, 0.35f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
                }
                RefreshName();
            }

            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null) continue;
                bool visible = !info.Ranged && i < info.ComboLength;
                pips[i].gameObject.SetActive(visible);
                if (!visible) continue;
                bool lit = i < info.ComboStep;
                bool last = i == info.ComboLength - 1;
                pips[i].color = lit ? (last ? pipFinisher : pipOn) : pipOff;
                if (lit && i == info.ComboStep - 1)
                {
                    pips[i].transform.DOKill(complete: true);
                    pips[i].transform.DOPunchScale(Vector3.one * 0.5f, 0.2f, 6, 0.5f).SetLink(gameObject);
                }
            }

            if (reloadFill != null)
            {
                reloadFill.transform.parent.gameObject.SetActive(info.Ranged);
                if (info.Ranged)
                {
                    _reload?.Kill();
                    if (info.Cooldown <= 0f) reloadFill.fillAmount = 1f;
                    else
                    {
                        reloadFill.fillAmount = 0f;
                        _reload = DOTween.To(() => reloadFill.fillAmount, v => reloadFill.fillAmount = v, 1f, info.Cooldown)
                            .SetEase(Ease.Linear).SetLink(gameObject);
                    }
                }
            }
        }

        private void RefreshName()
        {
            if (nameLabel != null && !string.IsNullOrEmpty(_id)) nameLabel.text = Loc.Get($"weapon.{_id}.name", _fallback);
        }
    }
}
