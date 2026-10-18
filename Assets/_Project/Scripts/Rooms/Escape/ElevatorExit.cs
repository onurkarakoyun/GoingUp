using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>Trigger inside the elevator cabin: during the escape, stepping in ends the floor.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ElevatorExit : MonoBehaviour
    {
        [SerializeField] private GameStateChannelSO gameStateChanged;
        [SerializeField] private VoidEventChannelSO reachedElevator;
        [SerializeField] private EscapeController escape;

        private bool _armed;
        private bool _done;

        private void OnEnable()
        {
            if (gameStateChanged != null) gameStateChanged.Raised += OnState;
            if (escape != null) escape.Started += Arm;
        }

        private void OnDisable()
        {
            if (gameStateChanged != null) gameStateChanged.Raised -= OnState;
            if (escape != null) escape.Started -= Arm;
        }

        private void OnState(GameState state)
        {
            if (state == GameState.Escape) Arm();
        }

        private void Arm() => _armed = true;

        private void OnTriggerEnter2D(Collider2D other) => TryExit(other);
        private void OnTriggerStay2D(Collider2D other) => TryExit(other);

        private void TryExit(Collider2D other)
        {
            if (!_armed || _done || other.isTrigger) return;
            Rigidbody2D body = other.attachedRigidbody;
            if (!(body != null ? body.CompareTag("Player") : other.CompareTag("Player"))) return;

            _done = true;
            if (escape != null) escape.Finish(success: true);
            if (reachedElevator != null) reachedElevator.Raise();
        }
    }
}
