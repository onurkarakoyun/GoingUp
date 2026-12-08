using DG.Tweening;
using UnityEngine;

namespace Elevator.Core.Feel
{
    /// <summary>
    /// The game's one effect language, used by every simple world effect (impacts, markers, pickups,
    /// door light, room clear, shots, numbers) so they read as one family:
    /// a soft warm glow underneath, a crisp ring that eases out, and four-point star sparkles, in a
    /// small fixed palette. Sprites are made at runtime (no assets).
    /// </summary>
    public static class FxKit
    {
        // ------------------------------------------------------------------ palette

        /// <summary>Rewards, open doors, room clear.</summary>
        public static readonly Color Gold = new Color(1f, 0.82f, 0.42f);
        /// <summary>Highlights and cores (never pure white: it reads too digital on the painted rooms).</summary>
        public static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
        /// <summary>Healing.</summary>
        public static readonly Color Mint = new Color(0.5f, 1f, 0.62f);
        /// <summary>Enemy danger: markers, impacts.</summary>
        public static readonly Color Danger = new Color(1f, 0.42f, 0.24f);
        /// <summary>Enemy magic / shots.</summary>
        public static readonly Color Violet = new Color(0.78f, 0.42f, 1f);
        /// <summary>Outlines and shadows (warm, not black).</summary>
        public static readonly Color Ink = new Color(0.13f, 0.05f, 0.1f);

        public static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
        public static Color Lighten(Color c, float t) => new Color(Mathf.Lerp(c.r, 1f, t), Mathf.Lerp(c.g, 1f, t), Mathf.Lerp(c.b, 1f, t), c.a);

        // ------------------------------------------------------------------ sprites (1 unit across)

        private static Sprite _square, _disc, _glow, _ring, _star;

        public static Sprite Square => _square != null ? _square : _square = Make(4, (u, v) => 1f);

        /// <summary>Soft disc: bright centre, smooth falloff.</summary>
        public static Sprite Disc => _disc != null ? _disc : _disc = Make(48, (u, v) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
            return a * a * (3f - 2f * a);
        });

        /// <summary>Very wide, gentle light (halo under pickups, door light).</summary>
        public static Sprite Glow => _glow != null ? _glow : _glow = Make(64, (u, v) =>
        {
            float d = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.Clamp01(1f - d);
            return a * a * a;
        });

        /// <summary>Hollow ring with soft edges (band at ~86-100% of the radius).</summary>
        public static Sprite Ring => _ring != null ? _ring : _ring = Make(256, (u, v) =>
        {
            // Thin bright band with a faint glow just inside it (reads as light, not a drawn circle).
            float d = Mathf.Sqrt(u * u + v * v);
            float band = Mathf.Clamp01(1f - Mathf.Abs(d - 0.95f) / 0.035f);
            float inner = d < 0.95f ? Mathf.Clamp01(1f - (0.95f - d) / 0.25f) * 0.25f : 0f;
            return Mathf.Max(band * band * (3f - 2f * band), inner * inner);
        });

        private static Sprite _fan;

