using DG.Tweening;
using Elevator.Core.Save;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>Banked scrap (survives death). Pops when it grows.</summary>
    public sealed class ScrapCounterHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform icon;

        private void OnEnable()
        {
            MetaProgress.ScrapChanged += OnChanged;
            if (label != null) label.text = MetaProgress.Scrap.ToString();
        }

        private void OnDisable() => MetaProgress.ScrapChanged -= OnChanged;

        private void OnChanged(int total)
        {
            if (label != null) label.text = total.ToString();
            Transform t = icon != null ? icon : transform;
            t.DOKill(true);
            t.DOPunchScale(Vector3.one * 0.25f, 0.2f, 6, 0.5f).SetLink(gameObject);
        }
    }
}
