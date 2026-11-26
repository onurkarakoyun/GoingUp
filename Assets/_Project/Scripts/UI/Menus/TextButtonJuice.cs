using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Text-only button feel (Game Feel "Button Press Juice"): hover grows to 1.06 in 80 ms and
    /// lifts the label 2 px in a warmer colour; press squashes to 0.94 (40 ms), then overshoots
    /// to 1.08 and settles back. Works on unscaled time, so it runs in paused menus.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class TextButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color idle = new Color(0.93f, 0.85f, 0.66f);
        [SerializeField] private Color hot = new Color(1f, 0.97f, 0.85f);

        private Vector2 _labelRest;
        private bool _hover;

        private void Awake()
        {
            if (label == null) label = GetComponentInChildren<TMP_Text>();
            if (label != null) { _labelRest = label.rectTransform.anchoredPosition; label.color = idle; }
        }

        private void OnDisable()
        {
            _hover = false;
            transform.DOKill();
            transform.localScale = Vector3.one;
            if (label != null) { label.rectTransform.anchoredPosition = _labelRest; label.color = idle; }
        }

        public void OnPointerEnter(PointerEventData e) => Hover(true);
        public void OnPointerExit(PointerEventData e) => Hover(false);
        public void OnSelect(BaseEventData e) => Hover(true);
        public void OnDeselect(BaseEventData e) => Hover(false);

        public void OnPointerDown(PointerEventData e)
        {
            transform.DOKill();
            DOTween.Sequence()
                .Append(transform.DOScale(0.94f, 0.04f).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(1.08f, 0.06f).SetEase(Ease.OutQuad))
                .Append(transform.DOScale(_hover ? 1.06f : 1f, 0.1f).SetEase(Ease.OutBack))
                .SetTarget(transform).SetUpdate(true).SetLink(gameObject);
        }

        private void Hover(bool on)
        {
            if (on == _hover) return;
            _hover = on;
            transform.DOKill();
            transform.DOScale(on ? 1.06f : 1f, 0.08f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            if (label == null) return;
            RectTransform rt = label.rectTransform;
            DOTween.Kill(rt);
            DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, _labelRest + new Vector2(0f, on ? 2f : 0f), 0.08f)
                .SetTarget(rt).SetUpdate(true).SetLink(gameObject);
            label.color = on ? hot : idle;
        }
    }
}
