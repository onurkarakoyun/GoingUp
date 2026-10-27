using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// "Room cleared" moment for rooms that locked the player in: an unlock chime and a ring of
    /// light that sweeps out from the room centre. Rooms that clear instantly stay silent.
    /// </summary>
    [RequireComponent(typeof(RoomController))]
    public sealed class RoomClearFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private SoundCue clearSound;
        [SerializeField] private Color ringColor = new Color(1f, 0.85f, 0.5f, 0.55f);
        [SerializeField, Min(0.1f)] private float maxScale = 26f;
        [SerializeField, Min(0.05f)] private float duration = 0.7f;
        [Tooltip("Health given back when a room that locked the player in is cleared.")]
        [SerializeField, Min(0f)] private float healOnClear = 12f;

        private RoomController _room;
        private bool _locked;

        private void Awake()
        {
            _room = GetComponent<RoomController>();
            if (ring != null) ring.enabled = false;
        }

        private void OnEnable()
        {
            _room.Activated += OnActivated;
            _room.Cleared += OnCleared;
        }

        private void OnDisable()
        {
            _room.Activated -= OnActivated;
            _room.Cleared -= OnCleared;
        }

        private void OnActivated(RoomController room)
        {
            _locked = room.State == RoomState.Active; // instant-clear rooms are already Cleared here
        }

        private void OnCleared(RoomController room)
        {
            if (!_locked) return;
            _locked = false;
            clearSound.Play();
            // The last enemy drops in slow motion, then the HUD stamps the room.
            Elevator.Core.Timing.GameTime.SlowMotion(0.3f, 0.45f);
            Elevator.Core.Events.FeelEvents.RaiseRoomCleared(room.Bounds.center);
            if (healOnClear > 0f)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null && player.TryGetComponent(out Health health)) health.Heal(healOnClear);
            }
            if (ring == null) return;

            ring.enabled = true;
            ring.transform.localScale = Vector3.one * 0.5f;
            ring.color = ringColor;
            ring.transform.DOKill();
            ring.transform.DOScale(maxScale, duration).SetEase(Ease.OutCubic).SetLink(gameObject);
            DOTween.To(() => ring.color, c => ring.color = c, new Color(ringColor.r, ringColor.g, ringColor.b, 0f), duration)
                .SetEase(Ease.InQuad).SetTarget(ring).SetLink(gameObject)
                .OnComplete(() => ring.enabled = false);
        }
    }
}
