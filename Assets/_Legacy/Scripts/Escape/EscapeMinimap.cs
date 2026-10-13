using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElevatorGame.Escape
{
    /// <summary>
    /// Compact Minimap displayed in the bottom-left corner.
    /// Shows the 4 rooms and an animated blinking arrow pointing back to Room 1 (Elevator).
    /// </summary>
    public class EscapeMinimap : MonoBehaviour
    {
        [Header("Root & Canvas Group")]
        [SerializeField] private CanvasGroup minimapCanvasGroup;

        [Header("Room Indicators (Rooms 1..4)")]
        [SerializeField] private Image[] roomBoxes; // 0: Room 1 (Elevator), 1: Room 2, 2: Room 3, 3: Room 4 (Boss)
        [SerializeField] private Color normalRoomColor = new Color(0.2f, 0.2f, 0.25f, 0.8f);
        [SerializeField] private Color currentRoomColor = new Color(0.95f, 0.85f, 0.2f, 1f);
        [SerializeField] private Color elevatorRoomColor = new Color(0.2f, 0.9f, 0.4f, 1f);
        [SerializeField] private Color bossRoomColor = new Color(0.9f, 0.2f, 0.2f, 1f);

        [Header("Navigation Arrow")]
        [SerializeField] private RectTransform arrowIndicator;
        [SerializeField] private TextMeshProUGUI objectiveLabel;

        private int _currentRoom = 4;
        private Tween _arrowBlinkTween;

        private void Awake()
        {
            if (minimapCanvasGroup == null) minimapCanvasGroup = GetComponent<CanvasGroup>();
        }

        private void Start()
        {
            UpdateRoomDisplay(_currentRoom);
        }

        public void ShowMinimap(bool isEscapeMode = false)
        {
            if (minimapCanvasGroup != null)
            {
                minimapCanvasGroup.alpha = 0f;
                minimapCanvasGroup.DOFade(1f, 0.35f);
                transform.DOPunchScale(Vector3.one * 0.15f, 0.35f);
            }

            if (isEscapeMode)
            {
                if (objectiveLabel != null)
                {
                    objectiveLabel.text = "KAÇIŞ! ASANSÖRE DÖN!";
                    objectiveLabel.color = Color.red;
                }
                StartArrowBlink();
            }
            else
            {
                if (objectiveLabel != null)
                {
                    objectiveLabel.text = "ZİNDAN HARİTASI";
                    objectiveLabel.color = Color.white;
                }
            }
        }

        public void UpdateRoomDisplay(int roomNumber)
        {
            _currentRoom = Mathf.Clamp(roomNumber, 1, 4);

            if (roomBoxes != null)
            {
                for (int i = 0; i < roomBoxes.Length; i++)
                {
                    if (roomBoxes[i] == null) continue;

                    if (i + 1 == _currentRoom)
                    {
                        roomBoxes[i].color = currentRoomColor;
                    }
                    else if (i == 0)
                    {
                        roomBoxes[i].color = elevatorRoomColor;
                    }
                    else if (i == 3)
                    {
                        roomBoxes[i].color = bossRoomColor;
                    }
                    else
                    {
                        roomBoxes[i].color = normalRoomColor;
                    }
                }
            }

            // Update arrow position or rotation towards Room 1 (to the left)
            if (arrowIndicator != null)
            {
                // Room 1 is on the left
                arrowIndicator.localEulerAngles = new Vector3(0, 0, 180f);
            }
        }

        private void StartArrowBlink()
        {
            if (arrowIndicator == null) return;
            _arrowBlinkTween?.Kill();

            var img = arrowIndicator.GetComponent<Image>();
            if (img != null)
            {
                img.color = Color.red;
                _arrowBlinkTween = img.DOFade(0.2f, 0.35f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
            }
        }

        private void OnDestroy()
        {
            _arrowBlinkTween?.Kill();
        }
    }
}
