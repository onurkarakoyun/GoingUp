using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Timing
{
    /// <summary>
    /// Single owner of Time.timeScale. Pause is reference-counted by owner (pause menu,
    /// reward modal…); hit-stop and slow motion are short effects that never override a pause.
    /// A hidden runner restores the scale in unscaled time. Use this instead of writing
    /// Time.timeScale directly.
    /// </summary>
    public static class GameTime
    {
        private const float HitStopScale = 0.02f;

        private static readonly HashSet<object> Pausers = new HashSet<object>();
        private static float _hitStopUntil;
        private static float _slowUntil;
        private static float _slowScale = 1f;
        private static Runner _runner;
        private static bool _effectPending; // an effect changed the scale and still needs restoring

        public static bool IsPaused => Pausers.Count > 0;
        public static event Action<bool> PausedChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Pausers.Clear();
            _hitStopUntil = _slowUntil = 0f;
            _slowScale = 1f;
            _runner = null;
            _effectPending = false;
            PausedChanged = null;
        }

        public static void Pause(object owner)
        {
            if (owner == null || !Pausers.Add(owner)) return;
            Apply();
            if (Pausers.Count == 1) PausedChanged?.Invoke(true);
        }

        public static void Resume(object owner)
        {
            if (owner == null || !Pausers.Remove(owner)) return;
            Apply();
            if (Pausers.Count == 0) PausedChanged?.Invoke(false);
        }

        /// <summary>Clears every pause and effect (scene change, back to menu).</summary>
        public static void ResetAll()
        {
            bool wasPaused = IsPaused;
            Pausers.Clear();
            _hitStopUntil = _slowUntil = 0f;
            UnityEngine.Time.timeScale = 1f;
            if (wasPaused) PausedChanged?.Invoke(false);
        }

        /// <summary>Ends hit stop and slow motion now (pauses stay).</summary>
        public static void ClearEffects()
        {
            _hitStopUntil = _slowUntil = 0f;
            Apply();
        }

        /// <summary>Near-freeze for a few frames on a heavy hit. Overlapping calls extend it.</summary>
        public static void HitStop(float seconds)
        {
            if (seconds <= 0f) return;
            _hitStopUntil = Mathf.Max(_hitStopUntil, UnityEngine.Time.unscaledTime + seconds);
            _effectPending = true;
            EnsureRunner();
            Apply();
        }

        /// <summary>Slow motion (scale 0..1) for real-time seconds.</summary>
        public static void SlowMotion(float scale, float seconds)
        {
            if (seconds <= 0f) return;
            _slowScale = Mathf.Clamp(scale, 0.05f, 1f);
            _slowUntil = Mathf.Max(_slowUntil, UnityEngine.Time.unscaledTime + seconds);
            _effectPending = true;
            EnsureRunner();
            Apply();
        }

        private static float Target()
        {
            if (IsPaused) return 0f;
            float now = UnityEngine.Time.unscaledTime;
            if (now < _hitStopUntil) return HitStopScale;
            if (now < _slowUntil) return _slowScale;
            return 1f;
        }

        private static void Apply() => UnityEngine.Time.timeScale = Target();

        private static bool EffectsRunning
        {
            get
            {
                float now = UnityEngine.Time.unscaledTime;
                return now < _hitStopUntil || now < _slowUntil;
            }
        }

        private static void EnsureRunner()
        {
            if (_runner != null) return;
            var go = new GameObject("[GameTime]") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();
        }

        private sealed class Runner : MonoBehaviour
        {
            private void Update()
            {
                if (!_effectPending) return;
                Apply();
                if (!EffectsRunning) _effectPending = false; // restored; stop touching timeScale
            }
        }
    }
}
