using Elevator.Core.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elevator.Rooms
{
    /// <summary>
    /// End of the tutorial: stepping into the elevator returns to the hub (GameFlow answers the
    /// ReachedElevator request). Without GameFlow the tutorial simply restarts.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class TutorialExit : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO reachedElevator;

        private bool _done;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_done || other.isTrigger) return;
            Rigidbody2D body = other.attachedRigidbody;
            if (!(body != null ? body.CompareTag("Player") : other.CompareTag("Player"))) return;
            _done = true;
            // Other things (the floor clock) listen too, so check for GameFlow itself.
            bool flow = FindFirstObjectByType<Elevator.Core.GameFlow.GameFlowController>() != null;
            if (flow && reachedElevator != null) reachedElevator.Raise();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
