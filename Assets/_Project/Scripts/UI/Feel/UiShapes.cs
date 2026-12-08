using UnityEngine;

namespace Elevator.UI
{
    /// <summary>
    /// Small procedural UI shapes, made once and shared: a nine-sliced rounded tile (use with
    /// Image.Type.Sliced) and a soft round dot. Clean plates for screens where the painted,
    /// patterned frames get too busy.
    /// </summary>
    public static class UiShapes
    {
        private static Sprite _rounded, _dot;

        /// <summary>White rounded rectangle, 10 px corners, nine-sliced.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (_rounded != null) return _rounded;
                const int n = 32;
                const float r = 10f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "UiShapes_Rounded"
                };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f));
                }
                tex.SetPixels(px);
                tex.Apply();
                return _rounded = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(12f, 12f, 12f, 12f));
            }
        }

        /// <summary>
        /// A calm dark plate laid over a patterned frame's middle (the painted rim stays):
        /// thin gold rim, dark fill, behind every other child. Insets are left, bottom, right, top.
        /// Does nothing if the parent already has one.
        /// </summary>
        public static UnityEngine.UI.Image InnerPlate(Transform parent, Vector4 inset)
        {
            const string name = "Sade_Plaka";
            Transform old = parent.Find(name);
            if (old != null) return old.GetComponent<UnityEngine.UI.Image>();
            var rimGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            rimGo.transform.SetParent(parent, false);
            rimGo.transform.SetAsFirstSibling();
            var rim = rimGo.GetComponent<UnityEngine.UI.Image>();
            rim.sprite = Rounded; rim.type = UnityEngine.UI.Image.Type.Sliced; rim.pixelsPerUnitMultiplier = 0.7f;
            rim.color = new Color(0.91f, 0.76f, 0.48f, 0.32f);
            rim.raycastTarget = false;
            var rrt = rim.rectTransform;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(inset.x, inset.y); rrt.offsetMax = new Vector2(-inset.z, -inset.w);
            var fillGo = new GameObject("Dolgu", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fillGo.transform.SetParent(rimGo.transform, false);
            var fill = fillGo.GetComponent<UnityEngine.UI.Image>();
            fill.sprite = Rounded; fill.type = UnityEngine.UI.Image.Type.Sliced; fill.pixelsPerUnitMultiplier = 0.7f;
            fill.color = new Color(0.085f, 0.062f, 0.11f, 1f);
            fill.raycastTarget = false;
            var frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(2f, 2f); frt.offsetMax = new Vector2(-2f, -2f);
            return rim;
        }

        /// <summary>White disc that fades out towards its edge (icon backdrops).</summary>
        public static Sprite SoftDot
        {
            get
            {
                if (_dot != null) return _dot;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "UiShapes_SoftDot"
                };
                var px = new Color[n * n];
                float h = n * 0.5f;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(h, h)) / h;
                    float a = 1f - Mathf.SmoothStep(0.55f, 1f, d);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
                tex.SetPixels(px);
                tex.Apply();
                return _dot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }
}
