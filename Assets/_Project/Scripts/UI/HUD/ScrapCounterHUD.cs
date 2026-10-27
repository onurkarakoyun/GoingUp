using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Core.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Banked scrap (survives death). Picked-up scrap flies from the world into the counter,
    /// which then counts up and pops.
    /// </summary>
    public sealed class ScrapCounterHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform icon;
        [SerializeField, Min(0.05f)] private float flightSeconds = 0.55f;
        [SerializeField, Range(1, 8)] private int maxFlyersPerPickup = 4;

        private int _shown;
        private int _target;
        private int _inFlight;
        private Tween _count;
        private RectTransform _canvasRect;
        private Image _iconImage;

        private void Awake()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) _canvasRect = (RectTransform)canvas.rootCanvas.transform;
            if (icon != null) _iconImage = icon.GetComponent<Image>();
        }

        private void OnEnable()
        {
            MetaProgress.ScrapChanged += OnChanged;
            FeelEvents.ScrapCollected += OnCollected;
            _shown = _target = MetaProgress.Scrap;
            SetLabel(_shown);
        }

        private void OnDisable()
        {
            MetaProgress.ScrapChanged -= OnChanged;
            FeelEvents.ScrapCollected -= OnCollected;
        }

        private void OnChanged(int total)
        {
            _target = total;
            if (_inFlight == 0 || total < _shown) CountTo(total); // spending (or no flyers): update now
        }

        private void OnCollected(Vector3 world, int amount)
        {
            Camera cam = Camera.main;
            if (_canvasRect == null || icon == null || _iconImage == null || cam == null) return;
            Vector2 screen = cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screen, null, out Vector2 from);
            Vector2 to = _canvasRect.InverseTransformPoint(icon.position);

            int flyers = Mathf.Clamp(amount, 1, maxFlyersPerPickup);
            for (int i = 0; i < flyers; i++) Fly(from + Random.insideUnitCircle * 18f, to, i * 0.05f);
        }

        private void Fly(Vector2 from, Vector2 to, float delay)
        {
            var go = new GameObject("ScrapFlyer", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_canvasRect, false);
            rt.sizeDelta = icon.rect.size * 0.7f;
            rt.anchoredPosition = from;
            var img = go.AddComponent<Image>();
            img.sprite = _iconImage.sprite;
            img.color = _iconImage.color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            _inFlight++;

            // Arc: swings out sideways, then homes in, shrinking as it lands.
            Vector2 side = new Vector2(-(to - from).y, (to - from).x).normalized * Random.Range(-120f, 120f);
            float t = 0f;
            DOTween.To(() => t, v =>
                {
                    t = v;
                    rt.anchoredPosition = Vector2.Lerp(from, to, v) + side * Mathf.Sin(v * Mathf.PI);
                    rt.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.6f, v);
                }, 1f, flightSeconds)
                .SetDelay(delay).SetEase(Ease.InQuad).SetUpdate(true).SetLink(go)
                .OnComplete(() =>
                {
                    Destroy(go);
                    _inFlight--;
                    if (icon != null)
                    {
                        icon.DOComplete();
                        icon.DOPunchScale(Vector3.one * 0.3f, 0.18f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
                    }
                    if (_inFlight == 0) CountTo(_target);
                });
        }

        private void CountTo(int total)
        {
            _count?.Kill();
            int from = _shown;
            _count = DOTween.To(() => _shown, v => { _shown = v; SetLabel(v); }, total, Mathf.Clamp(Mathf.Abs(total - from) * 0.03f, 0.15f, 0.6f))
                .SetUpdate(true).SetLink(gameObject);
            if (label != null)
            {
                label.transform.DOComplete();
                label.transform.DOPunchScale(Vector3.one * 0.2f, 0.25f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
            }
        }

        private void SetLabel(int v)
        {
            if (label != null) label.text = v.ToString();
        }
    }
}
