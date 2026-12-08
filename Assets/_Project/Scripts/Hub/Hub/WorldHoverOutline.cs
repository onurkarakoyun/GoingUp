using DG.Tweening;
using Elevator.Core.Feel;
using Elevator.Core.Localization;
using TMPro;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// Hover highlight for in-world sprites and meshes: fades silhouette copies (drawn slightly larger,
    /// behind the sprite) in and out, with a soft pulse while shown.
    ///
    /// The hub's two clickables (the Conductor, the floor panel) also say so while not hovered, with
    /// a small cream bubble floating over them (ink outline, FxKit colours) instead of blinking the
    /// whole outline: "…" dots popping in turn for the Conductor, up/down arrows nudging for the
    /// panel. Hovering swaps the bubble for the outline and the floating word.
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
        [Tooltip("Seconds between the bubble's little animations (dots popping in / arrows nudging).")]
        [SerializeField, Min(1f)] private float hintPeriod = 2.6f;
#pragma warning disable CS0414
        [Tooltip("Kept for old scenes; the idle hint is the bubble now.")]
        [SerializeField, Range(0f, 1f)] private float hintAlpha = 0.6f;
#pragma warning restore CS0414

        private enum Glyph { Talk, Floors }

        private bool _hint;
        private Glyph _glyph;
        private float _offset, _nextBeat, _bubbleAlpha = 1f;
        private Transform _bubble;
        private SpriteRenderer _bubbleBody;
        private SpriteRenderer[] _bubbleMarks;
        private Vector3 _bubbleRest;
        private string _labelKey, _labelFallback;
        private TextMeshPro _label;

        public bool IsShown => _shown;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            Apply(0f);
            // The Conductor and the wall panel are the hub's two things to click: they hint themselves.
            // (The panel is found by its component: the hierarchy names are Turkish.)
            if (GetComponent<OperatorNpc>() != null) { _hint = true; _glyph = Glyph.Talk; _labelKey = "hub.hint.talk"; _labelFallback = "Talk"; }
            else if (GetComponent<ElevatorPanelSurface>() != null || name == "Wall_Surface")
            { _hint = true; _glyph = Glyph.Floors; _labelKey = "hub.hint.floors"; _labelFallback = "Choose a floor"; }
            _offset = Random.value * hintPeriod;
        }

        private void Start()
        {
            if (_hint) BuildBubble();
        }

        private void Update()
        {
            if (_bubble == null) return;
            float t = Time.time + _offset;
            // Fades out while hovered (the outline and the word take over).
            // ...and while a dialogue or the floor panel is open (world clicks locked).
            bool quiet = _shown || Elevator.Core.Interaction.WorldInteraction.IsLocked || Elevator.Core.Interaction.WorldInteraction.ModalRoot != null || HubAmbience.Departing;
            _bubbleAlpha = Mathf.MoveTowards(_bubbleAlpha, quiet ? 0f : 1f, Time.deltaTime * 6f);
            // Rest point is kept local, so the bubble follows the idle sway and the cabin shake.
            _bubble.position = transform.TransformPoint(_bubbleRest) + new Vector3(0f, Mathf.Sin(t * 2.1f) * 0.05f, 0f);
            _bubble.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 4f);
            SetBubbleAlpha(_bubbleAlpha);

            if (Time.time >= _nextBeat && _bubbleAlpha > 0.5f)
            {
                _nextBeat = Time.time + hintPeriod;
                Beat();
            }
        }

        // ------------------------------------------------------------------ hint bubble

        private void BuildBubble()
        {
            Bounds b = ArtBounds(out bool any);
            if (!any) return;
            var sr0 = GetComponent<SpriteRenderer>();
            int layer = sr0 != null ? sr0.sortingLayerID : 0;

            _bubble = new GameObject("İpucu_Balonu").transform;
            _bubble.SetParent(transform, true);
            // Over the head (the panel's sits at its upper right, away from the wall's edge).
            _bubbleRest = _glyph == Glyph.Talk
                ? new Vector3(b.center.x + b.extents.x * 0.25f, b.max.y + 0.32f, 0f)
                : new Vector3(b.center.x + b.extents.x * 0.35f, b.max.y + 0.1f, 0f);
            _bubble.position = _bubbleRest;
            _bubbleRest = transform.InverseTransformPoint(_bubbleRest);
            Vector3 ls = transform.lossyScale;
            _bubble.localScale = new Vector3(1f / Mathf.Max(0.01f, Mathf.Abs(ls.x)), 1f / Mathf.Max(0.01f, Mathf.Abs(ls.y)), 1f) * 0.55f;

            Material unlit = UnlitMaterial;
            _bubbleBody = Part("Balon", BubbleSprite, Vector2.zero, Color.white, 1f, layer, 310, unlit);
            if (_glyph == Glyph.Talk)
            {
                _bubbleMarks = new SpriteRenderer[3];
                for (int i = 0; i < 3; i++)
                    _bubbleMarks[i] = Part("Nokta", DotSprite, new Vector2((i - 1) * 0.22f, 0.1f), FxKit.Ink, 0.15f, layer, 311, unlit);
            }
            else
            {
                _bubbleMarks = new SpriteRenderer[2];
                _bubbleMarks[0] = Part("Yukarı", ArrowSprite, new Vector2(-0.13f, 0.1f), FxKit.Ink, 0.26f, layer, 311, unlit);
                _bubbleMarks[1] = Part("Aşağı", ArrowSprite, new Vector2(0.13f, 0.1f), FxKit.Ink, 0.26f, layer, 311, unlit);
                _bubbleMarks[1].transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            }
            _nextBeat = Time.time + 0.6f + _offset % 1f;
        }

        private SpriteRenderer Part(string partName, Sprite sprite, Vector2 at, Color color, float size, int layer, int order, Material mat)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(_bubble, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerID = layer;
            sr.sortingOrder = order;
            if (mat != null) sr.sharedMaterial = mat;
            return sr;
        }

        private void SetBubbleAlpha(float a)
        {
            if (_bubbleBody == null) return;
            _bubbleBody.color = new Color(1f, 1f, 1f, a);
            foreach (SpriteRenderer m in _bubbleMarks) m.color = FxKit.Alpha(FxKit.Ink, a);
            _bubble.gameObject.SetActive(a > 0.001f);
        }

        /// <summary>The little "look here" moment: dots pop in one by one, or the arrows nudge.</summary>
        private void Beat()
        {
            _bubbleBody.transform.DOKill(true);
            _bubbleBody.transform.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.35f, 6, 0.6f).SetLink(_bubble.gameObject);
            for (int i = 0; i < _bubbleMarks.Length; i++)
            {
                Transform m = _bubbleMarks[i].transform;
                m.DOKill(true);
                if (_glyph == Glyph.Talk)
                {
                    Vector3 s = m.localScale;
                    m.localScale = Vector3.zero;
                    m.DOScale(s, 0.25f).SetDelay(0.12f * i).SetEase(Ease.OutBack).SetLink(_bubble.gameObject);
                }
                else
                {
                    Vector3 dir = i == 0 ? Vector3.up : Vector3.down;
                    m.DOPunchPosition(dir * 0.08f, 0.45f, 3, 0.4f).SetDelay(0.1f * i).SetLink(_bubble.gameObject);
                }
            }
            FxKit.Twinkle((Vector2)_bubble.position + new Vector2(0.25f, 0.18f), FxKit.Gold, 0.09f,
                _bubbleBody.sortingLayerID, 312, new Vector2(0.05f, 0.12f));
        }

        private Bounds ArtBounds(out bool any)
        {
            Bounds b = default;
            any = false;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r == null || r is MeshRenderer && r.GetComponent<TextMeshPro>() != null) continue;
                if (_bubble != null && r.transform.IsChildOf(_bubble)) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static Material _unlit;
        private static Material UnlitMaterial
        {
            get
            {
                if (_unlit != null) return _unlit;
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                return _unlit = sh != null ? new Material(sh) : null;
            }
        }

        private static Sprite _bubbleSprite, _dotSprite, _arrowSprite;

        /// <summary>Cream speech bubble with a tail at the lower left and the warm ink outline.</summary>
        private static Sprite BubbleSprite => _bubbleSprite != null ? _bubbleSprite : _bubbleSprite = Draw(96, 100f, p =>
        {
            // Rounded body plus a tail; returns signed distance (negative inside).
            Vector2 c = new Vector2(48f, 54f);
            Vector2 q = new Vector2(Mathf.Max(Mathf.Abs(p.x - c.x) - 18f, 0f), Mathf.Max(Mathf.Abs(p.y - c.y) - 6f, 0f));
            float body = q.magnitude - 22f;
            float tail = Tri(p, new Vector2(30f, 36f), new Vector2(46f, 36f), new Vector2(26f, 12f));
            return Mathf.Min(body, tail);
        }, FxKit.Cream, 4f);

        private static Sprite DotSprite => _dotSprite != null ? _dotSprite : _dotSprite = Draw(32, 32f, p => Vector2.Distance(p, new Vector2(16f, 16f)) - 14f, Color.white, 0f);

        private static Sprite ArrowSprite => _arrowSprite != null ? _arrowSprite : _arrowSprite = Draw(32, 32f,
            p => Tri(p, new Vector2(16f, 29f), new Vector2(3f, 9f), new Vector2(29f, 9f)), Color.white, 0f);

        /// <summary>Signed distance to a triangle (negative inside).</summary>
        private static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(Seg(p, a, b), Mathf.Min(Seg(p, b, c), Seg(p, c, a)));
            float s1 = Cross(b - a, p - a), s2 = Cross(c - b, p - b), s3 = Cross(a - c, p - c);
            bool inside = (s1 >= 0f && s2 >= 0f && s3 >= 0f) || (s1 <= 0f && s2 <= 0f && s3 <= 0f);
            return inside ? -d : d;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Shape from a distance function: <paramref name="fill"/> inside, an ink rim of <paramref name="rim"/> px.</summary>
        private static Sprite Draw(int n, float ppu, System.Func<Vector2, float> sdf, Color fill, float rim)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            Color ink = FxKit.Ink;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = sdf(new Vector2(x + 0.5f, y + 0.5f));
                float inner = Mathf.Clamp01(-(d + rim) + 0.5f); // fill, inset by the rim
                float outer = Mathf.Clamp01(-d + 0.5f);         // whole shape
                Color c = Color.Lerp(ink, fill, rim > 0f ? inner : 1f);
                c.a = outer;
                px[y * n + x] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), ppu);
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
            Bounds b = ArtBounds(out bool any);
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
            if (_block == null) _block = new MaterialPropertyBlock(); // fields are lost on a reload during play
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
