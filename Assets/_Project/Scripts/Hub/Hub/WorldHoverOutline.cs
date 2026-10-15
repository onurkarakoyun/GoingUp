using DG.Tweening;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// Hover highlight for in-world sprites: fades silhouette copies (drawn slightly larger,
    /// behind the sprite) in and out, with a soft pulse while shown.
    /// </summary>
    public sealed class WorldHoverOutline : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] outlines = new SpriteRenderer[0];
        [SerializeField] private Color color = new Color(1f, 0.72f, 0.28f, 1f);
        [SerializeField, Min(0f)] private float fadeSeconds = 0.12f;
        [SerializeField, Range(0f, 1f)] private float pulseMin = 0.55f;
        [SerializeField, Min(0.05f)] private float pulseSeconds = 0.6f;

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _block;
        private float _alpha;
        private Tween _fade;
        private Tween _pulse;
        private bool _shown;

        public bool IsShown => _shown;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            Apply(0f);
        }

        public void Show(bool on)
        {
            if (on == _shown) return;
            _shown = on;
            _fade?.Kill();
            _pulse?.Kill();
            _fade = DOTween.To(() => _alpha, Apply, on ? 1f : 0f, fadeSeconds).SetLink(gameObject);
            if (on)
            {
                _fade.OnComplete(() =>
                {
                    _pulse = DOTween.To(() => _alpha, Apply, pulseMin, pulseSeconds)
                        .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
                });
            }
        }

        private void Apply(float a)
        {
            _alpha = a;
            // Color goes through the material (_Color): sprite vertex color is not reliable
            // for custom sprite shaders in URP 2D.
            var c = new Color(color.r, color.g, color.b, color.a * a);
            foreach (SpriteRenderer r in outlines)
            {
                if (r == null) continue;
                r.enabled = a > 0.001f;
                r.GetPropertyBlock(_block);
                _block.SetColor(ColorId, c);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
