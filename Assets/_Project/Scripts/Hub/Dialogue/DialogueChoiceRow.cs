using DG.Tweening;
using Elevator.Core.Feel;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Elevator.Hub
{
    /// <summary>
    /// One answer in the dialogue box, drawn as a row: a gold number badge, the text, and a plum
    /// band that slides in under it on hover (text warms and steps right, badge pops). Built in
    /// code on the scene's plain text button, so the hand-made hub scene stays as it is.
    /// </summary>
    public sealed class DialogueChoiceRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler
    {
        private static readonly Color TextIdle = new Color(0.84f, 0.89f, 0.96f);
        private static readonly Color TextHot = new Color(1f, 1f, 1f);
        private static readonly Color BandHot = new Color(0.12f, 0.18f, 0.75f, 0.9f); // menu bar blue

        private Image _band;
        private RectTransform _badge;
        private TMP_Text _label;
        private Vector2 _labelRest;
        private bool _hover;

        private static Sprite _circle, _band9;

        public void Setup(int index, TMP_Text label)
        {
            _label = label;
            _band = GetComponent<Image>();
            _band.sprite = Band;
            _band.type = Image.Type.Sliced;
            _band.color = FxKit.Alpha(BandHot, 0f);

            var le = GetComponent<LayoutElement>();
            if (le == null) le = gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 44f;

            // Badge on the left, the text after it.
            var go = new GameObject("Numara", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _badge = (RectTransform)go.transform;
            _badge.anchorMin = _badge.anchorMax = new Vector2(0f, 0.5f);
            _badge.sizeDelta = new Vector2(30f, 30f);
            _badge.anchoredPosition = new Vector2(24f, 0f);
            var disc = go.AddComponent<Image>();
            disc.sprite = Circle;
            disc.color = new Color(0.12f, 0.18f, 0.75f, 1f);
            disc.raycastTarget = false;
            var numGo = new GameObject("Yazı", typeof(RectTransform));
            numGo.transform.SetParent(_badge, false);
            var nrt = (RectTransform)numGo.transform;
            nrt.anchorMin = Vector2.zero; nrt.anchorMax = Vector2.one;
            nrt.offsetMin = nrt.offsetMax = Vector2.zero;
            var num = numGo.AddComponent<TextMeshProUGUI>();
            num.font = label.font;
            num.text = (index + 1).ToString();
            num.fontSize = 20f;
            num.fontStyle = FontStyles.Bold;
            num.color = new Color(0.95f, 0.96f, 1f, 1f);
            num.alignment = TextAlignmentOptions.Center;
            num.raycastTarget = false;

            RectTransform lrt = label.rectTransform;
            lrt.offsetMin = new Vector2(50f, lrt.offsetMin.y);
            lrt.offsetMax = new Vector2(-10f, lrt.offsetMax.y);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = TextIdle;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            _labelRest = lrt.anchoredPosition;
        }

        public void OnPointerEnter(PointerEventData e) => Hover(true);
        public void OnPointerExit(PointerEventData e) => Hover(false);
        public void OnSelect(BaseEventData e) => Hover(true);
        public void OnDeselect(BaseEventData e) => Hover(false);

        public void OnPointerDown(PointerEventData e)
        {
            if (_badge == null) return;
            _badge.DOKill(true);
            _badge.DOPunchScale(Vector3.one * 0.35f, 0.25f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
            _band.color = FxKit.Alpha(FxKit.Lighten(BandHot, 0.25f), 1f);
            DOTween.To(() => _band.color, c => _band.color = c, BandHot, 0.2f).SetUpdate(true).SetLink(gameObject);
        }

        private void Hover(bool on)
        {
            if (on == _hover || _label == null) return;
            _hover = on;
            DOTween.Kill(_band);
            DOTween.To(() => _band.color.a, a => _band.color = FxKit.Alpha(BandHot, a), on ? BandHot.a : 0f, 0.12f)
                .SetTarget(_band).SetUpdate(true).SetLink(gameObject);
            RectTransform rt = _label.rectTransform;
            DOTween.Kill(rt);
            DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, _labelRest + new Vector2(on ? 8f : 0f, 0f), 0.12f)
                .SetTarget(rt).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            _label.color = on ? TextHot : TextIdle;
            _badge.DOKill();
            _badge.DOScale(on ? 1.15f : 1f, 0.12f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        private void OnDisable()
        {
            _hover = false;
            if (_label != null) { _label.rectTransform.anchoredPosition = _labelRest; _label.color = TextIdle; }
            if (_band != null) _band.color = FxKit.Alpha(BandHot, 0f);
            if (_badge != null) _badge.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ art

        private static Sprite Circle => _circle != null ? _circle : _circle = Shape(64, 0f, (x, y, n) =>
            Mathf.Clamp01(n * 0.5f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f))));

        /// <summary>Rounded band, nine-sliced.</summary>
        private static Sprite Band => _band9 != null ? _band9 : _band9 = Shape(32, 12f, (x, y, n) =>
        {
            const float r = 10f;
            float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
            return Mathf.Clamp01(r - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) + 0.5f);
        });

        private static Sprite Shape(int n, float border, System.Func<int, int, int, float> alpha)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++) px[y * n + x] = new Color(1f, 1f, 1f, alpha(x, y, n));
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }
    }
}
