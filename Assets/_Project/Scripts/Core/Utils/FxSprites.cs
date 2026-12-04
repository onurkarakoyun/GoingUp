using UnityEngine;

namespace Elevator.Core.Utils
{
    /// <summary>
    /// Small procedural sprites for runtime feedback (stun stars, heal pluses, dust puffs, progress
    /// rings). Built once on first use and shared; 64 px per unit so 1 unit = the texture size.
    /// </summary>
    public static class FxSprites
    {
        private static Sprite _star, _plus, _disc, _ring, _square;

        /// <summary>Hollow rounded square outline (grid cursor / target frame).</summary>
        public static Sprite Frame => _frame != null ? _frame : (_frame = Make(96, FrameShape));
        private static Sprite _frame;

        private static float FrameShape(float x, float y)
        {
            // Rounded box distance, then a band 0.18 thick just inside the edge.
            float r = 0.22f;
            float qx = Mathf.Abs(x) - (0.96f - r), qy = Mathf.Abs(y) - (0.96f - r);
            float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
            return Edge(Mathf.Abs(d + 0.1f) - 0.09f, 0.04f);
        }

        /// <summary>Hard-edged square (death debris "pixels").</summary>
        public static Sprite Square => _square != null ? _square : (_square = Make(8, (x, y) => 1f));

        public static Sprite Star => _star != null ? _star : (_star = Make(64, Star5));
        public static Sprite Plus => _plus != null ? _plus : (_plus = Make(48, PlusShape));
        public static Sprite Disc => _disc != null ? _disc : (_disc = Make(48, SoftDisc));
        /// <summary>Thick ring for radial fills (Image.Type.Filled, Radial360).</summary>
        public static Sprite Ring => _ring != null ? _ring : (_ring = Make(128, RingShape));

        private delegate float Shape(float x, float y); // x, y in -1..1, returns alpha

        private static Sprite Make(int size, Shape shape)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                byte a = (byte)(Mathf.Clamp01(shape(u, v)) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static float Edge(float d, float soft) => Mathf.Clamp01(0.5f - d / soft);

        // Five-pointed star: radius swings between outer and inner points.
        private static float Star5(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x) + Mathf.PI * 0.5f;
            float k = Mathf.Cos(a * 5f) * 0.5f + 0.5f;           // 1 at the points
            float edge = Mathf.Lerp(0.42f, 0.95f, Mathf.Pow(k, 2.2f));
            return Edge(r - edge, 0.06f);
        }

        private static float PlusShape(float x, float y)
        {
            float bar = 0.28f, len = 0.9f;
            float h = Mathf.Max(Mathf.Abs(y) - bar, Mathf.Abs(x) - len);
            float v = Mathf.Max(Mathf.Abs(x) - bar, Mathf.Abs(y) - len);
            return Edge(Mathf.Min(h, v), 0.08f);
        }

        private static float SoftDisc(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Pow(Mathf.Clamp01(1f - r), 1.4f);
        }

        private static float RingShape(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Edge(Mathf.Abs(r - 0.8f) - 0.15f, 0.04f);
        }
    }
}
