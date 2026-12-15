using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.Feel;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// "CLEARED" marquee: when a locked room is cleared a plum banner with the HUD's bulb frame
    /// unrolls near the top of the screen, the gold word drops in with a thump, two stars spin in
    /// at its sides, a shine sweeps across, then it rolls back up. The shared FxKit palette and
    /// sparkles, so it matches the world effects under it.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RoomClearStampHUD : MonoBehaviour
    {
        [SerializeField] private RectTransform stamp;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text subLabel;
        [Tooltip("Soft light bar that sweeps across the banner (child of a masked area).")]
        [SerializeField] private RectTransform shine;
        [SerializeField] private SoundCue stampSound;
        [SerializeField] private string textKey = "ui.room.cleared";
        [SerializeField] private string subKey = "ui.room.cleared_sub";
        [SerializeField, Min(0.1f)] private float holdSeconds = 1.1f;

        private CanvasGroup _group;
        private Sequence _seq;
        private RectTransform[] _stars = new RectTransform[0];

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            BuildStars();
        }

        private void OnEnable() => FeelEvents.RoomCleared += OnCleared;
        private void OnDisable() => FeelEvents.RoomCleared -= OnCleared;

        private void BuildStars()
        {
            if (stamp == null) return;
            _stars = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject(i == 0 ? "Star_L" : "Star_R", typeof(RectTransform));
                go.transform.SetParent(stamp, false);
                var img = go.AddComponent<Image>();
                img.sprite = FxKit.Star;
                img.color = new Color(0.55f, 0.7f, 1f); // UI accent blue
                img.raycastTarget = false;
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(i == 0 ? 0f : 1f, 0.5f);
                rt.sizeDelta = new Vector2(86f, 86f);
                rt.anchoredPosition = new Vector2(i == 0 ? -10f : 10f, 6f);
                _stars[i] = rt;
            }
        }

        private void OnCleared(Vector3 _)
        {
            if (stamp == null) return;
            if (label != null)
            {
                label.text = Loc.Get(textKey, "CLEARED");
                label.enableVertexGradient = true;
                label.color = Color.white;
                // Blue UI theme: white word fading to the accent blue.
                Color top = new Color(0.95f, 0.96f, 1f), bottom = new Color(0.55f, 0.7f, 1f);
                label.colorGradient = new VertexGradient(top, top, bottom, bottom);
            }
            if (subLabel != null) subLabel.text = Loc.Get(subKey, "DOORS OPEN");

            _seq?.Kill();
            stamp.localScale = new Vector3(0.05f, 0.85f, 1f);
            stamp.localRotation = Quaternion.identity;
            _group.alpha = 0f;
            if (label != null) { label.transform.localScale = Vector3.one * 1.8f; label.alpha = 0f; }
            if (subLabel != null) subLabel.alpha = 0f;
            foreach (RectTransform s in _stars) { s.localScale = Vector3.zero; s.localRotation = Quaternion.identity; }
            float shineFrom = -stamp.rect.width * 0.65f, shineTo = stamp.rect.width * 0.65f;
            if (shine != null) shine.anchoredPosition = new Vector2(shineFrom, 0f);

            _seq = DOTween.Sequence()
                .AppendInterval(0.2f) // let the slow-motion beat land first
                // Banner unrolls sideways.
                .Append(DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.1f))
                .Join(stamp.DOScale(Vector3.one, 0.32f).SetEase(Ease.OutBack, 1.4f));
            // The word drops in with a thump.
            if (label != null)
            {
                _seq.Insert(0.32f, label.transform.DOScale(1f, 0.18f).SetEase(Ease.InQuad))
                    .Insert(0.32f, DOTween.To(() => label.alpha, a => label.alpha = a, 1f, 0.12f))
                    .InsertCallback(0.5f, () => stampSound.Play())
                    .Insert(0.5f, stamp.DOPunchScale(new Vector3(0.06f, -0.08f, 0f), 0.28f, 6, 0.5f));
            }
            // Stars spin in on both sides.
            for (int i = 0; i < _stars.Length; i++)
            {
                RectTransform s = _stars[i];
                _seq.Insert(0.48f + i * 0.06f, s.DOScale(1f, 0.3f).SetEase(Ease.OutBack))
                    .Insert(0.48f + i * 0.06f, s.DOLocalRotate(new Vector3(0f, 0f, i == 0 ? 180f : -180f), 0.5f, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
            }
            if (subLabel != null) _seq.Insert(0.62f, DOTween.To(() => subLabel.alpha, a => subLabel.alpha = a, 1f, 0.25f));
            if (shine != null)
                _seq.Insert(0.55f, DOTween.To(() => shine.anchoredPosition.x, x => shine.anchoredPosition = new Vector2(x, 0f), shineTo, 0.55f).SetEase(Ease.InOutSine));
            // Stars twinkle while it holds.
            foreach (RectTransform s in _stars)
                _seq.Insert(0.9f, s.DOScale(1.18f, 0.35f).SetLoops(2, LoopType.Yoyo).SetEase(Ease.InOutSine));

            _seq.AppendInterval(holdSeconds)
                // Rolls back up and away.
                .Append(stamp.DOScale(new Vector3(1.04f, 0f, 1f), 0.28f).SetEase(Ease.InBack))
                .Join(DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, 0.3f))
                .SetUpdate(true).SetLink(gameObject);
        }
    }
}
