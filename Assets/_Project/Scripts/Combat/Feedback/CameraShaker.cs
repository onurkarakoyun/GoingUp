using System.Collections.Generic;
using Elevator.Core.Events;
using Elevator.Core.Settings;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Put on the camera (child of a follow rig). Shakes local position only,
    /// so it never fights the follow script.
    /// Requests stack instead of replacing each other: a bullet hit can no longer cut a boss slam
    /// short. The strongest active shake leads, the others add a little on top, each one fades
    /// out quadratically (soft tail) and the motion comes from Perlin noise, not per-frame random.
    /// Scaled by the Screen Shake option.
    /// </summary>
    public sealed class CameraShaker : MonoBehaviour
    {
        [SerializeField] private CameraShakeChannelSO channel;
        [Tooltip("Noise speed (cycles per second). Higher = buzzier.")]
        [SerializeField, Min(1f)] private float frequency = 22f;
        [Tooltip("How much the weaker overlapping shakes add on top of the strongest one.")]
        [SerializeField, Range(0f, 1f)] private float stacking = 0.3f;
        [Tooltip("Hard cap on the offset (world units) however many shakes stack.")]
        [SerializeField, Min(0f)] private float maxOffset = 0.6f;
        [Tooltip("Number of back-and-forth swings a directional kick makes before it settles.")]
        [SerializeField, Min(0.5f)] private float kickSwings = 1.5f;

        private struct Active
        {
            public float Start;
            public float Duration;
            public float Strength;
            public Vector2 Kick;
        }

        private readonly List<Active> _active = new List<Active>();
        private Vector3 _restLocalPosition;
        private float _seed;
        private float _scale = 1f;

        private void Awake()
        {
            _restLocalPosition = transform.localPosition;
            _seed = Random.value * 100f;
        }

        private void OnEnable()
        {
            if (channel != null) channel.Raised += Shake;
            FeelEvents.RoomChanged += Settle;
            GameSettings.Changed += ReadSettings;
            ReadSettings();
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= Shake;
            FeelEvents.RoomChanged -= Settle;
            GameSettings.Changed -= ReadSettings;
            _active.Clear();
            transform.localPosition = _restLocalPosition;
        }

        private void ReadSettings() => _scale = GameSettings.ScreenShake;

        private void Settle()
        {
            _active.Clear();
            transform.localPosition = _restLocalPosition;
        }

        public void Shake(CameraShakeRequest request)
        {
            if (_scale <= 0f) return;
            _active.Add(new Active
            {
                Start = Time.time,
                Duration = Mathf.Max(request.Kick.sqrMagnitude > 0.0001f ? 0.08f : 0.02f, request.Duration),
                Strength = request.Strength,
                Kick = request.Kick
            });
        }

        // Scaled time on purpose: hit-stop freezes the shake with the rest of the frame.
        private void LateUpdate()
        {
            if (_active.Count == 0) return;

            float now = Time.time;
            float strongest = 0f, total = 0f;
            Vector2 kick = Vector2.zero;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Active a = _active[i];
                float k = (now - a.Start) / a.Duration;
                if (k >= 1f)
                {
                    _active.RemoveAt(i);
                    continue;
                }
                float fade = (1f - k) * (1f - k);
                if (a.Kick.sqrMagnitude > 0.0001f)
                {
                    // Snap toward the kick, then a damped swing back through rest.
                    kick += a.Kick * (fade * Mathf.Cos(k * kickSwings * Mathf.PI * 2f));
                    continue;
                }
                float s = a.Strength * fade;
                strongest = Mathf.Max(strongest, s);
                total += s;
            }

            if (_active.Count == 0)
            {
                transform.localPosition = _restLocalPosition;
                return;
            }

            float amplitude = strongest + (total - strongest) * stacking;
            float t = now * frequency;
            // Perlin rarely leaves 0.2..0.8, so stretch it to roughly ±1 (matches the old DOShake reach).
            Vector2 noise = new Vector2(
                (Mathf.PerlinNoise(_seed, t) - 0.5f) * 3f,
                (Mathf.PerlinNoise(_seed + 37.1f, t) - 0.5f) * 3f);
            Vector2 offset = Vector2.ClampMagnitude((noise * amplitude + kick) * _scale, maxOffset);
            transform.localPosition = _restLocalPosition + (Vector3)offset;
        }
    }
}
