using Elevator.Combat;
using Elevator.Core.Events;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elevator.UI
{
    /// <summary>
    /// Moves the screen look with the fight, on the scene's global post-fx volume:
    /// a hurt player gets a burst of chromatic aberration, a lens punch and a darker red-edged
    /// vignette; big camera shakes (slams, boss hits) add a smaller burst; low health drains the
    /// colour and keeps the vignette closed in. At rest it still follows the play: the vignette's
    /// light pool drifts toward the player, a fast camera move (room to room) gets a short
    /// lens "whoosh", and a faint edge aberration stays on. Runs on unscaled time so hit stops
    /// do not freeze it.
    /// Works on a copy of the profile, so the shared asset is never touched.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public sealed class PostFxPulse : MonoBehaviour
    {
        [SerializeField] private HealthChangedChannelSO playerHealth;
        [SerializeField] private CameraShakeChannelSO cameraShake;

        [Header("Hurt")]
        [SerializeField, Range(0f, 1f)] private float hurtAberration = 0.85f;
        [SerializeField, Range(-1f, 1f)] private float hurtLens = -0.22f;
        [SerializeField, Range(0f, 1f)] private float hurtVignette = 0.18f;
        [SerializeField] private Color hurtVignetteColor = new Color(0.35f, 0.02f, 0.03f);
        [SerializeField, Min(0.05f)] private float hurtSeconds = 0.45f;

        [Header("Big shakes")]
        [Tooltip("Shakes at least this strong pulse the screen too.")]
        [SerializeField, Min(0f)] private float shakeThreshold = 0.28f;
        [SerializeField, Range(0f, 1f)] private float shakeAberration = 0.45f;
        [SerializeField, Range(-1f, 1f)] private float shakeLens = -0.12f;
        [SerializeField, Min(0.05f)] private float shakeSeconds = 0.3f;

        [Header("Normal camera")]
        [Tooltip("Faint lens fringe at the screen edges, always on (pulses add to it).")]
        [SerializeField, Range(0f, 1f)] private float restAberration = 0.08f;
        [Tooltip("How far the vignette's light pool leans toward the player (0 = screen centre, 1 = on the player).")]
        [SerializeField, Range(0f, 1f)] private float vignetteFollow = 0.3f;
        [Tooltip("Camera speed (world units/s) at which a move counts as a fast pan.")]
        [SerializeField, Min(1f)] private float panSpeed = 25f;
        [SerializeField, Range(0f, 1f)] private float panAberration = 0.35f;
        [SerializeField, Range(-1f, 1f)] private float panLens = -0.1f;

        [Header("Low health")]
        [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;
        [SerializeField, Range(-100f, 0f)] private float lowSaturation = -40f;
        [SerializeField, Range(0f, 1f)] private float lowVignette = 0.12f;

        private ChromaticAberration _aberration;
        private LensDistortion _lens;
        private Vignette _vignette;
        private ColorAdjustments _color;
        private float _baseVignette, _baseSaturation;
        private Color _baseVignetteColor;

        // Current pulse: strength 0..1 that decays over its own length.
        private float _pulse, _pulseSeconds = 0.3f, _pulseAberration, _pulseLens, _pulseVignette;
        private float _low, _lowTarget;
        private Transform _player;
        private Camera _cam;
        private Vector3 _lastCamPos;
        private float _pan;
        private Vector2 _center = new Vector2(0.5f, 0.5f);

        private void Awake()
        {
            Volume volume = GetComponent<Volume>();
            VolumeProfile profile = volume.profile; // instance copy
            _aberration = Ensure<ChromaticAberration>(profile);
            _lens = Ensure<LensDistortion>(profile);
            _vignette = Ensure<Vignette>(profile);
            _color = Ensure<ColorAdjustments>(profile);
            _aberration.intensity.Override(0f);
            _lens.intensity.Override(0f);
            _baseVignette = _vignette.intensity.value;
            _baseVignetteColor = _vignette.color.value;
            _baseSaturation = _color.saturation.value;
            _vignette.intensity.Override(_baseVignette);
            _vignette.center.Override(new Vector2(0.5f, 0.5f));
            _vignette.color.Override(_baseVignetteColor);
            _color.saturation.Override(_baseSaturation);
        }

        // The light pool leans toward the player; a fast pan (room change) swells a short whoosh.
        private void FollowCamera(float dt)
        {
            if (_cam == null)
            {
                _cam = Camera.main;
                if (_cam != null) _lastCamPos = _cam.transform.position;
            }
            if (_player == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _player = p.transform;
            }
            if (_cam == null || dt <= 0f) return;

            Vector3 camPos = _cam.transform.position;
            float speed = Vector2.Distance(camPos, _lastCamPos) / dt;
            _lastCamPos = camPos;
            // Teleports (scene start, respawn) are not pans.
            float target = speed > panSpeed * 8f ? 0f : Mathf.Clamp01((speed - panSpeed * 0.5f) / panSpeed);
            _pan = Mathf.MoveTowards(_pan, target, dt * (target > _pan ? 8f : 3f));

            Vector2 want = new Vector2(0.5f, 0.5f);
            if (_player != null)
            {
                Vector3 v = _cam.WorldToViewportPoint(_player.position);
                want = Vector2.Lerp(want, new Vector2(Mathf.Clamp01(v.x), Mathf.Clamp01(v.y)), vignetteFollow);
            }
            _center = Vector2.Lerp(_center, want, 1f - Mathf.Exp(-dt * 4f));
        }

        private static T Ensure<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T c)) c = profile.Add<T>(true);
            c.active = true;
            return c;
        }

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.Raised += OnHealth;
            if (cameraShake != null) cameraShake.Raised += OnShake;
            FeelEvents.RoomChanged += Settle;
        }

        // New room: no hurt / shake pulse or pan whoosh carries over the cut.
        private void Settle()
        {
            _pulse = 0f;
            _pan = 0f;
            if (_cam != null) _lastCamPos = _cam.transform.position;
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.Raised -= OnHealth;
            if (cameraShake != null) cameraShake.Raised -= OnShake;
            FeelEvents.RoomChanged -= Settle;
        }

        private void OnHealth(HealthChangedArgs args)
        {
            float frac = args.Max > 0f ? args.Current / args.Max : 1f;
            _lowTarget = args.Current > 0f && frac <= lowThreshold ? 1f - frac / lowThreshold * 0.5f : 0f;
            if (args.Delta >= 0f) return;
            float heavy = Mathf.Clamp01(-args.Delta / Mathf.Max(1f, args.Max * 0.12f)); // 12% of max = full punch
            Pulse(Mathf.Lerp(0.6f, 1f, heavy), hurtSeconds, hurtAberration, hurtLens, hurtVignette);
        }

        private void OnShake(CameraShakeRequest request)
        {
            if (request.Strength < shakeThreshold) return;
            float k = Mathf.Clamp01((request.Strength - shakeThreshold) / shakeThreshold + 0.5f);
            Pulse(k, shakeSeconds, shakeAberration, shakeLens, 0f);
        }

        // A stronger pulse replaces a weaker one; a weaker one never cuts a strong one short.
        private void Pulse(float strength, float seconds, float aberration, float lens, float vignette)
        {
            if (strength < _pulse) return;
            _pulse = strength;
            _pulseSeconds = seconds;
            _pulseAberration = aberration;
            _pulseLens = lens;
            _pulseVignette = vignette;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _pulse = Mathf.Max(0f, _pulse - dt / _pulseSeconds);
            FollowCamera(dt);
            _low = Mathf.MoveTowards(_low, _lowTarget, dt * 1.5f);
            float p = _pulse * _pulse; // quick hit, soft tail

            _aberration.intensity.value = Mathf.Min(1f, restAberration + _pulseAberration * p + panAberration * _pan);
            _lens.intensity.value = Mathf.Clamp(_pulseLens * p + panLens * _pan, -1f, 1f);
            _vignette.center.value = _center;
            // Low health breathes the vignette in and out a little.
            float breathe = _low > 0f ? (Mathf.Sin(Time.unscaledTime * 6.5f) * 0.5f + 0.5f) * 0.05f * _low : 0f;
            _vignette.intensity.value = _baseVignette + _pulseVignette * p + (lowVignette + breathe) * _low;
            _vignette.color.value = Color.Lerp(_baseVignetteColor, hurtVignetteColor, Mathf.Max(_pulseVignette > 0f ? p : 0f, _low));
            _color.saturation.value = Mathf.Lerp(_baseSaturation, lowSaturation, _low);
        }
    }
}
