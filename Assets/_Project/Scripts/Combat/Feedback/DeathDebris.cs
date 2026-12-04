using System.Collections.Generic;
using Elevator.Core.Utils;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// "Enemy Death Pop" (Game Feel library): the body bursts into square chunks coloured from its own
    /// sprite. Top-down, so each chunk flies outward on the floor while a fake height arcs it up,
    /// lands, bounces once and fades. Sprite colours are read from the GPU once per sprite and cached
    /// (atlas textures are not CPU-readable).
    /// </summary>
    public static class DeathDebris
    {
        private const int Grid = 8;
        private static readonly Dictionary<Sprite, Color[]> Palettes = new Dictionary<Sprite, Color[]>();

        /// <summary>Bursts <paramref name="source"/> into up to <paramref name="maxPieces"/> chunks.</summary>
        public static void Burst(SpriteRenderer source, int maxPieces, Vector2 speed, float gravity, float lifetime, float pieceSize)
        {
            if (source == null || source.sprite == null || maxPieces <= 0) return;
            Color[] palette = PaletteOf(source.sprite);
            if (palette.Length == 0) return;

            Bounds b = source.bounds;
            Color tint = source.color;
            int count = Mathf.Min(maxPieces, palette.Length);
            var root = new GameObject("DeathDebris");
            var pieces = new List<DebrisPiece.Piece>(count);
            for (int i = 0; i < count; i++)
            {
                // Spread the samples over the whole body so every part of the sprite is represented.
                Color c = palette[(i * palette.Length / count) % palette.Length] * tint;
                c.a = 1f;
                var go = new GameObject("Chunk");
                go.transform.SetParent(root.transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = FxSprites.Square;
                sr.color = c;
                sr.sortingLayerID = source.sortingLayerID;
                sr.sortingOrder = source.sortingOrder + 1;
                float size = pieceSize * Random.Range(0.7f, 1.3f);
                go.transform.localScale = Vector3.one * size;

                Vector2 ground = new Vector2(Random.Range(b.min.x, b.max.x), b.min.y + Random.Range(0f, b.size.y * 0.25f));
                Vector2 spread = ground - (Vector2)b.center;
                Vector2 dir = spread.sqrMagnitude > 0.0001f ? spread.normalized : Random.insideUnitCircle.normalized;
                dir = (dir + Random.insideUnitCircle * 0.6f).normalized;
                pieces.Add(new DebrisPiece.Piece
                {
                    Renderer = sr,
                    Ground = ground,
                    Velocity = dir * Random.Range(speed.x, speed.y) * 0.6f, // floor travel
                    Height = Random.Range(0.1f, b.size.y * 0.7f),
                    Rise = Random.Range(speed.x, speed.y),
                    Spin = Random.Range(-540f, 540f),
                });
                go.transform.position = ground + Vector2.up * pieces[i].Height;
            }
            root.AddComponent<DebrisPiece>().Init(pieces, gravity, lifetime);
        }

        private static Color[] PaletteOf(Sprite sprite)
        {
            if (Palettes.TryGetValue(sprite, out Color[] cached)) return cached;
            var result = new List<Color>();
            Texture tex = sprite.texture;
            Rect r;
            try { r = sprite.packed ? sprite.textureRect : sprite.rect; }
            catch { r = sprite.rect; } // tight-packed sprites have no rect: fall back
            if (tex != null && tex.width > 0 && tex.height > 0)
            {
                var rt = RenderTexture.GetTemporary(Grid, Grid, 0, RenderTextureFormat.ARGB32);
                var scale = new Vector2(r.width / tex.width, r.height / tex.height);
                var offset = new Vector2(r.x / tex.width, r.y / tex.height);
                RenderTexture prev = RenderTexture.active;
                Graphics.Blit(tex, rt, scale, offset);
                RenderTexture.active = rt;
                var read = new Texture2D(Grid, Grid, TextureFormat.RGBA32, false);
                read.ReadPixels(new Rect(0, 0, Grid, Grid), 0, 0, false);
                read.Apply(false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                foreach (Color c in read.GetPixels())
                    if (c.a > 0.5f) result.Add(new Color(c.r, c.g, c.b, 1f));
                Object.Destroy(read);
            }
            Color[] arr = result.ToArray();
            Palettes[sprite] = arr;
            return arr;
        }
    }

    /// <summary>Moves all chunks of one burst; destroys itself when they have faded.</summary>
    public sealed class DebrisPiece : MonoBehaviour
    {
        public struct Piece
        {
            public SpriteRenderer Renderer;
            public Vector2 Ground, Velocity;
            public float Height, Rise, Spin;
            public bool Bounced, Settled;
        }

        private Piece[] _pieces;
        private float _gravity, _lifetime, _age;

        public void Init(List<Piece> pieces, float gravity, float lifetime)
        {
            _pieces = pieces.ToArray();
            _gravity = gravity;
            _lifetime = Mathf.Max(0.05f, lifetime);
        }

        private void Update()
        {
            float dt = Time.deltaTime; // freezes with hit stop / pause like the rest of the world
            _age += dt;
            float fade = Mathf.Clamp01(1f - (_age - _lifetime * 0.4f) / (_lifetime * 0.6f));
            for (int i = 0; i < _pieces.Length; i++)
            {
                ref Piece p = ref _pieces[i];
                if (p.Renderer == null) continue;
                if (!p.Settled)
                {
                    p.Ground += p.Velocity * dt;
                    p.Rise -= _gravity * dt;
                    p.Height += p.Rise * dt;
                    if (p.Height <= 0f)
                    {
                        p.Height = 0f;
                        if (!p.Bounced) { p.Bounced = true; p.Rise = -p.Rise * 0.4f; p.Velocity *= 0.5f; p.Spin *= 0.4f; }
                        else { p.Settled = true; p.Spin = 0f; }
                    }
                    Transform t = p.Renderer.transform;
                    t.position = p.Ground + Vector2.up * p.Height;
                    t.Rotate(0f, 0f, p.Spin * dt);
                }
                Color c = p.Renderer.color;
                c.a = fade;
                p.Renderer.color = c;
            }
            if (_age >= _lifetime) Destroy(gameObject);
        }
    }
}
