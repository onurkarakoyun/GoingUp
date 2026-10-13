using System;
using DG.Tweening;
using ElevatorGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElevatorGame.Lobby
{
    /// <summary>
    /// Physical-like 2D clickable elevator button mounted on the elevator wall panel.
    /// Handles realistic press depth, mechanical feel, light highlight, and locked/unlocked state.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ElevatorButton2D : MonoBehaviour
    {
        [Header("Button Floor Info")]
        [SerializeField] private int floorNumber = 1;
        [SerializeField] private string floorLabel = "1";
        [SerializeField] private bool isAlarmBell = false;
        [SerializeField] private TextMeshPro labelText;
        [SerializeField] private SpriteRenderer buttonSprite;

        [Header("Colors & Tints")]
        [SerializeField] private Color unlockedColor = Color.white;
        [SerializeField] private Color selectedColor = new Color(1f, 0.88f, 0.45f, 1f); // Warm glowing gold
        [SerializeField] private Color lockedColor = new Color(0.42f, 0.42f, 0.46f, 0.72f); // Dark oxidized

        public event Action<ElevatorButton2D> OnButtonClicked;

        public int FloorNumber => floorNumber;
        public bool IsAlarmBell => isAlarmBell;
        public bool IsUnlocked => isAlarmBell || SaveSystem.IsFloorUnlocked(floorNumber);
        public bool IsSelected { get; private set; }

        private Vector3 _initialLocalPos;
        private Tween _pressTween;

        private void Awake()
        {
            _initialLocalPos = transform.localPosition;
            if (buttonSprite == null) buttonSprite = GetComponent<SpriteRenderer>();
            if (labelText == null) labelText = GetComponentInChildren<TextMeshPro>();

            if (labelText != null && string.IsNullOrEmpty(labelText.text))
            {
                labelText.text = floorLabel;
            }
        }

        private void Start()
        {
            _initialLocalPos = transform.localPosition;
            RefreshVisualState();
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            RefreshVisualState();
        }

        public void RefreshVisualState()
        {
            Color targetColor = lockedColor;
            if (IsUnlocked)
            {
                targetColor = IsSelected ? selectedColor : unlockedColor;
            }

            if (buttonSprite != null)
            {
                buttonSprite.color = targetColor;
            }

            if (labelText != null)
            {
                labelText.color = IsUnlocked ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.6f);
            }
        }

        private void OnMouseDown()
        {
            ClickButton();
        }

        private void Update()
        {
            // Support New Input System mouse click with 2D Raycast
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Vector2 mousePos = Mouse.current.position.ReadValue();
                    Ray ray = cam.ScreenPointToRay(mousePos);
                    var hit = Physics2D.GetRayIntersection(ray);
                    if (hit.collider != null && hit.collider.gameObject == this.gameObject)
                    {
                        ClickButton();
                    }
                }
            }
        }

        public void ClickButton()
        {
            if (isAlarmBell)
            {
                PlayPressAnimation();
                CombatJuice.ScreenShake(0.28f, 0.15f, 14, 90f);
                if (ElevatorLobbyManager.Instance != null)
                {
                    ElevatorLobbyManager.Instance.TriggerAlarm();
                }
                return;
            }

            if (!IsUnlocked)
            {
                // Locked rattle buzz feedback
                transform.DOShakePosition(0.25f, new Vector3(0.04f, 0f, 0f), 15, 90f);
                Debug.Log($"[ElevatorButton] Kat {floorNumber} kilitli! Önceki katın anahtarını bulmalısın.");
                if (ElevatorLobbyManager.Instance != null)
                {
                    ElevatorLobbyManager.Instance.TriggerLocked(floorNumber);
                }
                return;
            }

            // Normal successful press
            PlayPressAnimation();
            CombatJuice.ScreenShake(0.12f, 0.05f, 10, 90f);

            OnButtonClicked?.Invoke(this);
        }

        private void PlayPressAnimation()
        {
            _pressTween?.Kill();
            transform.localPosition = _initialLocalPos;

            // Inward mechanical press into the panel (positive Z into the panel face)
            _pressTween = transform.DOPunchPosition(new Vector3(0f, 0f, 0.08f), 0.16f, 6, 0.5f);
            transform.DOPunchScale(new Vector3(-0.035f, -0.035f, 0f), 0.16f, 6, 0.8f);

            // Subtle button luminous click highlight
            if (buttonSprite != null)
            {
                buttonSprite.DOColor(Color.white * 1.35f, 0.08f).OnComplete(RefreshVisualState);
            }
        }

        private void OnDestroy()
        {
            _pressTween?.Kill();
        }
    }
}
