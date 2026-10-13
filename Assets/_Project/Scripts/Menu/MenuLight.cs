using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Elevator.Menu
{
    /// <summary>A sprite plus its 2D light, so both can flicker and die together.</summary>
    public sealed class MenuLight : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer glowSprite;
        [SerializeField] private Light2D light2D;
        [SerializeField] private float idleFlickerAmount = 0.08f;
        [SerializeField] private float idleFlickerSpeed = 7f;

        private Color _spriteColor;
        private float _intensity;
        private bool _dead;
        private float _seed;

        private void Awake()
        {
            if (glowSprite != null) _spriteColor = glowSprite.color;
            if (light2D != null) _intensity = light2D.intensity;
            _seed = Random.value * 100f;
        }

        private void Update()
        {
            if (_dead || light2D == null || idleFlickerAmount <= 0f) return;
            float n = Mathf.PerlinNoise(_seed, Time.unscaledTime * idleFlickerSpeed) * 2f - 1f;
            light2D.intensity = _intensity * (1f + n * idleFlickerAmount);
        }

        /// <summary>Flickers <paramref name="flickers"/> times, then goes dark.</summary>
        public Sequence FlickerOut(int flickers, float duration)
        {
            _dead = true;
            float step = duration / (flickers * 2 + 1);
            Sequence s = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            for (int i = 0; i < flickers; i++)
            {
                s.AppendCallback(() => Set(0.1f));
                s.AppendInterval(step);
                s.AppendCallback(() => Set(Random.Range(0.6f, 1.1f)));
                s.AppendInterval(step);
            }
            s.AppendCallback(() => Set(0f));
            s.AppendInterval(step);
            return s;
        }

        private void Set(float level)
        {
            if (light2D != null) light2D.intensity = _intensity * level;
            if (glowSprite != null)
            {
                Color c = Color.Lerp(new Color(0.08f, 0.06f, 0.05f, _spriteColor.a), _spriteColor, Mathf.Clamp01(level));
                glowSprite.color = c;
            }
        }
    }
}
