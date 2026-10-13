using System;
using DG.Tweening;
using ElevatorGame.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElevatorGame.Cinematic
{
    /// <summary>
    /// Handles the elevator menu start scene in PERSPECTIVE mode.
    /// Zooms camera directly into the mirror area slightly above center of 'ön' sprite,
    /// flashes screen, and loads the new dungeon scene.
    /// </summary>
    public class ElevatorTransitionManager : MonoBehaviour
    {
        [Header("Elevator & Mirror Targets")]
        [SerializeField] private Transform onSpriteTransform;
        [SerializeField] private Vector3 mirrorOffset = new Vector3(0f, 0.45f, 0f);

        [Header("UI References")]
        [SerializeField] private CanvasGroup menuCanvasGroup;
        [SerializeField] private Button btnStart;
        [SerializeField] private ScreenFadeOverlay screenFade;

        [Header("Perspective Camera Zoom Settings")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float zoomDuration = 1.3f;
        [SerializeField] private float targetZDistance = -1.15f; // Zoom close to mirror in 3D
        [SerializeField] private float targetFov = 42f;
        [SerializeField] private Ease zoomEase = Ease.InOutCubic;

        [Header("Scene Transition")]
        [SerializeField] private string dungeonSceneName = "DungeonScene";

        private Vector3 _initialCamPos;
        private float _initialFov;
        private bool _isTransitioning;

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;

            if (targetCamera != null)
            {
                // Must remain in Perspective mode as requested
                targetCamera.orthographic = false;
                _initialCamPos = targetCamera.transform.position;
                _initialFov = targetCamera.fieldOfView;
            }

            if (onSpriteTransform == null)
            {
                var onObj = GameObject.Find("ön");
                if (onObj == null) onObj = GameObject.Find("Asansör/ön");
                if (onObj != null) onSpriteTransform = onObj.transform;
            }

            if (btnStart != null)
            {
                btnStart.onClick.AddListener(OnStartButtonClicked);
            }
        }

        /// <summary>
        /// Triggered when the user clicks "Oyuna Başla".
        /// </summary>
        public void OnStartButtonClicked()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            // 1. Lock button interactions & fade out menu canvas
            if (btnStart != null) btnStart.interactable = false;

            if (menuCanvasGroup != null)
            {
                menuCanvasGroup.blocksRaycasts = false;
                menuCanvasGroup.DOFade(0f, 0.35f).OnComplete(() =>
                {
                    menuCanvasGroup.gameObject.SetActive(false);
                });
            }

            // 2. Perspective Camera moves forward towards mirror (slightly above center of 'ön')
            if (targetCamera != null)
            {
                Vector3 basePos = onSpriteTransform != null ? onSpriteTransform.position : Vector3.zero;
                Vector3 targetPos = new Vector3(
                    basePos.x + mirrorOffset.x,
                    basePos.y + mirrorOffset.y,
                    targetZDistance
                );

                // Zoom movement in 3D
                targetCamera.transform.DOMove(targetPos, zoomDuration).SetEase(zoomEase);
                targetCamera.DOFieldOfView(targetFov, zoomDuration)
                    .SetEase(zoomEase)
                    .OnComplete(OnZoomCompleted);
            }
            else
            {
                OnZoomCompleted();
            }
        }

        private void OnZoomCompleted()
        {
            // 3. Screen flash / fade and load new scene
            if (screenFade != null)
            {
                screenFade.FadeIn(0.25f, () =>
                {
                    DOTween.KillAll();
                    SceneManager.LoadScene(dungeonSceneName);
                });
            }
            else
            {
                DOTween.KillAll();
                SceneManager.LoadScene(dungeonSceneName);
            }
        }

        private void OnDestroy()
        {
            if (targetCamera != null)
            {
                DOTween.Kill(targetCamera);
                DOTween.Kill(targetCamera.transform);
            }
        }
    }
}