        /// <summary>
        /// Light spilling across a floor: a fan widening away from its pivot (bottom centre), bright
        /// at the near edge and fading out, with soft sides. 1 unit wide at the far end, 1 unit long.
        /// </summary>
        public static Sprite Fan
        {
            get
            {
                if (_fan != null) return _fan;
                const int w = 64, h = 64;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = (y + 0.5f) / h;              // 0 near .. 1 far
                    float u = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                    float half = Mathf.Lerp(0.5f, 1f, v);   // widens with distance
                    float side = Mathf.Clamp01((half - u) / (0.35f * half));
                    float along = Mathf.Pow(1f - v, 1.6f) * Mathf.Clamp01(v * 8f);
                    float a = side * side * (3f - 2f * side) * along;
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
                tex.SetPixels32(px);
                tex.Apply();
                _fan = UnityEngine.Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), w);
                return _fan;
            }
        }

        /// <summary>Four-point star sparkle.</summary>
        public static Sprite Star => _star != null ? _star : _star = Make(64, (u, v) =>
        {
            float ax = Mathf.Abs(u), ay = Mathf.Abs(v);
            // Thin concave arms along the axes plus a small round core.
            float arms = Mathf.Max(Mathf.Clamp01(1f - ax - Mathf.Sqrt(ay) * 1.1f), Mathf.Clamp01(1f - ay - Mathf.Sqrt(ax) * 1.1f));
            float core = Mathf.Clamp01(1f - Mathf.Sqrt(ax * ax + ay * ay) / 0.28f);
            float a = Mathf.Clamp01(Mathf.Max(arms * 1.6f, core));
            return a * a * (3f - 2f * a);
        });

        private delegate float Shape(float u, float v);

        private static Sprite Make(int n, Shape shape)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                px[y * n + x] = new Color(1f, 1f, 1f, n <= 4 ? 1f : Mathf.Clamp01(shape(u, v)));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        // ------------------------------------------------------------------ building blocks

        /// <summary>A loose sprite in world space (destroy it yourself, or use the one-shots below).</summary>
        public static SpriteRenderer Spawn(string name, Sprite sprite, Vector2 at, Color color, int layer, int order, float size = 1f)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerID = layer;
            sr.sortingOrder = order;
            return sr;
        }

        public static Tween FadeTo(SpriteRenderer sr, float alpha, float seconds)
        {
            return DOTween.To(() => sr.color, x => sr.color = x, Alpha(sr.color, alpha), seconds).SetTarget(sr).SetLink(sr.gameObject);
        }

        /// <summary>Crisp ring easing out from <paramref name="from"/> to <paramref name="to"/> (diameters) and fading.</summary>
        public static void RingWave(Vector2 at, Color color, float from, float to, float seconds, int layer, int order, float squash = 1f)
        {
            SpriteRenderer sr = Spawn("Fx_RingWave", Ring, at, color, layer, order);
            sr.transform.localScale = new Vector3(from, from * squash, 1f);
            sr.transform.DOScale(new Vector3(to, to * squash, 1f), seconds).SetEase(Ease.OutCubic).SetLink(sr.gameObject);
            FadeTo(sr, 0f, seconds).SetEase(Ease.InQuad).OnComplete(() => Object.Destroy(sr.gameObject));
        }

        /// <summary>A soft flash of light that swells a little and is gone.</summary>
        public static void Flash(Vector2 at, Color color, float size, float seconds, int layer, int order)
        {
            SpriteRenderer sr = Spawn("Fx_Flash", Disc, at, color, layer, order, size * 0.8f);
            sr.transform.DOScale(size * 1.25f, seconds).SetEase(Ease.OutQuad).SetLink(sr.gameObject);
            FadeTo(sr, 0f, seconds).SetEase(Ease.InQuad).OnComplete(() => Object.Destroy(sr.gameObject));
        }

        /// <summary>Star sparkles thrown out from a point; each pops, spins a little and shrinks away.</summary>
        public static void Sparkles(Vector2 at, Color color, int count, float radius, int layer, int order, float size = 0.4f)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) / Mathf.Max(1, count) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float s = size * Random.Range(0.6f, 1.2f);
                SpriteRenderer sr = Spawn("Fx_Sparkle", Star, at + dir * radius * 0.2f, Lighten(color, 0.35f), layer, order, 0f);
                float life = Random.Range(0.35f, 0.55f);
                Transform t = sr.transform;
                DOTween.Sequence().SetLink(sr.gameObject)
                    .Append(t.DOScale(s, life * 0.3f).SetEase(Ease.OutBack))
                    .Append(t.DOScale(0f, life * 0.7f).SetEase(Ease.InQuad))
                    .Insert(0f, t.DOMove(at + dir * radius * Random.Range(0.8f, 1.2f), life).SetEase(Ease.OutCubic))
                    .Insert(0f, t.DORotate(new Vector3(0f, 0f, Random.Range(-90f, 90f)), life))
                    .OnComplete(() => Object.Destroy(sr.gameObject));
            }
        }

        /// <summary>One sparkle that twinkles in place (idle shimmer on pickups, door motes).</summary>
        public static void Twinkle(Vector2 at, Color color, float size, int layer, int order, Vector2 drift = default)
        {
            SpriteRenderer sr = Spawn("Fx_Twinkle", Star, at, Lighten(color, 0.4f), layer, order, 0f);
            Transform t = sr.transform;
            float life = Random.Range(0.5f, 0.8f);
            DOTween.Sequence().SetLink(sr.gameObject)
                .Append(t.DOScale(size, life * 0.4f).SetEase(Ease.OutBack))
                .Append(t.DOScale(0f, life * 0.6f).SetEase(Ease.InQuad))
                .Insert(0f, t.DORotate(new Vector3(0f, 0f, 45f), life))
                .Insert(0f, t.DOMove(at + drift, life).SetEase(Ease.OutSine))
                .OnComplete(() => Object.Destroy(sr.gameObject));
        }

        /// <summary>
        /// The standard hit / collect / land moment: flash, a crisp ring and sparkles, all one colour.
        /// <paramref name="size"/> is roughly the radius in units.
        /// </summary>
        public static void Burst(Vector2 at, Color color, float size, int layer, int order, int sparkles = 6, float squash = 1f)
        {
            Flash(at, Alpha(Lighten(color, 0.55f), 0.85f), size * 1.4f, 0.16f, layer, order + 2);
            RingWave(at, Alpha(color, 0.9f), size * 0.4f, size * 2.4f, 0.32f, layer, order + 1, squash);
            if (sparkles > 0) Sparkles(at, color, sparkles, size * 1.3f, layer, order + 3, 0.28f + size * 0.12f);
        }

        // ------------------------------------------------------------------ ground marker

        /// <summary>
        /// "It lands here": a crisp ring on the ground with four ticks closing in, and a fill growing
        /// out to the ring as the hit gets close (full = impact). Lives for <paramref name="seconds"/>
        /// then removes itself; move or destroy the returned transform freely.
        /// </summary>
        public static Transform Marker(Vector2 at, float radius, float seconds, Color color, int layer, int order, float squash = 0.6f)
        {
            var root = new GameObject("Fx_Marker").transform;
            root.position = at;
            root.localScale = new Vector3(1f, squash, 1f);
            float d = radius * 2f;

            SpriteRenderer fill = Child(root, "Fill", Disc, Alpha(color, 0.0f), layer, order, 0.15f * d);
            SpriteRenderer ring = Child(root, "Ring", Ring, Alpha(color, 0f), layer, order + 1, d * 1.25f);
            SpriteRenderer under = Child(root, "Under", Disc, Alpha(Ink, 0f), layer, order - 1, d * 1.1f);

            DOTween.Sequence().SetLink(root.gameObject)
                .Append(ring.transform.DOScale(d, 0.22f).SetEase(Ease.OutBack))
                .Join(FadeTo(ring, 0.85f, 0.15f))
                .Join(FadeTo(under, 0.22f, 0.2f));
            // Fill: grows to the ring exactly at impact and brightens.
            fill.transform.DOScale(d * 1.05f, seconds).SetEase(Ease.InQuad).SetLink(root.gameObject);
            FadeTo(fill, 0.42f, seconds).SetEase(Ease.InQuad);
            // Ring breathes faster as the hit nears.
            ring.transform.DOScale(d * 0.94f, 0.16f).SetDelay(0.22f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(root.gameObject);

            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f + 45f;
                Vector2 dir = Quaternion.Euler(0f, 0f, ang) * Vector2.right;
                SpriteRenderer tick = Child(root, "Tick", Square, Alpha(Lighten(color, 0.4f), 0.9f), layer, order + 2, 1f);
                tick.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                tick.transform.localScale = new Vector3(0.26f, 0.07f, 1f);
                tick.transform.localPosition = dir * (radius + 0.55f);
                tick.transform.DOLocalMove(dir * (radius + 0.08f), seconds).SetEase(Ease.InCubic).SetLink(root.gameObject);
            }
            Object.Destroy(root.gameObject, seconds + 0.05f);
            return root;
        }

        private static SpriteRenderer Child(Transform root, string name, Sprite sprite, Color color, int layer, int order, float size)
        {
            SpriteRenderer sr = Spawn(name, sprite, root.position, color, layer, order, 1f);
            sr.transform.SetParent(root, false);
            sr.transform.localPosition = Vector3.zero;
            sr.transform.localScale = Vector3.one * size;
            return sr;
        }

        // ------------------------------------------------------------------ halo

        /// <summary>A soft glow that sits under something and breathes (pickups, shots, doors).</summary>
        public static SpriteRenderer Halo(Transform parent, Color color, float size, int layer, int order, float breath = 0.12f)
        {
            SpriteRenderer sr = Spawn("Fx_Halo", Glow, parent.position, color, layer, order);
            sr.transform.SetParent(parent, false);
            sr.transform.localPosition = Vector3.zero;
            sr.transform.localScale = Vector3.one * size;
            if (breath > 0f)
                sr.transform.DOScale(size * (1f + breath), 0.9f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(sr.gameObject);
            return sr;
        }
    }
}
