using DG.Tweening;
using Elevator.Core.Interaction;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>
    /// Rules card on the right edge of the screen while the player is in a mini-game room
    /// (bedroom lamps, sleeping king, shell game). Slides in from the right, slides out when
    /// the puzzle is solved or the player leaves the room.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PuzzleGuideHUD : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField, Min(0f)] private float slideDistance = 80f;
        [SerializeField, Min(0.05f)] private float slideSeconds = 0.3f;

        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _home;
        private bool _shown;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _rect = (RectTransform)transform;
            _home = _rect.anchoredPosition;
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
        }

        private void OnEnable()
        {
            PuzzleGuide.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => PuzzleGuide.Changed -= Refresh;

        private void Refresh()
        {
            if (PuzzleGuide.Visible)
            {
                if (title != null) title.text = PuzzleGuide.Title;
                if (body != null) body.text = PuzzleGuide.Body;
                if (!_shown) Slide(true);
            }
            else if (_shown) Slide(false);
        }

        private void Slide(bool show)
        {
            _shown = show;
            DOTween.Kill(this);
            Vector2 off = _home + new Vector2(slideDistance, 0f);
            if (show) _rect.anchoredPosition = off;
            DOTween.To(() => _group.alpha, a => _group.alpha = a, show ? 1f : 0f, slideSeconds)
                .SetUpdate(true).SetTarget(this).SetLink(gameObject);
            DOTween.To(() => _rect.anchoredPosition, p => _rect.anchoredPosition = p, show ? _home : off, slideSeconds)
                .SetEase(show ? Ease.OutCubic : Ease.InCubic).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        }
    }
}
