using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>"CLEARED" rubber stamp slammed onto the screen when a locked room is cleared.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RoomClearStampHUD : MonoBehaviour
    {
        [SerializeField] private RectTransform stamp;
        [SerializeField] private TMP_Text label;
        [SerializeField] private SoundCue stampSound;
        [SerializeField] private string textKey = "ui.room.cleared";
        [SerializeField, Min(0.1f)] private float holdSeconds = 0.9f;

        private CanvasGroup _group;
        private Sequence _seq;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        private void OnEnable() => FeelEvents.RoomCleared += OnCleared;
        private void OnDisable() => FeelEvents.RoomCleared -= OnCleared;

        private void OnCleared(Vector3 _)
        {
            if (label != null) label.text = Loc.Get(textKey, "CLEARED");
            _seq?.Kill();
            float tilt = Random.Range(-9f, -4f);
            stamp.localScale = Vector3.one * 2.6f;
            stamp.localRotation = Quaternion.Euler(0f, 0f, tilt - 10f);
            _group.alpha = 0f;
            _seq = DOTween.Sequence()
                .AppendInterval(0.25f) // let the slow-motion beat land first
                .Append(DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.08f))
                .Join(stamp.DOScale(1f, 0.16f).SetEase(Ease.InQuad))
                .Join(stamp.DOLocalRotate(new Vector3(0f, 0f, tilt), 0.16f))
                .AppendCallback(() => stampSound.Play())
                .Append(stamp.DOPunchScale(new Vector3(0.12f, -0.08f, 0f), 0.25f, 6, 0.5f))
                .AppendInterval(holdSeconds)
                .Append(DOTween.To(() => _group.alpha, a => _group.alpha = a, 0f, 0.4f))
                .Join(stamp.DOScale(1.08f, 0.4f))
                .SetUpdate(true).SetLink(gameObject);
        }
    }
}
