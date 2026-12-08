using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Localization;
using TMPro;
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
        [Tooltip("The way stays shut until all of these rooms are cleared (the end boss door).")]
        [SerializeField] private RoomController[] requiredCleared = new RoomController[0];
        [SerializeField] private string lockedKey = "room.boss.locked";
        [SerializeField] private string lockedFallback = "Clear every room first";

        private float _nextNotice;

        private bool Open
        {
            get
            {
                foreach (RoomController r in requiredCleared)
                    if (r != null && r.State != RoomState.Cleared) return false;
                return true;
            }
        }

        private void Awake() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (arrival == null || other.isTrigger) return;
            Rigidbody2D body = other.attachedRigidbody;
            GameObject player = body != null ? body.gameObject : other.gameObject;
            if (!player.CompareTag("Player")) return;
            if (!Open)
            {
                // Pushed back from the door with a short notice.
                var room = GetComponentInParent<RoomController>();
                Vector2 inward = room != null ? ((Vector2)room.transform.position - (Vector2)transform.position).normalized : Vector2.zero;
                if (body != null) { body.position += inward * 1.2f; body.linearVelocity = Vector2.zero; }
                Notice();
                return;
            }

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
                Elevator.Core.Timing.GameTime.ClearEffects();
                Elevator.Core.Events.FeelEvents.RaiseRoomChanged();
            });
        }

        private void Notice()
        {
            if (Time.time < _nextNotice) return;
            _nextNotice = Time.time + 1.2f;
            var go = new GameObject("LockedNotice");
            go.transform.position = transform.position + Vector3.up * 1.2f;
            var t = go.AddComponent<TextMeshPro>();
            t.text = Loc.Get(lockedKey, lockedFallback);
            t.fontSize = 5f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(1f, 0.85f, 0.55f);
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(30, 8, 12, 255);
            t.rectTransform.sizeDelta = new Vector2(10f, 2f);
            t.sortingOrder = 400;
            go.transform.DOMoveY(go.transform.position.y + 0.8f, 1.6f).SetLink(go);
            DOTween.To(() => t.alpha, a => t.alpha = a, 0f, 1.6f).SetEase(Ease.InQuad).SetLink(go)
                .OnComplete(() => Object.Destroy(go));
        }

        private void OnDrawGizmos()
        {
            if (arrival == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, arrival.position);
        }
    }
}
