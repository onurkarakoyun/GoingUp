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

        [Tooltip("Alpha the card drops to while the player walks behind it.")]
        [SerializeField, Range(0f, 1f)] private float makeWayAlpha = 0.22f;

        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _home;
        private bool _shown;
        private float _show;      // slide-in fade 0..1 (tweened)
        private float _makeWay = 1f;
        private Transform _player;
        private Camera _cam;
        private Canvas _canvas;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _rect = (RectTransform)transform;
            _home = _rect.anchoredPosition;
            _group.alpha = 0f;
            _canvas = GetComponentInParent<Canvas>();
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
            DOTween.To(() => _show, a => _show = a, show ? 1f : 0f, slideSeconds)
                .SetUpdate(true).SetTarget(this).SetLink(gameObject);
            DOTween.To(() => _rect.anchoredPosition, p => _rect.anchoredPosition = p, show ? _home : off, slideSeconds)
                .SetEase(show ? Ease.OutCubic : Ease.InCubic).SetUpdate(true).SetTarget(this).SetLink(gameObject);
        }

        // The card sits over the room: when the player walks under it, it fades back so nothing
        // of the play is hidden, and comes back when they move away.
        private void LateUpdate()
        {
            if (_player == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _player = p.transform;
            }
            if (_cam == null) _cam = Camera.main;
            bool under = false;
            if (_player != null && _cam != null && _show > 0.01f)
            {
                Vector3 sp = _cam.WorldToScreenPoint(_player.position + Vector3.up * 0.6f);
                Camera uiCam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, sp, uiCam, out Vector2 local))
                {
                    Rect r = _rect.rect;
                    r.xMin -= 90f; r.xMax += 90f; r.yMin -= 90f; r.yMax += 90f;
                    under = r.Contains(local);
                }
            }
            _makeWay = Mathf.MoveTowards(_makeWay, under ? makeWayAlpha : 1f, Time.unscaledDeltaTime * 4f);
            _group.alpha = _show * _makeWay;
        }
    }
}
