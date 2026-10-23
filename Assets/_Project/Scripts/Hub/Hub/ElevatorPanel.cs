using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Interaction;
using Elevator.Core.Save;
using TMPro;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// Owns the floor buttons and the small floor display. The panel sits on the wall in
    /// perspective; clicking it opens a flat close-up with the real buttons, and clicking the
    /// empty space around the close-up closes it again.
    /// </summary>
    public sealed class ElevatorPanel : MonoBehaviour
    {
        [SerializeField] private RunStateSO runState;
        [SerializeField] private List<ElevatorButton> buttons = new List<ElevatorButton>();
        [SerializeField] private TMP_Text display;

        [Header("Hover")]
        [SerializeField] private ElevatorPanelSurface surface;
        [SerializeField] private WorldHoverOutline outline;

        [Header("Wall / close-up")]
        [SerializeField] private ElevatorPanelSurface wallSurface;
        [SerializeField] private WorldHoverOutline wallOutline;
        [SerializeField] private GameObject closeUp;
        [SerializeField] private ElevatorPanelSurface backdrop;
        [SerializeField] private Transform content;
        [SerializeField, Min(0.01f)] private float tweenSeconds = 0.35f;

        private readonly HashSet<object> _hoverSources = new HashSet<object>();
        private Vector3 _restPos, _restScale, _wallPos;
        private float _wallScale = 0.25f, _dimAlpha;
        private SpriteRenderer _dim;
        private Sequence _seq;
        private bool _closing;

        public event Action<ElevatorFloorSO> FloorSelected;

        public IReadOnlyList<ElevatorButton> Buttons => buttons;

        private void OnEnable()
        {
            foreach (ElevatorButton b in buttons)
            {
                if (b == null) continue;
                b.Pressed += OnPressed;
                b.HoverChanged += OnButtonHover;
            }
            if (surface != null) surface.HoverChanged += OnSurfaceHover;
            if (wallSurface != null)
            {
                wallSurface.HoverChanged += OnWallHover;
                wallSurface.Clicked += Open;
            }
            if (backdrop != null) backdrop.Clicked += Close;
        }

        private void OnDisable()
        {
            foreach (ElevatorButton b in buttons)
            {
                if (b == null) continue;
                b.Pressed -= OnPressed;
                b.HoverChanged -= OnButtonHover;
            }
            if (surface != null) surface.HoverChanged -= OnSurfaceHover;
            if (wallSurface != null)
            {
                wallSurface.HoverChanged -= OnWallHover;
                wallSurface.Clicked -= Open;
            }
            if (backdrop != null) backdrop.Clicked -= Close;
            _hoverSources.Clear();
            if (outline != null) outline.Show(false);
            CloseInstant();
        }

        private void Start()
        {
            CachePoses();
            CloseInstant();
            Refresh();
        }

        // Rest pose = as built (left of the screen); wall pose = shrunk onto the wall panel.
        private void CachePoses()
        {
            if (backdrop != null && backdrop.TryGetComponent(out _dim)) _dimAlpha = _dim.color.a;
            if (content == null) return;
            _restPos = content.position;
            _restScale = content.localScale;
            _wallPos = _restPos;
            if (wallSurface == null || surface == null) return;
            Physics2D.SyncTransforms();
            var wall = wallSurface.GetComponent<Collider2D>();
            var plate = surface.GetComponent<Collider2D>();
            if (wall == null || plate == null || plate.bounds.size.y <= 0f) return;
            _wallScale = wall.bounds.size.y / plate.bounds.size.y;
            _wallPos = wall.bounds.center - (plate.bounds.center - _restPos) * _wallScale;
            _wallPos.z = _restPos.z;
        }

        public bool IsOpen => closeUp != null && closeUp.activeSelf;

        public void Open()
        {
            if (closeUp == null || (IsOpen && !_closing)) return;
            if (wallOutline != null) wallOutline.Show(false);
            _closing = false;
            closeUp.SetActive(true);
            WorldInteraction.ModalRoot = closeUp.transform; // only the close-up reacts while open
            if (!IsOpenTweenable()) return;
            if (_seq == null || !_seq.IsActive()) { content.position = _wallPos; content.localScale = _restScale * _wallScale; SetDim(0f); }
            Play(_restPos, _restScale, _dimAlpha, Ease.OutCubic, null);
        }

        public void Close() => Close(null);

        /// <summary>Shrinks the close-up back onto the wall, then runs <paramref name="then"/>.</summary>
        public void Close(Action then)
        {
            if (!IsOpen) { then?.Invoke(); return; }
            if (_closing) return;
            _closing = true;
            if (!IsOpenTweenable()) { CloseInstant(); then?.Invoke(); return; }
            Play(_wallPos, _restScale * _wallScale, 0f, Ease.InCubic, () => { CloseInstant(); then?.Invoke(); });
        }

        private void CloseInstant()
        {
            _seq?.Kill();
            _closing = false;
            if (content != null) { content.position = _restPos; content.localScale = _restScale == Vector3.zero ? content.localScale : _restScale; }
            SetDim(_dimAlpha);
            _hoverSources.Clear();
            if (outline != null) outline.Show(false);
            if (closeUp == null) return;
            closeUp.SetActive(false);
            if (WorldInteraction.ModalRoot == closeUp.transform) WorldInteraction.ModalRoot = null;
        }

        private bool IsOpenTweenable() => content != null && _restScale != Vector3.zero;

        private void Play(Vector3 pos, Vector3 scale, float dim, Ease ease, TweenCallback done)
        {
            _seq?.Kill();
            _seq = DOTween.Sequence().SetLink(gameObject)
                .Join(content.DOMove(pos, tweenSeconds).SetEase(ease))
                .Join(content.DOScale(scale, tweenSeconds).SetEase(ease));
            if (_dim != null) _seq.Join(DOTween.To(() => _dim.color.a, SetDim, dim, tweenSeconds));
            if (done != null) _seq.OnComplete(done);
        }

        private void SetDim(float a)
        {
            if (_dim == null) return;
            Color c = _dim.color;
            c.a = a;
            _dim.color = c;
        }

        public void Refresh()
        {
            foreach (ElevatorButton b in buttons)
            {
                if (b == null || b.Floor == null) continue;
                b.SetState(FloorAvailability.Evaluate(b.Floor, runState));
            }
            SetDisplay(runState != null && runState.HasActiveRun ? runState.Data.CurrentFloor.ToString() : "--");
        }

        public void SetDisplay(string text)
        {
            if (display != null) display.text = text;
        }

        // Close the close-up first; the ride (camera into the mirror) starts once it is back on the wall.
        private void OnPressed(ElevatorButton button)
        {
            if (_closing) return;
            ElevatorFloorSO floor = button.Floor;
            Close(() => FloorSelected?.Invoke(floor));
        }

        private void OnWallHover(bool on)
        {
            if (wallOutline != null) wallOutline.Show(on && !IsOpen);
        }

        // Panel outline stays on while the pointer is anywhere over the plate or its buttons.
        private void OnButtonHover(ElevatorButton button, bool on) => SetHover(button, on);
        private void OnSurfaceHover(bool on) => SetHover(this, on);

        private void SetHover(object source, bool on)
        {
            if (on) _hoverSources.Add(source);
            else _hoverSources.Remove(source);
            if (outline != null) outline.Show(_hoverSources.Count > 0);
        }
    }
}
