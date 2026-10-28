using DG.Tweening;
using Elevator.Input;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>
    /// Hold Caps Lock (MapZoom) to blow the minimap up to the centre of the screen over a dark
    /// backdrop. Moves the same map, so it always shows the same state.
    /// </summary>
    public sealed class MinimapExpander : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private RectTransform mapPanel;
        [SerializeField] private CanvasGroup backdrop;
        [SerializeField, Min(1f)] private float expandedScale = 2.2f;
        [SerializeField, Min(0.01f)] private float duration = 0.12f;

        private Vector2 _anchorMin, _anchorMax, _pivot, _position;
        private Vector3 _scale;
        private bool _expanded;

        private void Awake()
        {
            if (mapPanel == null) return;
            _anchorMin = mapPanel.anchorMin;
            _anchorMax = mapPanel.anchorMax;
            _pivot = mapPanel.pivot;
            _position = mapPanel.anchoredPosition;
            _scale = mapPanel.localScale;
            if (backdrop != null)
            {
                backdrop.alpha = 0f;
                backdrop.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            if (input == null || mapPanel == null) return;
            bool held = input.MapZoomHeld && !Elevator.Core.Timing.GameTime.IsPaused;
            if (held == _expanded) return;
            _expanded = held;

            mapPanel.DOKill();
            var minimap = mapPanel.GetComponent<MinimapHUD>();
            if (minimap != null) minimap.SetOverview(held);
            if (held)
            {
                Vector3 world = mapPanel.position;
                mapPanel.anchorMin = mapPanel.anchorMax = mapPanel.pivot = new Vector2(0.5f, 0.5f);
                mapPanel.position = world; // keep it where it was, then slide to the centre
                DOTween.To(() => mapPanel.anchoredPosition, p => mapPanel.anchoredPosition = p, Vector2.zero, duration)
                    .SetEase(Ease.OutCubic).SetTarget(mapPanel).SetLink(gameObject);
                mapPanel.DOScale(_scale * expandedScale, duration).SetEase(Ease.OutCubic).SetLink(gameObject);
            }
            else
            {
                mapPanel.anchorMin = _anchorMin;
                mapPanel.anchorMax = _anchorMax;
                mapPanel.pivot = _pivot;
                mapPanel.anchoredPosition = _position;
                mapPanel.localScale = _scale;
            }
            if (backdrop != null)
            {
                backdrop.DOKill();
                DOTween.To(() => backdrop.alpha, a => backdrop.alpha = a, held ? 1f : 0f, duration).SetTarget(backdrop).SetLink(gameObject);
            }
        }
    }
}
