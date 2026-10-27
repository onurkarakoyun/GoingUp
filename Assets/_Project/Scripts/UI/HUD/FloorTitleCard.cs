using DG.Tweening;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>Floor intro: big "FLOOR 1" and its name fade in with a widening rule, then leave.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FloorTitleCard : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private RectTransform rule;
        [SerializeField] private string titleKey = "ui.floor.title";
        [SerializeField] private string titleFallback = "FLOOR {0}";
        [SerializeField] private string subtitleKey = "floor.1.subtitle";
        [SerializeField] private string subtitleFallback = "";
        [SerializeField] private int floorNumber = 1;
        [SerializeField, Min(0f)] private float delay = 0.6f;
        [SerializeField, Min(0.2f)] private float holdSeconds = 1.8f;

        private void Start()
        {
            var group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            if (title != null) title.text = string.Format(Loc.Get(titleKey, titleFallback), floorNumber);
            if (subtitle != null) subtitle.text = Loc.Get(subtitleKey, subtitleFallback);
            float ruleWidth = rule != null ? rule.sizeDelta.x : 0f;
            if (rule != null) rule.sizeDelta = new Vector2(0f, rule.sizeDelta.y);
            if (title != null) title.characterSpacing = 40f;

            Sequence s = DOTween.Sequence().SetDelay(delay).SetUpdate(true).SetLink(gameObject);
            s.Append(DOTween.To(() => group.alpha, a => group.alpha = a, 1f, 0.5f));
            if (title != null) s.Join(DOTween.To(() => title.characterSpacing, v => title.characterSpacing = v, 8f, 1.2f).SetEase(Ease.OutCubic));
            if (rule != null) s.Join(DOTween.To(() => rule.sizeDelta.x, w => rule.sizeDelta = new Vector2(w, rule.sizeDelta.y), ruleWidth, 0.9f).SetEase(Ease.OutCubic));
            s.AppendInterval(holdSeconds);
            s.Append(DOTween.To(() => group.alpha, a => group.alpha = a, 0f, 0.7f));
            s.OnComplete(() => gameObject.SetActive(false));
        }
    }
}
