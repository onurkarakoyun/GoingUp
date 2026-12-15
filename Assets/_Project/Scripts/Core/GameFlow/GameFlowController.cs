using Elevator.Core.Events;
using Elevator.Core.GameFlow.States;
using Elevator.Core.Save;
using Elevator.Core.Scenes;
using UnityEngine;

namespace Elevator.Core.GameFlow
{
    /// <summary>
    /// Lives in the persistent Bootstrap scene. Listens to request channels and drives
    /// the game state machine. Gameplay systems never call this directly.
    /// </summary>
    public sealed class GameFlowController : MonoBehaviour
    {
        [Header("Config & Services")]
        [SerializeField] private GameFlowConfigSO config;
        [SerializeField] private SaveServiceSO saveService;
        [SerializeField] private RunStateSO runState;
        [SerializeField] private ScreenFaderBase fader;

        [Header("Request Channels (listened)")]
        [Tooltip("Main menu PLAY: go to the elevator hub without loading a save.")]
        [SerializeField] private VoidEventChannelSO hubRequested;
        [Tooltip("Main menu CONTINUE: load the saved floor (or the hub if there is no save).")]
        [SerializeField] private VoidEventChannelSO startRunRequested;
        [SerializeField] private IntEventChannelSO enterFloorRequested;
        [Tooltip("Floor progression item taken: the escape phase starts.")]
        [SerializeField] private VoidEventChannelSO escapeTriggered;
        [SerializeField] private VoidEventChannelSO reachedElevator;
        [SerializeField] private VoidEventChannelSO finalBossDefeated;
        [SerializeField] private VoidEventChannelSO playerDied;
        [Tooltip("Pause menu: back to the main menu (the save is kept).")]
        [SerializeField] private VoidEventChannelSO homeRequested;
        [Tooltip("Pause BACK TO ELEVATOR / practice exit door: leave the floor for the hub (the run is abandoned).")]
        [SerializeField] private VoidEventChannelSO elevatorRequested;
        [Tooltip("Run summary CONTINUE: stop waiting on the end-of-run screen.")]
        [SerializeField] private VoidEventChannelSO runEndContinue;

        [Header("Story")]
        [Tooltip("Played (once per slot) between the fade-out and the hub after the first floor-1 escape.")]
        [SerializeField] private MonoBehaviour cutscenePlayer;
        [SerializeField] private ScriptableObject escapeCutscene;

        [Header("Broadcast Channels (raised)")]
        [SerializeField] private GameStateChannelSO gameStateChanged;

        private GameFlowStateMachine _machine;
        private GameFlowContext _context;
        private bool _busy;
        private bool _endContinue;

        public GameState CurrentState => _machine?.Current?.Id ?? GameState.Boot;

        private int CurrentFloorNumber => runState != null && runState.HasActiveRun ? runState.Data.CurrentFloor : 0;

        private void Awake()
        {
            _context = new GameFlowContext(config, new SceneLoader(), saveService, runState);
            _machine = new GameFlowStateMachine();
            _machine.StateChanged += OnStateChanged;
        }

        private void OnEnable()
        {
            Subscribe(hubRequested, OnHubRequested);
            Subscribe(startRunRequested, OnStartRunRequested);
            if (enterFloorRequested != null) enterFloorRequested.Raised += OnEnterFloorRequested;
            Subscribe(escapeTriggered, OnEscapeTriggered);
            Subscribe(reachedElevator, OnReachedElevator);
            Subscribe(finalBossDefeated, OnFinalBossDefeated);
            Subscribe(playerDied, OnPlayerDied);
            Subscribe(homeRequested, OnHomeRequested);
            Subscribe(elevatorRequested, OnElevatorRequested);
            Subscribe(runEndContinue, OnRunEndContinue);
        }

        private void OnDisable()
        {
            Unsubscribe(hubRequested, OnHubRequested);
            Unsubscribe(startRunRequested, OnStartRunRequested);
            if (enterFloorRequested != null) enterFloorRequested.Raised -= OnEnterFloorRequested;
            Unsubscribe(escapeTriggered, OnEscapeTriggered);
            Unsubscribe(reachedElevator, OnReachedElevator);
            Unsubscribe(finalBossDefeated, OnFinalBossDefeated);
            Unsubscribe(playerDied, OnPlayerDied);
            Unsubscribe(homeRequested, OnHomeRequested);
            Unsubscribe(elevatorRequested, OnElevatorRequested);
            Unsubscribe(runEndContinue, OnRunEndContinue);
        }

        private void Start()
        {
            runState.Clear();
            if (fader != null) fader.SetOpaque(config.DefaultFadeColor);

            switch (GameFlowBoot.Consume())
            {
                case BootEntry.Hub:
                    // A brand-new player's first Play starts in the tutorial, not the hub.
                    if (config.TryGetFloorScene(config.TutorialFloor, out _) && RunHistory.TakeFirstPlay())
                        OnEnterFloorRequested(config.TutorialFloor);
                    else OnHubRequested();
                    break;
                case BootEntry.ContinueRun: OnStartRunRequested(); break;
                default: _ = GoHomeAsync(); break;
            }
        }

        // ---------- Request handlers ----------

        private void OnHubRequested()
        {
            if (_busy) return;
            _ = TransitionAsync(new HubState(_context), config.DefaultFadeColor);
        }

