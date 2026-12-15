using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Recolours a doorway's glow sprites once the room is cleared and keeps them pulsing, so a way
    /// that only opens afterwards (the end boss room's door to the secret room) is easy to spot.
    /// </summary>
    public sealed class DoorGlowOnClear : MonoBehaviour
    {
        [SerializeField] private RoomController room;
        [SerializeField] private SpriteRenderer[] glows = new SpriteRenderer[0];
        [SerializeField] private Color clearedColor = new Color(0.85f, 0.35f, 1f, 1f);
        [SerializeField, Min(0.1f)] private float pulseSeconds = 0.8f;

        private void OnEnable()
        {
            if (room == null) return;
            room.Cleared += OnCleared;
            if (room.State == RoomState.Cleared) OnCleared(room);
        }

        private void OnDisable()
        {
            if (room != null) room.Cleared -= OnCleared;
        }

        private void OnCleared(RoomController _)
        {
            foreach (SpriteRenderer g in glows)
            {
                if (g == null) continue;
                g.DOKill();
                g.color = clearedColor;
                Color dim = new Color(clearedColor.r, clearedColor.g, clearedColor.b, 0.55f);
                DOTween.To(() => g.color, c => g.color = c, dim, pulseSeconds)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetTarget(g).SetLink(g.gameObject);
            }
        }
    }
}
