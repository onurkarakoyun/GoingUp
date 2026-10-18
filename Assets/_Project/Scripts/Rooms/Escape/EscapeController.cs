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

        private bool _running;
        private bool _finished;
        private float _endsAt;
        private RoomController _infested;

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
            Started?.Invoke();

            // Infest the room the player is standing in right now.
            if (player != null) InfestAt(player.transform.position);
        }

        private void Update()
        {
            if (!_running) return;
            float left = TimeLeft;
            if (timeLeftChannel != null) timeLeftChannel.Raise(left);
            if (left > 0f) return;

            Finish(success: false);
            if (player != null) player.Kill();
        }

        public void Finish(bool success)
        {
            if (!_running) return;
            _running = false;
            _finished = true;
            if (_infested != null) _infested.SetInfested(false);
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