        private void OnStartRunRequested()
        {
            if (_busy) return;

            // A saved run restarts from the start of its saved floor.
            if (saveService.TryLoad(out RunSaveData data))
            {
                runState.LoadRun(data);
                _ = TransitionAsync(new FloorState(_context, data.CurrentFloor), config.FloorEnterFadeColor);
                return;
            }
            _ = TransitionAsync(new HubState(_context), config.DefaultFadeColor);
        }

        private void OnEnterFloorRequested(int floor)
        {
            if (_busy) return;
            if (!config.IsRunFloor(floor) && runState.HasActiveRun)
            {
                Debug.LogWarning($"[GameFlow] Floor {floor} is only available before a run starts.");
                return;
            }
            _ = TransitionAsync(new FloorState(_context, floor), config.FloorEnterFadeColor);
        }

        private void OnEscapeTriggered()
        {
            if (_busy || CurrentState != GameState.Floor) return;
            _ = _machine.ChangeStateAsync(new EscapeState()); // same scene, no fade
        }

        private void OnReachedElevator()
        {
            if (_busy) return;
            if (CurrentState != GameState.Escape && CurrentState != GameState.Floor) return;

            if (runState.HasActiveRun)
            {
                runState.Data.HighestClearedFloor = Mathf.Max(runState.Data.HighestClearedFloor, runState.Data.CurrentFloor);
            }
            bool firstFloor = runState.HasActiveRun && CurrentFloorNumber == 1;
            if (runState.HasActiveRun) RunHistory.RecordEscape(CurrentFloorNumber);
            // Buttons carried out stay in the elevator panel after this run is over.
            if (runState.HasActiveRun) foreach (string id in runState.Data.RepairItemIds) RunHistory.RecordRepairItem(id);
            else RunHistory.RecordTutorial(); // pre-run floors (tutorial) end at an elevator too
            _ = LeaveFloorAsync(firstFloor);
        }

        // The floor freezes the moment the cabin is reached: nothing can follow the player in or
        // hurt them while the doors close, the escape cutscene plays and the hub loads.
        private async Awaitable LeaveFloorAsync(bool cutscene)
        {
            Timing.GameTime.Pause(this);
            try
            {
                await TransitionAsync(new HubState(_context), config.DefaultFadeColor, cutscene ? PlayEscapeCutscene : null);
            }
            finally
            {
                Timing.GameTime.Resume(this);
            }
        }

        private void OnFinalBossDefeated()
        {
            _ = EndRunAsync(GameState.Victory, config.VictoryDelaySeconds);
        }

        private void OnHomeRequested()
        {
            if (_busy) return;
            if (CurrentState == GameState.Floor || CurrentState == GameState.Escape) RunHistory.RecordReturn(CurrentFloorNumber);
            Timing.GameTime.ResetAll();
            _ = GoHomeAsync();
        }

        private void OnElevatorRequested()
        {
            if (_busy) return;
            if (CurrentState != GameState.Floor && CurrentState != GameState.Escape) return;
            RunHistory.RecordReturn(CurrentFloorNumber);
            if (runState.HasActiveRun)
            {
                // Walking out mid-floor ends the run; scrap is banked already, items are lost.
                saveService.Delete();
                runState.Clear();
            }
            Timing.GameTime.ResetAll();
            _ = TransitionAsync(new HubState(_context), config.DefaultFadeColor);
        }

        private void OnRunEndContinue() => _endContinue = true;

        private void OnPlayerDied()
        {
            if (CurrentState == GameState.GameOver) return;
            RunHistory.RecordDeath(CurrentFloorNumber);
            _ = EndRunAsync(GameState.GameOver, config.GameOverDelaySeconds);
        }

        // ---------- Transitions ----------

        private async Awaitable TransitionAsync(IGameState next, Color fadeColor, System.Func<Awaitable> whileDark = null)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                if (fader != null) await fader.FadeOutAsync(fadeColor, config.FadeDuration);
                if (whileDark != null) await whileDark();
                await _machine.ChangeStateAsync(next);
                if (fader != null) await fader.FadeInAsync(config.FadeDuration);
            }
            finally
            {
                _busy = false;
            }
        }

        private Awaitable GoHomeAsync()
        {
            IGameState home = config.Home == HomeState.MainMenu
                ? new MainMenuState(_context)
                : new HubState(_context);
            return TransitionAsync(home, config.DefaultFadeColor);
        }

        private async Awaitable EndRunAsync(GameState endState, float delay)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                _endContinue = false;
                await _machine.ChangeStateAsync(new RunEndState(_context, endState, delay, () => _endContinue));
            }
            finally
            {
                _busy = false;
            }
            Timing.GameTime.ResetAll();
            // Dying sends you back to the elevator (hub), not the main menu.
            if (endState == GameState.GameOver) await TransitionAsync(new HubState(_context), config.DefaultFadeColor);
            else await GoHomeAsync();
        }

        /// <summary>The cutscene player lives in UI (not referenced by Core), so it is reached through this interface.</summary>
        private async Awaitable PlayEscapeCutscene()
        {
            if (cutscenePlayer is ICutscenePlayer player && escapeCutscene != null) await player.PlayIfNew(escapeCutscene);
        }

        private void OnStateChanged(GameState state)
        {
            if (gameStateChanged != null) gameStateChanged.Raise(state);
        }

        // ---------- Helpers ----------

        private static void Subscribe(VoidEventChannelSO channel, System.Action handler)
        {
            if (channel != null) channel.Raised += handler;
        }

        private static void Unsubscribe(VoidEventChannelSO channel, System.Action handler)
        {
            if (channel != null) channel.Raised -= handler;
        }
    }
}
