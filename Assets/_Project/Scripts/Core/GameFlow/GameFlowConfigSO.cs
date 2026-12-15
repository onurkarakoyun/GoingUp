using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.GameFlow
{
    [Serializable]
    public struct FloorSceneEntry
    {
        [Tooltip("-2 = Tutorial, -1 = Practice, 1..4 = run floors, 5 = final boss.")]
        public int FloorNumber;
        public string SceneName;
    }

    public enum HomeState
    {
        MainMenu,
        Hub
    }

    [CreateAssetMenu(menuName = "Elevator/Game Flow/Game Flow Config", fileName = "GameFlowConfig")]
    public sealed class GameFlowConfigSO : ScriptableObject
    {
        [Header("Scenes")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string hubScene = "ElevatorHub";
        [SerializeField] private List<FloorSceneEntry> floors = new List<FloorSceneEntry>();

        [Header("Boot")]
        [Tooltip("Where the game starts and where it returns after a run ends. Hub until the Main Menu milestone exists.")]
        [SerializeField] private HomeState homeState = HomeState.Hub;

        [Header("Fades")]
        [SerializeField, Min(0f)] private float fadeDuration = 0.35f;
        [SerializeField] private Color defaultFadeColor = Color.black;
        [Tooltip("Mirror dive flash when entering a floor.")]
        [SerializeField] private Color floorEnterFadeColor = Color.white;

        [Header("Rules")]
        [Tooltip("Floors below this number are pre-run only (Tutorial, Practice).")]
        [SerializeField] private int firstRunFloor = 1;
        [Tooltip("Floor a brand-new player's first Play goes to.")]
        [SerializeField] private int tutorialFloor = -2;
        [SerializeField] private int finalFloor = 5;
        [SerializeField] private float gameOverDelaySeconds = 2.5f;
        [SerializeField] private float victoryDelaySeconds = 4f;

        public HomeState Home => homeState;
        public float FadeDuration => fadeDuration;
        public Color DefaultFadeColor => defaultFadeColor;
        public Color FloorEnterFadeColor => floorEnterFadeColor;
        public string MainMenuScene => mainMenuScene;
        public string HubScene => hubScene;
        public int FirstRunFloor => firstRunFloor;
        public int TutorialFloor => tutorialFloor;
        public int FinalFloor => finalFloor;
        public float GameOverDelaySeconds => gameOverDelaySeconds;
        public float VictoryDelaySeconds => victoryDelaySeconds;

        public bool IsRunFloor(int floor) => floor >= firstRunFloor;

        public bool TryGetFloorScene(int floor, out string sceneName)
        {
            foreach (FloorSceneEntry entry in floors)
            {
                if (entry.FloorNumber == floor)
                {
                    sceneName = entry.SceneName;
                    return !string.IsNullOrEmpty(sceneName);
                }
            }
            sceneName = null;
            return false;
        }
    }
}
