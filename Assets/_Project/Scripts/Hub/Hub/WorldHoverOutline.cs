using DG.Tweening;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// Hover highlight for in-world sprites and meshes: fades silhouette copies (drawn slightly larger,
    /// behind the sprite) in and out, with a soft pulse while shown.
    /// </summary>
    public sealed class WorldHoverOutline : MonoBehaviour
    {
        [SerializeField] private Renderer[] outlines = new Renderer[0];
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

        [Header("Hint (main hub clickables)")]
        [Tooltip("Glow briefly now and then while not hovered, so it reads as clickable.")]
        [SerializeField, Min(1f)] private float hintPeriod = 3.2f;
        [SerializeField, Range(0f, 1f)] private float hintAlpha = 0.6f;

        private bool _hint;
        private float _offset;
        private string _labelKey, _labelFallback;
        private TextMeshPro _label;

        public bool IsShown => _shown;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            Apply(0f);
            // The Conductor and the wall panel are the hub's two things to click: they hint themselves.
            if (GetComponent<OperatorNpc>() != null) { _hint = true; _labelKey = "hub.hint.talk"; _labelFallback = "Talk"; }
            else if (name == "Wall_Surface") { _hint = true; _labelKey = "hub.hint.floors"; _labelFallback = "Choose a floor"; }
            _offset = Random.value * hintPeriod;
        }

        private void Update()
        {
            if (!_hint || _shown || (_fade != null && _fade.IsActive())) return;
            float t = (Time.time + _offset) % hintPeriod;
            const float glow = 1.2f;
            float a = t < glow ? Mathf.Sin(t / glow * Mathf.PI) * hintAlpha : 0f;
            if (a > 0.001f || _alpha > 0.001f) Apply(a);
        }

        // Floating word over the hovered thing ("Talk", "Choose a floor").
        private void ShowLabel(bool on)
        {
            if (!_hint) return;
            if (_label == null && on)
            {
                var go = new GameObject("HoverLabel");
                go.transform.SetParent(transform, false);
                _label = go.AddComponent<TextMeshPro>();
                _label.fontSize = 3f;
                _label.alignment = TextAlignmentOptions.Center;
                _label.color = new Color(1f, 0.85f, 0.5f);
                _label.outlineWidth = 0.25f;
                _label.outlineColor = new Color32(25, 10, 30, 255);
                _label.rectTransform.sizeDelta = new Vector2(4f, 1f);
                _label.sortingOrder = 300;
            }
            if (_label == null) return;
            _label.gameObject.SetActive(on);
            if (!on) return;
            _label.text = Loc.Get(_labelKey, _labelFallback);
            Bounds b = default;
            bool any = false;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r == null || r is MeshRenderer && r.GetComponent<TextMeshPro>() != null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Vector3 top = any ? new Vector3(b.center.x, b.max.y + 0.25f, 0f) : transform.position + Vector3.up;
            _label.transform.position = top;
            Vector3 ls = transform.lossyScale;
            _label.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(ls.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(ls.y)), 1f);
            _label.transform.DOKill();
            Vector3 s0 = _label.transform.localScale;
            _label.transform.localScale = s0 * 0.7f;
            _label.transform.DOScale(s0, 0.15f).SetEase(Ease.OutBack).SetLink(_label.gameObject);
        }

        public void Show(bool on)
        {
            if (on == _shown) return;
            _shown = on;
            ShowLabel(on);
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
            foreach (Renderer r in outlines)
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
