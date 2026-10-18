using System;
using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Escape phase of a floor: starts when the progression item is taken. A countdown runs,
    /// the siren plays, every door opens and whichever room the player is in gets infested.
    /// Reaching the elevator ends the floor; running out of time kills the player.
    /// Works with GameFlow (GameState.Escape) and also standalone when the floor is played
    /// directly in the editor.
    /// </summary>
    public sealed class EscapeController : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float durationSeconds = 120f;
        [SerializeField] private VoidEventChannelSO escapeTriggered;
        [SerializeField] private GameStateChannelSO gameStateChanged;
        [SerializeField] private RoomEnteredChannelSO roomEntered;
        [Tooltip("Seconds left, raised every frame while escaping (HUD timer). -1 when finished.")]
        [SerializeField] private FloatEventChannelSO timeLeftChannel;
        [SerializeField] private SoundChannelSO ambienceChannel;
        [SerializeField] private Health player;
        [SerializeField] private List<RoomController> rooms = new List<RoomController>();

        [Header("Atmosphere")]
        [Tooltip("Enabled while escaping (falling dust under the camera).")]
        [SerializeField] private GameObject escapeVfx;
        [Tooltip("Below this many seconds the siren switches to the fast klaxon.")]
        [SerializeField, Min(0f)] private float urgentSeconds = 20f;
        [SerializeField] private CameraShakeChannelSO cameraShake;
        [SerializeField] private CameraShakeRequest rumble = new CameraShakeRequest(0.35f, 0.12f);
        [SerializeField] private Vector2 rumbleInterval = new Vector2(3f, 6f);

        private bool _running;
        private bool _finished;
        private float _endsAt;
        private RoomController _infested;
        private bool _urgent;
        private float _nextRumble;

        public bool IsRunning => _running;
        public float TimeLeft => _running ? Mathf.Max(0f, _endsAt - Time.time) : 0f;
        public event Action Started;

        private void OnEnable()
        {
            if (escapeTriggered != null) escapeTriggered.Raised += OnTriggered;
            if (gameStateChanged != null) gameStateChanged.Raised += OnGameState;
            if (roomEntered != null) roomEntered.Raised += OnRoomEntered;
        }

        private void OnDisable()
        {
            if (escapeTriggered != null) escapeTriggered.Raised -= OnTriggered;
            if (gameStateChanged != null) gameStateChanged.Raised -= OnGameState;
            if (roomEntered != null) roomEntered.Raised -= OnRoomEntered;
        }

        private void OnGameState(GameState state)
        {
            if (state == GameState.Escape) Begin();
        }

        // Standalone (no GameFlow listening for the trigger): start right away.
        private void OnTriggered()
        {
            if (gameStateChanged == null || !gameStateChanged.HasListeners) Begin();
            else Invoke(nameof(BeginIfFlowIgnored), 0.25f);
        }

        private void BeginIfFlowIgnored()
        {
            if (!_running) Begin();
        }

        public void Begin()
        {
            if (_running || _finished) return;
            _running = true;
            _endsAt = Time.time + durationSeconds;

            foreach (RoomController room in rooms) if (room != null) room.EnterEscapeMode();
            if (ambienceChannel != null) ambienceChannel.Raise(SoundId.EscapeSiren);
            if (escapeVfx != null) escapeVfx.SetActive(true);
            _urgent = false;
            _nextRumble = Time.time + 1f;
            Started?.Invoke();

            // Infest the room the player is standing in right now.
            if (player != null) InfestAt(player.transform.position);
        }

        private void Update()
        {
            if (!_running) return;
            float left = TimeLeft;
            if (timeLeftChannel != null) timeLeftChannel.Raise(left);

            if (!_urgent && left <= urgentSeconds)
            {
                _urgent = true;
                if (ambienceChannel != null) ambienceChannel.Raise(SoundId.EscapeSirenUrgent);
            }
            if (cameraShake != null && Time.time >= _nextRumble)
            {
                cameraShake.Raise(rumble);
                float k = _urgent ? 0.5f : 1f;
                _nextRumble = Time.time + UnityEngine.Random.Range(rumbleInterval.x, rumbleInterval.y) * k;
            }
            if (left > 0f) return;

            if (player != null) player.Kill(); // before Finish: the run summary still sees 0s left
            Finish(success: false);
        }

        public void Finish(bool success)
        {
            if (!_running) return;
            _running = false;
            _finished = true;
            if (_infested != null) _infested.SetInfested(false);
            if (escapeVfx != null) escapeVfx.SetActive(false);
            if (ambienceChannel != null) ambienceChannel.Raise(SoundId.None);
            if (timeLeftChannel != null) timeLeftChannel.Raise(-1f);
        }

        private void OnRoomEntered(RoomInfo info)
        {
            if (!_running) return;
            foreach (RoomController room in rooms)
            {
                if (room != null && room.RoomId == info.Id)
                {
                    SetInfested(room);
                    return;
                }
            }
        }

        private void InfestAt(Vector2 position)
        {
            foreach (RoomController room in rooms)
            {
                if (room != null && room.Bounds.Contains(position))
                {
                    SetInfested(room);
                    return;
                }
            }
        }

        private void SetInfested(RoomController room)
        {
            if (room == _infested) return;
            if (_infested != null) _infested.SetInfested(false);
            _infested = room;
            if (_infested != null && _infested.CanBeInfested) _infested.SetInfested(true);
        }
    }
}
