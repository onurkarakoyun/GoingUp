using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Core;
using ElevatorGame.MiniGame;
using ElevatorGame.Player;
using ElevatorGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElevatorGame.Escape
{
    /// <summary>
    /// Manages the 2-minute Escape Phase triggered when the Room 4 Mini-Boss dies.
    /// Controls the 02:00 alarm countdown timer, activates electric floor hazards,
    /// triggers the navigation minimap, and checks for elevator cabin evacuation.
    /// </summary>
    public class EscapePhaseManager : MonoBehaviour
    {
        public static EscapePhaseManager Instance { get; private set; }

        [Header("Timer Configuration")]
        [SerializeField] private float totalEscapeTime = 120f; // 2 minutes
        private float _remainingTime;
        private bool _isEscapeActive;
        private bool _hasEscaped;

        [Header("UI Elements")]
        [SerializeField] private GameObject escapeHUDPanel;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Image alarmVignette;
        [SerializeField] private EscapeMinimap escapeMinimap;

        [Header("Hazards & Traps")]
        [SerializeField] private List<ElectricHazardTrap> hazardTraps = new List<ElectricHazardTrap>();
        [SerializeField] private GameObject escapeChasersRoot;

        [Header("Elevator Exit Trigger")]
        [SerializeField] private Collider2D elevatorExitCollider;

        public bool IsEscapeActive => _isEscapeActive;
        public float RemainingTime => _remainingTime;

        private Tween _alarmPulseTween;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            _remainingTime = totalEscapeTime;
        }

        private void Start()
        {
            if (escapeHUDPanel != null)
            {
                escapeHUDPanel.SetActive(false);
            }

            if (alarmVignette != null)
            {
                alarmVignette.color = new Color(1f, 0f, 0f, 0f);
            }
        }

        private void Update()
        {
            if (!_isEscapeActive || _hasEscaped) return;

            _remainingTime -= Time.deltaTime;

            if (_remainingTime <= 0f)
            {
                _remainingTime = 0f;
                UpdateTimerText();
                TriggerEscapeFailure();
                return;
            }

            UpdateTimerText();
        }

        /// <summary>
        /// Triggered immediately upon Room 4 Mini-Boss defeat.
        /// </summary>
        public void StartEscapePhase()
        {
            if (_isEscapeActive) return;

            _isEscapeActive = true;
            _remainingTime = totalEscapeTime;
            Debug.Log("[EscapePhase] KAÇIŞ FAZI BAŞLADI! 02:00 sayaç devrede.");

            // 1. Show UI & Alarm
            if (escapeHUDPanel != null)
            {
                escapeHUDPanel.SetActive(true);
                escapeHUDPanel.transform.localScale = Vector3.zero;
                escapeHUDPanel.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
            }

            // 2. Alarm screen vignette pulse
            StartAlarmVignette();

            // 3. Shake camera & hit stop for alarm alarm impact
            CombatJuice.ScreenShake(0.4f, 0.35f);

            // 4. Activate Minimap pointing to elevator
            if (escapeMinimap != null)
            {
                escapeMinimap.ShowMinimap(isEscapeMode: true);
                escapeMinimap.UpdateRoomDisplay(4);
            }

            // 5. Activate Electric Floor Hazards
            ActivateHazards();

            // 6. Activate Escape Chasers
            if (escapeChasersRoot != null)
            {
                escapeChasersRoot.SetActive(true);
            }

            FloatingCombatPopup.Show(Vector3.zero + Vector3.up * 2f, "ALARM! 2 DAKİKADA ASANSÖRE DÖN!", Color.red);
        }

        private void StartAlarmVignette()
        {
            if (alarmVignette == null) return;
            _alarmPulseTween?.Kill();

            alarmVignette.color = new Color(1f, 0f, 0f, 0f);
            _alarmPulseTween = alarmVignette.DOFade(0.28f, 0.65f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        }

        private void UpdateTimerText()
        {
            if (timerText == null) return;

            int minutes = Mathf.FloorToInt(_remainingTime / 60f);
            int seconds = Mathf.FloorToInt(_remainingTime % 60f);
            int milliseconds = Mathf.FloorToInt((_remainingTime * 100f) % 100f);

            timerText.text = $"{minutes:00}:{seconds:00}.{milliseconds:00}";

            // Urgency color
            if (_remainingTime < 30f)
            {
                timerText.color = Color.red;
                timerText.transform.localScale = Vector3.one * (1f + Mathf.PingPong(Time.time * 2f, 0.2f));
            }
            else
            {
                timerText.color = new Color(1f, 0.3f, 0.3f, 1f);
            }
        }

        private void ActivateHazards()
        {
            // Find all hazards in scene if list is empty
            if (hazardTraps.Count == 0)
            {
                hazardTraps.AddRange(FindObjectsByType<ElectricHazardTrap>(FindObjectsSortMode.None));
            }

            foreach (var hazard in hazardTraps)
            {
                if (hazard != null)
                {
                    hazard.SetTrapActive(true);
                }
            }
        }

        public void StopEscapePhase(bool success)
        {
            if (success)
            {
                OnPlayerReachedElevator();
            }
            else
            {
                TriggerEscapeFailure();
            }
        }

        /// <summary>
        /// Called when the player steps into the starting elevator cabin in Room 1.
        /// </summary>
        public void OnPlayerReachedElevator()
        {
            if (!_isEscapeActive || _hasEscaped) return;

            _hasEscaped = true;
            _isEscapeActive = false;
            _alarmPulseTween?.Kill();

            Debug.Log("[EscapePhase] BAŞARI! Oyuncu asansöre ulaştı ve katı tamamladı!");

            // Camera shake & victory juice
            CombatJuice.ScreenShake(0.3f, 0.2f);

            if (timerText != null)
            {
                timerText.text = "KAÇIŞ BAŞARILI!";
                timerText.color = Color.green;
            }

            FloatingCombatPopup.Show(Vector3.zero, "ASANSÖRE ULAŞILDI! GÜVENDESİN!", Color.green);

            // Notify FloorManager to proceed
            StartCoroutine(ElevatorAscentSequence());
        }

        private IEnumerator ElevatorAscentSequence()
        {
            yield return new WaitForSeconds(1.2f);

            if (FloorManager.Instance != null)
            {
                FloorManager.Instance.OnPlayerReachedElevatorCabin();
            }
        }

        /// <summary>
        /// Called when timer reaches 0 before the player enters the elevator.
        /// Elevator cables snap, elevator plunges, player dies, permadeath wipes run.
        /// </summary>
        private void TriggerEscapeFailure()
        {
            _isEscapeActive = false;
            _alarmPulseTween?.Kill();

            Debug.LogWarning("[EscapePhase] SÜRE BİTTİ! Asansör boşluğa düştü. Oyuncu öldü!");

            // Violent camera plunge shake
            CombatJuice.ScreenShake(1.2f, 0.7f);

            var player = FindFirstObjectByType<PlayerHealth>();
            if (player != null)
            {
                player.TakeDamage(999);
            }

            // Permadeath: Wipe progress
            SaveSystem.ResetRun();

            var gameOverUI = FindFirstObjectByType<GameOverUI>();
            if (gameOverUI != null)
            {
                gameOverUI.ShowGameOver();
            }
        }

        public void RegisterHazardTrap(ElectricHazardTrap trap)
        {
            if (!hazardTraps.Contains(trap))
            {
                hazardTraps.Add(trap);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // If this component is attached to the Elevator Cabin door trigger
            if (other.GetComponent<PlayerController2D>() != null)
            {
                OnPlayerReachedElevator();
            }
        }

        private void OnDestroy()
        {
            _alarmPulseTween?.Kill();
        }
    }
}
