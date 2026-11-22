using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>Floor plate: stepping on it starts the cup game.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class PuzzleStartTile : MonoBehaviour
    {
        [SerializeField] private CupGamePuzzle puzzle;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.isTrigger || puzzle == null) return;
            Rigidbody2D body = other.attachedRigidbody;
            bool player = body != null ? body.CompareTag("Player") : other.CompareTag("Player");
            if (player) puzzle.OnTileStepped();
        }
    }
}
