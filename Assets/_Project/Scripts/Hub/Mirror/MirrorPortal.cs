using DG.Tweening;
using Elevator.Core.Utils;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// The cabin mirror. On selection it takes on the floor's palette, a doorway opens
    /// in the reflection, and the camera dives into it.
    /// All mirror content sits behind a SpriteMask shaped like the glass.
    /// </summary>
    public sealed class MirrorPortal : MonoBehaviour
    {
        [Header("Reflection Layers (masked)")]
        [SerializeField] private SpriteRenderer fog;
        [SerializeField] private SpriteRenderer tint;
        [SerializeField] private SpriteRenderer doorFrame;
        [SerializeField] private Transform doorLeft;
        [SerializeField] private Transform doorRight;
        [SerializeField] private SpriteRenderer doorwayLight;

        [Header("Dive")]
        [SerializeField] private Transform focusPoint;
        [SerializeField] private float diveOrthoSize = 1.2f;
        [SerializeField] private float diveDuration = 1.2f;

        [Header("Timing")]
        [SerializeField] private float revealDuration = 0.5f;
        [SerializeField] private float doorOpenDuration = 0.7f;
        [SerializeField] private float doorOpenDistance = 0.6f;

        private Vector3 _doorLeftRest;
        private Vector3 _doorRightRest;
        private Sequence _sequence;

        private void Awake()
        {
            if (doorLeft != null) _doorLeftRest = doorLeft.localPosition;
            if (doorRight != null) _doorRightRest = doorRight.localPosition;
            ResetReflection();
        }

        public void ResetReflection()
        {
            _sequence?.Kill();
            SetAlpha(fog, 0f);
            SetAlpha(tint, 0f);
            SetAlpha(doorFrame, 0f);
            SetAlpha(doorwayLight, 0f);
            SetDoorsAlpha(0f);
            if (doorLeft != null) doorLeft.localPosition = _doorLeftRest;
            if (doorRight != null) doorRight.localPosition = _doorRightRest;
        }

        /// <summary>Plays reveal, door opening and camera dive. Completes when the camera is in the mirror.</summary>
        public Awaitable PlayAsync(ElevatorFloorSO floor, Camera cam)
        {
            ResetReflection();
            if (doorFrame != null && floor.MirrorDoorFrame != null) doorFrame.sprite = floor.MirrorDoorFrame;
            if (fog != null) fog.color = WithAlpha(floor.MirrorFog, 0f);
            if (tint != null) tint.color = WithAlpha(floor.MirrorTint, 0f);
            if (doorwayLight != null) doorwayLight.color = WithAlpha(Color.Lerp(floor.MirrorTint, Color.white, 0.6f), 0f);

            _sequence = DOTween.Sequence().SetLink(gameObject);

            // 1. Reflection takes the floor's palette.
            _sequence.Append(FadeTo(fog, 0.95f, revealDuration));
            _sequence.Join(FadeTo(tint, 0.45f, revealDuration));
            _sequence.Join(FadeTo(doorFrame, 1f, revealDuration));
            _sequence.Join(FadeDoors(1f, revealDuration));

            // 2. Doorway opens inside the reflection.
            if (doorLeft != null) _sequence.Append(doorLeft.DOLocalMoveX(_doorLeftRest.x - doorOpenDistance, doorOpenDuration).SetEase(Ease.InOutQuad));
            if (doorRight != null) _sequence.Join(doorRight.DOLocalMoveX(_doorRightRest.x + doorOpenDistance, doorOpenDuration).SetEase(Ease.InOutQuad));
            _sequence.Join(FadeTo(doorwayLight, 1f, doorOpenDuration));

            // 3. Camera dives into the mirror.
            if (cam != null && focusPoint != null)
            {
                Vector3 target = new Vector3(focusPoint.position.x, focusPoint.position.y, cam.transform.position.z);
                _sequence.Append(cam.transform.DOMove(target, diveDuration).SetEase(Ease.InCubic));
                _sequence.Join(cam.DOOrthoSize(diveOrthoSize, diveDuration).SetEase(Ease.InCubic));
            }

            return _sequence.AwaitCompletion();
        }

        private Tween FadeDoors(float alpha, float duration)
        {
            Sequence s = DOTween.Sequence();
            if (doorLeft != null && doorLeft.TryGetComponent(out SpriteRenderer l)) s.Join(FadeTo(l, alpha, duration));
            if (doorRight != null && doorRight.TryGetComponent(out SpriteRenderer r)) s.Join(FadeTo(r, alpha, duration));
            return s;
        }

        private void SetDoorsAlpha(float alpha)
        {
            if (doorLeft != null && doorLeft.TryGetComponent(out SpriteRenderer l)) SetAlpha(l, alpha);
            if (doorRight != null && doorRight.TryGetComponent(out SpriteRenderer r)) SetAlpha(r, alpha);
        }

        private static Tween FadeTo(SpriteRenderer sr, float alpha, float duration)
        {
            if (sr == null) return DOVirtual.DelayedCall(duration, () => { });
            return DOTween.To(() => sr.color.a, a => SetAlpha(sr, a), alpha, duration);
        }

        private static void SetAlpha(SpriteRenderer sr, float alpha)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
