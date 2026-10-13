using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElevatorGame.Lobby
{
    /// <summary>
    /// Controls the Elevator Lobby, physical floor selection buttons, mirror ambiance tint,
    /// and the cinematic transition into the selected dungeon floor.
    /// </summary>
    public class ElevatorLobbyManager : MonoBehaviour
    {
        public static ElevatorLobbyManager Instance { get; private set; }

        [Header("Floor Buttons")]
        [SerializeField] private List<ElevatorButton2D> floorButtons = new List<ElevatorButton2D>();
        [SerializeField] private int currentlySelectedFloor = 1;

        [Header("Mirror & Portal")]
        [SerializeField] private MirrorAmbianceView mirrorAmbiance;
        [SerializeField] private Transform mirrorFocusPoint;

        [Header("UI Controls")]
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private Button btnEnterFloor;
        [SerializeField] private TextMeshProUGUI txtSelectedFloorInfo;
        [SerializeField] private ScreenFadeOverlay screenFade;

        [Header("In-World Panel Display")]
        [SerializeField] private ElevatorPanelDisplay panelDisplay;

        [Header("Camera Zoom Settings")]
        [SerializeField] private Camera lobbyCamera;
        [SerializeField] private float zoomDuration = 1.3f;
        [SerializeField] private float targetZDistance = -1.15f;
        [SerializeField] private float targetFov = 42f;

        private bool _isTransitioning;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (lobbyCamera == null) lobbyCamera = Camera.main;

            if (btnEnterFloor != null)
            {
                btnEnterFloor.onClick.AddListener(ConfirmAndEnterFloor);
            }
        }

        private void Start()
        {
            // Auto register buttons if list is empty
            if (floorButtons.Count == 0)
            {
                floorButtons.AddRange(FindObjectsByType<ElevatorButton2D>(FindObjectsSortMode.None));
            }

            foreach (var btn in floorButtons)
            {
                if (btn != null)
                {
                    btn.OnButtonClicked += HandleFloorButtonClicked;
                }
            }

            // Default to floor 1 or highest unlocked
            SelectFloor(currentlySelectedFloor);
        }

        private void HandleFloorButtonClicked(ElevatorButton2D clickedBtn)
        {
            SelectFloor(clickedBtn.FloorNumber);
        }

        public void SelectFloor(int floorNum)
        {
            currentlySelectedFloor = floorNum;

            foreach (var btn in floorButtons)
            {
                if (btn != null)
                {
                    btn.SetSelected(btn.FloorNumber == currentlySelectedFloor);
                }
            }

            // Update mirror portal reflection color
            Color floorColor = GetColorForFloor(floorNum);
            if (mirrorAmbiance != null)
            {
                mirrorAmbiance.SetAmbianceColor(floorColor);
            }

            // Update UI info
            if (txtSelectedFloorInfo != null)
            {
                txtSelectedFloorInfo.text = $"SEÇİLİ KAT: {GetFloorTitle(floorNum)}";
                txtSelectedFloorInfo.color = floorColor;
            }

            // Update in-world physical panel screen
            if (panelDisplay != null)
            {
                panelDisplay.DisplayFloor(floorNum, GetFloorTitle(floorNum));
            }
        }

        public void TriggerAlarm()
        {
            if (panelDisplay != null)
            {
                panelDisplay.TriggerAlarmAlert();
            }
        }

        public void TriggerLocked(int floorNum)
        {
            if (panelDisplay != null)
            {
                panelDisplay.TriggerLockedAlert(floorNum);
            }
        }

        public void RefreshDisplay()
        {
            if (panelDisplay != null)
            {
                panelDisplay.DisplayFloor(currentlySelectedFloor, GetFloorTitle(currentlySelectedFloor));
            }
        }

        public void ConfirmAndEnterFloor()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            FloorManager.SelectedFloor = currentlySelectedFloor;

            if (btnEnterFloor != null) btnEnterFloor.interactable = false;

            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.blocksRaycasts = false;
                menuCanvasGroup.DOFade(0f, 0.35f).OnComplete(() =>
                {
                    menuCanvasGroup.gameObject.SetActive(false);
                });
            }

            // Perspective camera zoom towards mirror center
            if (lobbyCamera != null)
            {
                Vector3 focusPos = mirrorFocusPoint != null ? mirrorFocusPoint.position : new Vector3(0f, 0.45f, 0f);
                Vector3 targetPos = new Vector3(focusPos.x, focusPos.y, targetZDistance);

                lobbyCamera.transform.DOMove(targetPos, zoomDuration).SetEase(Ease.InOutCubic);
                lobbyCamera.DOFieldOfView(targetFov, zoomDuration)
                    .SetEase(Ease.InOutCubic)
                    .OnComplete(OnZoomCompleted);
            }
            else
            {
                OnZoomCompleted();
            }
        }

        private void OnZoomCompleted()
        {
            if (screenFade != null)
            {
                screenFade.FadeIn(0.25f, () =>
                {
                    DOTween.KillAll();
                    SceneManager.LoadScene("DungeonScene");
                });
            }
            else
            {
                DOTween.KillAll();
                SceneManager.LoadScene("DungeonScene");
            }
        }

        private Color GetColorForFloor(int floor)
        {
            switch (floor)
            {
                case -2: return new Color(0.25f, 0.75f, 0.95f, 1f); // Tutorial Cyan
                case -1: return new Color(0.95f, 0.8f, 0.25f, 1f);  // Practice Amber
                case 1: return new Color(0.9f, 0.25f, 0.25f, 1f);   // Floor 1 Crimson
                case 2: return new Color(0.25f, 0.85f, 0.45f, 1f);  // Floor 2 Toxic Green
                case 3: return new Color(0.65f, 0.25f, 0.95f, 1f);  // Floor 3 Dark Violet
                case 4: return new Color(0.95f, 0.5f, 0.15f, 1f);   // Floor 4 Machine Orange
                case 5: return new Color(0.95f, 0.15f, 0.2f, 1f);   // Floor 5 Abyssal Red
                default: return Color.white;
            }
        }

        private string GetFloorTitle(int floor)
        {
            switch (floor)
            {
                case -2: return "Kat -2: Eğitim Odası";
                case -1: return "Kat -1: Deneme Arenası";
                case 1: return "Kat 1: Paslı Maden";
                case 2: return "Kat 2: Çürük Tüneller";
                case 3: return "Kat 3: Karanlık Derinlik";
                case 4: return "Kat 4: Mekanik Kalp";
                case 5: return "Kat 5: Asansör Çekirdeği (Boss)";
                default: return $"Kat {floor}";
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
