using System;
using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Escape;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElevatorGame.Core
{
    [Serializable]
    public class FloorInfo
    {
        public int floorNumber;
        public string floorName;
        public Color themeColor;
        public float enemyHpMultiplier = 1.0f;
        public float enemySpeedMultiplier = 1.0f;
    }

    /// <summary>
    /// Master floor & room flow controller managing the 4-room progression,
    /// mini-game rooms, mini-boss room, escape phase, and floor transitions.
    /// </summary>
    public class FloorManager : MonoBehaviour
    {
        public static FloorManager Instance { get; private set; }

        public static int SelectedFloor { get; set; } = 1;

        [Header("Floor Configuration")]
        [SerializeField] private List<FloorInfo> floorDefinitions = new List<FloorInfo>
        {
            new FloorInfo { floorNumber = -2, floorName = "Eğitim (Tutorial)", themeColor = new Color(0.2f, 0.7f, 0.9f, 1f), enemyHpMultiplier = 0.6f, enemySpeedMultiplier = 0.8f },
            new FloorInfo { floorNumber = -1, floorName = "Deneme Odası (Practice)", themeColor = new Color(0.9f, 0.75f, 0.2f, 1f), enemyHpMultiplier = 0.8f, enemySpeedMultiplier = 0.9f },
            new FloorInfo { floorNumber = 1, floorName = "Kat 1: Paslı Maden", themeColor = new Color(0.85f, 0.25f, 0.25f, 1f), enemyHpMultiplier = 1.0f, enemySpeedMultiplier = 1.0f },
            new FloorInfo { floorNumber = 2, floorName = "Kat 2: Çürük Tüneller", themeColor = new Color(0.25f, 0.85f, 0.45f, 1f), enemyHpMultiplier = 1.3f, enemySpeedMultiplier = 1.1f },
            new FloorInfo { floorNumber = 3, floorName = "Kat 3: Karanlık Derinlik", themeColor = new Color(0.6f, 0.25f, 0.9f, 1f), enemyHpMultiplier = 1.6f, enemySpeedMultiplier = 1.2f },
            new FloorInfo { floorNumber = 4, floorName = "Kat 4: Mekanik Kalp", themeColor = new Color(0.95f, 0.45f, 0.15f, 1f), enemyHpMultiplier = 2.0f, enemySpeedMultiplier = 1.3f },
            new FloorInfo { floorNumber = 5, floorName = "Kat 5: Asansör Çekirdeği (Final Boss)", themeColor = new Color(0.95f, 0.1f, 0.15f, 1f), enemyHpMultiplier = 2.6f, enemySpeedMultiplier = 1.4f }
        };

        [Header("Room State")]
        [SerializeField] private int currentRoomIndex = 1; // 1, 2, 3: Monsters + Mini-Game, 4: Mini-Boss
        [SerializeField] private bool isEscapePhaseActive = false;

        public event Action<int> OnRoomChanged;
        public event Action OnFloorCleared;

        public int CurrentRoomIndex => currentRoomIndex;
        public bool IsEscapePhaseActive => isEscapePhaseActive;

        public FloorInfo CurrentFloorInfo
        {
            get
            {
                var info = floorDefinitions.Find(f => f.floorNumber == SelectedFloor);
                return info ?? floorDefinitions[2]; // Default to Floor 1
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            Debug.Log($"[FloorManager] Loaded Floor {SelectedFloor} ({CurrentFloorInfo.floorName}), Starting Room {currentRoomIndex}");
            OnRoomChanged?.Invoke(currentRoomIndex);
        }

        /// <summary>
        /// Advance to next room in current floor.
        /// Rooms 1, 2, 3 have waves + mini-games. Room 4 has the Mini-Boss.
        /// </summary>
        public void AdvanceToNextRoom()
        {
            if (currentRoomIndex < 4)
            {
                currentRoomIndex++;
                Debug.Log($"[FloorManager] Advanced to Room {currentRoomIndex}/4");
                OnRoomChanged?.Invoke(currentRoomIndex);
            }
        }

        /// <summary>
        /// Called when Room 4 Mini-Boss dies. Starts the 2-minute escape phase!
        /// </summary>
        public void OnBossDefeated()
        {
            isEscapePhaseActive = true;
            Debug.Log("[FloorManager] Mini-Boss defeated! Starting 2-minute Escape Phase!");

            if (EscapePhaseManager.Instance != null)
            {
                EscapePhaseManager.Instance.StartEscapePhase();
            }
        }

        /// <summary>
        /// Called when player successfully runs back and enters the elevator cabin in Room 1 during escape phase.
        /// </summary>
        public void OnPlayerReachedElevatorCabin()
        {
            OnElevatorReachedInEscape();
        }

        public void OnElevatorReachedInEscape()
        {
            if (!isEscapePhaseActive) return;

            Debug.Log("[FloorManager] Player safely reached the elevator! Floor Cleared!");
            isEscapePhaseActive = false;

            if (EscapePhaseManager.Instance != null)
            {
                EscapePhaseManager.Instance.StopEscapePhase(true);
            }

            // Unlock next floor and save run state
            SaveSystem.AddFloorKey(SelectedFloor);
            SaveSystem.CurrentRun.currentFloor = SelectedFloor + 1;
            SaveSystem.SaveRun();

            OnFloorCleared?.Invoke();

            // Return to Elevator Lobby
            DOVirtual.DelayedCall(1.2f, () =>
            {
                SceneManager.LoadScene("SampleScene");
            });
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
