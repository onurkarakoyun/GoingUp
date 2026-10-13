using DG.Tweening;
using ElevatorGame.Cinematic;
using ElevatorGame.Dungeon;
using ElevatorGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ElevatorGame.Core
{
    public enum GameState
    {
        Menu,
        Transitioning,
        Playing,
        GameOver,
        RoomCleared
    }

    /// <summary>
    /// Master coordinator for game state, game transitions, room completion, and restart flow.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("State")]
        [SerializeField] private GameState currentState = GameState.Menu;

        [Header("Managers & UI")]
        [SerializeField] private ElevatorTransitionManager transitionManager;
        [SerializeField] private GameOverUI gameOverUI;
        [SerializeField] private RoomManager roomManager;

        public GameState CurrentState => currentState;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Ensure DOTween is initialized
            DOTween.Init();
        }

        public void OnGameStarted()
        {
            currentState = GameState.Playing;
            if (gameOverUI != null) gameOverUI.HideInstant();
        }

        public void OnGameOver()
        {
            currentState = GameState.GameOver;
            if (gameOverUI != null)
            {
                gameOverUI.ShowGameOver();
            }
        }

        public void OnRoomCleared()
        {
            currentState = GameState.RoomCleared;
            Debug.Log("[GameManager] Dungeon room cleared! All enemies defeated.");

            if (FloorManager.Instance != null)
            {
                if (FloorManager.Instance.CurrentRoomIndex >= 4)
                {
                    FloorManager.Instance.OnBossDefeated();
                }
                else
                {
                    FloorManager.Instance.AdvanceToNextRoom();
                }
            }
        }

        public void RestartGame()
        {
            DOTween.KillAll();
            // Reload the active scene cleanly
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
