using System;
using DG.Tweening;
using Elevator.Core.Interaction;
using TMPro;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>Physical in-world floor button. Missing buttons render as an empty socket.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ElevatorButton : MonoBehaviour, IWorldClickable
    {
        [SerializeField] private ElevatorFloorSO floor;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer socket;
        [SerializeField] private Sprite installedSprite;
        [SerializeField] private Sprite missingSprite;
        [SerializeField] private TMP_Text label;
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private WorldHoverOutline outline;

        [Header("Audio")]
        [SerializeField] private Elevator.Core.Audio.SoundCue hoverSound;
        [SerializeField] private Elevator.Core.Audio.SoundCue pressSound;
        [SerializeField] private Elevator.Core.Audio.SoundCue deniedSound;

        [Header("Colors")]
        [SerializeField] private Color availableLabel = new Color(1f, 0.85f, 0.55f);
        [SerializeField] private Color lockedLabel = new Color(0.45f, 0.4f, 0.35f);
        [SerializeField] private Color lockedTint = new Color(0.6f, 0.6f, 0.6f);

        private Collider2D _collider;
        private FloorButtonState _state = FloorButtonState.Missing;
        private Vector3 _baseScale;

        public ElevatorFloorSO Floor => floor;
        public FloorButtonState State => _state;
        public bool IsInteractable => _state != FloorButtonState.Missing;

        public event Action<ElevatorButton> Pressed;
        /// <summary>Pointer entered (true) / left (false), whatever the button state.</summary>
        public event Action<ElevatorButton, bool> HoverChanged;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            _baseScale = transform.localScale;
            if (glow != null) glow.enabled = false;
        }

        public void SetState(FloorButtonState state)
        {
            _state = state;
            bool installed = state != FloorButtonState.Missing;

            socket.sprite = installed ? installedSprite : missingSprite;
            socket.color = state == FloorButtonState.Locked ? lockedTint : Color.white;
            _collider.enabled = installed;

            if (label != null)
            {
                label.gameObject.SetActive(installed);
                label.text = floor != null ? floor.Label : "?";
                label.color = state == FloorButtonState.Available ? availableLabel : lockedLabel;
            }
            if (glow != null) glow.enabled = false;
            if (outline != null && state != FloorButtonState.Available) outline.Show(false);
        }

        private void ComingSoon()
        {
            var go = new GameObject("ComingSoon");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var t = go.AddComponent<TextMeshPro>();
            t.text = Elevator.Core.Localization.Loc.Get("hub.comingsoon", "COMING SOON");
            t.fontSize = 6f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(1f, 0.85f, 0.45f);
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(30, 10, 20, 255);
            t.rectTransform.sizeDelta = new Vector2(6f, 1.4f);
            t.sortingOrder = 700;
            go.transform.DOLocalMoveY(1.4f, 1.2f).SetEase(Ease.OutQuad).SetLink(go);
            DOTween.To(() => t.alpha, a => t.alpha = a, 0f, 1.2f).SetEase(Ease.InQuad).SetLink(go).OnComplete(() => Destroy(go));
        }

        public void OnPointerEnter()
        {
            HoverChanged?.Invoke(this, true);
            if (_state != FloorButtonState.Available) return;
            if (outline != null) outline.Show(true);
            hoverSound.Play();
            transform.DOKill();
            transform.DOScale(_baseScale * 1.08f, 0.1f).SetLink(gameObject);
            if (glow != null) glow.enabled = true;
        }

        public void OnPointerExit()
        {
            HoverChanged?.Invoke(this, false);
            if (outline != null) outline.Show(false);
            transform.DOKill();
            transform.DOScale(_baseScale, 0.1f).SetLink(gameObject);
            if (glow != null) glow.enabled = false;
        }

        public void OnPointerClick()
        {
            transform.DOKill(complete: true);
            transform.localScale = _baseScale;

            if (_state != FloorButtonState.Available)
            {
                // Denied: short rattle (an installed floor that isn't built yet says so).
                if (floor != null && floor.UnderConstruction && _state == FloorButtonState.Locked) ComingSoon();
                deniedSound.Play();
                transform.DOShakePosition(0.25f, new Vector3(0.05f, 0f, 0f), 30, 0f, false, true).SetLink(gameObject);
                return;
            }

            // Pressed in: sink and come back.
            pressSound.Play();
            transform.DOScale(_baseScale * 0.85f, 0.06f).SetLoops(2, LoopType.Yoyo).SetLink(gameObject);
            Pressed?.Invoke(this);
        }
    }
}
