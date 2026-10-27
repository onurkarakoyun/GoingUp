using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Elevator.Rooms
{
    /// <summary>A tired ceiling lamp: steady most of the time, with the odd stutter or brown-out.</summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class LightFlicker : MonoBehaviour
    {
        [SerializeField] private Vector2 calmSeconds = new Vector2(3f, 9f);
        [SerializeField, Range(0f, 1f)] private float dipTo = 0.25f;
        [SerializeField, Range(0f, 0.2f)] private float hum = 0.04f;

        private Light2D _light;
        private float _base;
        private float _nextBurst;
        private float _burstEnds;
        private float _seed;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _base = _light.intensity;
            _seed = Random.value * 100f;
            _nextBurst = Time.time + Random.Range(calmSeconds.x, calmSeconds.y);
        }

        private void Update()
        {
            float t = Time.time;
            float k = 1f - hum + hum * Mathf.PerlinNoise(_seed, t * 3f) * 2f; // faint mains hum
            if (t >= _nextBurst)
            {
                _burstEnds = t + Random.Range(0.15f, 0.6f);
                _nextBurst = t + Random.Range(calmSeconds.x, calmSeconds.y);
            }
            if (t < _burstEnds) k *= Mathf.PerlinNoise(_seed + 7f, t * 28f) > 0.45f ? 1f : dipTo;
            _light.intensity = _base * k;
        }
    }
}
