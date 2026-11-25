using System;
using DG.Tweening;
using Elevator.Core.Utils;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// The cabin mirror reflects the elevator's own doors. On a floor pick the ride plays in the
    /// reflection (dial needle climbs, shaft lights sweep past), the doors open onto a room of
    /// that floor (its preview picture, in the floor's light), and the camera dives through.
    /// All reflection layers sit behind a SpriteMask shaped like the glass.
    /// </summary>
    public sealed class MirrorPortal : MonoBehaviour
    {
        [Header("Reflection Layers (masked)")]
        [SerializeField] private Transform doorLeft;
        [SerializeField] private Transform doorRight;
        [SerializeField] private SpriteRenderer doorwayGlow;
        [Tooltip("The floor's room, behind the doors (sized to the doorway).")]
        [SerializeField] private SpriteRenderer floorView;
        [SerializeField] private Vector2 floorViewSize = new Vector2(1f, 1.6f);
        [SerializeField] private Transform needle;
        [SerializeField] private SpriteRenderer[] streaks = new SpriteRenderer[0];
        [SerializeField] private SpriteRenderer haze;

        [Header("Ride")]
        [SerializeField, Min(0.2f)] private float rideDuration = 2.2f;
        [Tooltip("Dial angle (degrees, 90 = straight up) for floors 1..N; anything else points at the lobby angle.")]
        [SerializeField] private float[] floorAngles = { 150f, 120f, 90f, 60f, 30f };
        [SerializeField] private float lobbyAngle = 172f;
        [Tooltip("Streaks travel from +span to -span (reflection-local Y).")]
        [SerializeField, Min(0.1f)] private float streakSpan = 1.4f;
        [SerializeField, Min(0.05f)] private float streakSeconds = 0.5f;
        [SerializeField, Range(0f, 1f)] private float hazeAlpha = 0.1f;

        [Header("Doors")]
        [SerializeField, Min(0.05f)] private float doorOpenDuration = 0.8f;
        [SerializeField] private float doorOpenDistance = 0.6f;

        [Header("Dive")]
        [SerializeField] private Transform focusPoint;
        [SerializeField] private float diveOrthoSize = 1.2f;
        [SerializeField] private float diveDuration = 1.1f;

        private Vector3 _doorLeftRest;
        private Vector3 _doorRightRest;
        private Sequence _sequence;

        public float RideDuration => rideDuration;

        /// <summary>Raised when the cabin arrives, right before the doors open (ding).</summary>
        public event Action Arrived;

        private void Awake()
        {
            if (doorLeft != null) _doorLeftRest = doorLeft.localPosition;
            if (doorRight != null) _doorRightRest = doorRight.localPosition;
            ResetReflection();
        }

        public void ResetReflection()
        {
            _sequence?.Kill();
            if (doorLeft != null) doorLeft.localPosition = _doorLeftRest;
            if (doorRight != null) doorRight.localPosition = _doorRightRest;
            if (needle != null) needle.localRotation = Quaternion.Euler(0f, 0f, lobbyAngle - 90f);
            SetAlpha(doorwayGlow, 0f);
            SetAlpha(floorView, 0f);
            SetAlpha(haze, hazeAlpha);
            foreach (SpriteRenderer s in streaks) SetAlpha(s, 0f);
        }

        /// <summary>Ride, doors, dive. Completes when the camera is through the doorway.</summary>
        public Awaitable PlayAsync(ElevatorFloorSO floor, Camera cam)
        {
            ResetReflection();
            if (doorwayGlow != null) doorwayGlow.color = WithAlpha(Color.Lerp(floor.MirrorTint, Color.white, 0.35f), 0f);
            bool preview = floorView != null && floor.Preview != null;
            if (floorView != null)
            {
                floorView.sprite = floor.Preview;
                floorView.enabled = preview;
                if (preview)
                {
                    Vector2 s = floor.Preview.bounds.size;
                    floorView.transform.localScale = new Vector3(floorViewSize.x / s.x, floorViewSize.y / s.y, 1f);
                }
            }

            _sequence = DOTween.Sequence().SetLink(gameObject);

            // 1. Ride: the dial climbs to the floor while shaft lights sweep down past the cabin.
            int index = floor.FloorNumber - 1;
            float angle = index >= 0 && index < floorAngles.Length ? floorAngles[index] : lobbyAngle;
            if (needle != null)
            {
                _sequence.Append(needle.DOLocalRotate(new Vector3(0f, 0f, angle - 90f), rideDuration).SetEase(Ease.InOutSine));
            }
            else
            {
                _sequence.AppendInterval(rideDuration);
            }
            int sweeps = Mathf.Max(1, Mathf.FloorToInt(rideDuration / streakSeconds) - 1);
            for (int i = 0; i < streaks.Length; i++)
            {
                SpriteRenderer s = streaks[i];
                if (s == null) continue;
                float t = 0f;
                Tween sweep = DOTween.To(() => t, v =>
                    {
                        t = v;
                        Vector3 p = s.transform.localPosition;
                        p.y = Mathf.Lerp(streakSpan, -streakSpan, v);
                        s.transform.localPosition = p;
                        SetAlpha(s, Mathf.Sin(v * Mathf.PI) * 0.2f);
                    }, 1f, streakSeconds)
                    .SetEase(Ease.Linear)
                    .SetLoops(Mathf.Max(1, sweeps - i), LoopType.Restart);
                _sequence.Insert(0.15f + i * streakSeconds * 0.37f, sweep);
            }

            // 2. Arrival: a short settle, then the doors part onto the floor's light.
            _sequence.AppendCallback(() => Arrived?.Invoke());
            _sequence.AppendInterval(0.25f);
            if (doorLeft != null) _sequence.Append(doorLeft.DOLocalMoveX(_doorLeftRest.x - doorOpenDistance, doorOpenDuration).SetEase(Ease.InOutQuad));
            if (doorRight != null) _sequence.Join(doorRight.DOLocalMoveX(_doorRightRest.x + doorOpenDistance, doorOpenDuration).SetEase(Ease.InOutQuad));
            _sequence.Join(FadeTo(doorwayGlow, preview ? 0.22f : 0.5f, doorOpenDuration)); // a softer light over the room
            if (preview) _sequence.Join(FadeTo(floorView, 1f, doorOpenDuration * 0.6f));
            _sequence.Join(FadeTo(haze, 0f, doorOpenDuration));

            // 3. Camera dives through the doorway.
            if (cam != null && focusPoint != null)
            {
                Vector3 target = new Vector3(focusPoint.position.x, focusPoint.position.y, cam.transform.position.z);
                _sequence.Append(cam.transform.DOMove(target, diveDuration).SetEase(Ease.InCubic));
                _sequence.Join(cam.DOOrthoSize(diveOrthoSize, diveDuration).SetEase(Ease.InCubic));
            }

            return _sequence.AwaitCompletion();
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
