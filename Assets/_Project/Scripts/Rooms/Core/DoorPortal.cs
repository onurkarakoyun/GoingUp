using Elevator.Combat;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Trigger just past a doorway. Rooms are laid out apart (so a neighbour never shows on
    /// screen); walking out through the door cuts to the paired doorway of the next room.
    /// The door's own blocker keeps the player out while the room is locked.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class DoorPortal : MonoBehaviour
    {
        [Tooltip("Where the player appears: just inside the paired doorway of the other room.")]
        [SerializeField] private Transform arrival;
        [Tooltip("Player is frozen this long (real time) so the move can't carry them straight back out.")]
        [SerializeField] private float freezeSeconds = 0.3f;

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (arrival == null || other.isTrigger) return;
            Rigidbody2D body = other.attachedRigidbody;
            GameObject player = body != null ? body.gameObject : other.gameObject;
            if (!player.CompareTag("Player")) return;

            if (player.TryGetComponent(out IStunnable stun)) stun.Stun(freezeSeconds + RoomTransition.FadeOut);
            Vector3 to = arrival.position;
            RoomTransition.Play(() =>
            {
                if (body != null)
                {
                    body.position = to;
                    body.linearVelocity = Vector2.zero;
                }
                player.transform.position = new Vector3(to.x, to.y, player.transform.position.z);
                Physics2D.SyncTransforms();
            });
        }

        private void OnDrawGizmos()
        {
            if (arrival == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, arrival.position);
        }
    }
}
