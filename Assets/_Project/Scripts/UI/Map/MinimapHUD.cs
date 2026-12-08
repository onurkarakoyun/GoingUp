using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Feel;
using Elevator.Core.Map;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Isaac-style minimap. Rooms appear once seen (visited, or linked to a visited room);
    /// hidden rooms only after their wall breaks. Linked rooms are joined by short corridors.
    /// During the escape the elevator room pulses.
    ///
    /// Drawn as ink on the map's parchment, in the FxKit palette: rounded rooms with an ink rim
    /// (seen = faint, walked = sepia, current = gold with a breathing glow), ink corridors, and
    /// special rooms wear one medallion each, all the same size: a coloured disc for the room
    /// kind with its icon stamped in cream (the icon's light parts; its dark lines let the disc
    /// show through). Everything is made in code, so every floor picks it up without a rebuild.
    /// </summary>
    public sealed class MinimapHUD : MonoBehaviour
    {
        private enum Visibility { Unknown, Seen, Visited }

        private sealed class Cell
        {
            public MapRoom Room;
            public RectTransform Rect;
            public Image Frame;
            public Image Fill;
            public Image Marker;   // medallion rim (root of the medallion)
            public Image Disc, Icon;
            public bool HasMarker;
            public bool IconMarker;
            public Visibility Visibility;
            public bool Revealed; // hidden rooms
        }

        private sealed class Corridor
        {
            public MapLink Link;
            public Image Image;
        }

        [SerializeField] private FloorMapSO map;
        [SerializeField] private MapEventChannelSO mapEvents;
        [SerializeField] private RectTransform container;
#pragma warning disable CS0169, CS0414 // kept so the scene builders still find them; the look is drawn in code now
        [SerializeField] private Sprite cellSprite;
        [SerializeField] private Sprite markerSprite;
        [SerializeField] private Vector2 cellSize = new Vector2(36f, 26f);
        [SerializeField] private Vector2 spacing = new Vector2(10f, 10f);
        [SerializeField, Min(1f)] private float corridorWidth = 5f;
#pragma warning restore CS0169, CS0414

        [Header("Window (follows the current room; Caps Lock shows it all)")]
        [Tooltip("Panel size while following. Zero = always show the whole map.")]
        [SerializeField] private Vector2 windowSize = new Vector2(330f, 200f);
        [SerializeField, Min(0f)] private float padding = 14f;
        [Tooltip("Width / height the panel always keeps (a painted frame drawn at one shape); 0 = follow the grid.")]
        [SerializeField, Min(0f)] private float panelAspect;

        [Header("Icons (optional; a coloured dot otherwise)")]
        [SerializeField] private Sprite startIcon;
        [SerializeField] private Sprite miniBossIcon;
        [SerializeField] private Sprite endBossIcon;
        [SerializeField] private Sprite upgradeIcon;
        [SerializeField] private Sprite weaponIcon;
        [SerializeField] private Sprite challengeIcon;
        [SerializeField] private Sprite hiddenIcon;

        // Palette (ink on parchment, FxKit colours).
        private static readonly Color SeenFill = new Color(0.45f, 0.34f, 0.22f, 0.22f);
        private static readonly Color VisitedFill = new Color(0.4f, 0.27f, 0.17f, 0.95f);
        private static readonly Color SeenFrame = FxKit.Alpha(FxKit.Ink, 0.45f);
        private static readonly Color VisitedFrame = FxKit.Alpha(FxKit.Ink, 0.95f);
        private static readonly Color CorridorSeen = FxKit.Alpha(FxKit.Ink, 0.3f);
        private static readonly Color CorridorVisited = FxKit.Alpha(FxKit.Ink, 0.75f);
        private const float CorridorWidth = 5f;

        private static Sprite _rounded, _roundedRing;
        private static readonly Color HereColor = new Color(0.78f, 0.46f, 0.08f);
        private static readonly Dictionary<Sprite, Sprite> Stamps = new Dictionary<Sprite, Sprite>();
        private Image _halo;

        private readonly Dictionary<Vector2Int, Cell> _cells = new Dictionary<Vector2Int, Cell>();
        private readonly List<Corridor> _corridors = new List<Corridor>();
        private Vector2Int _current = new Vector2Int(int.MinValue, int.MinValue);
        private Tween _escapeBlink;
        private Tween _currentPulse;
        private int _minX, _minY;
        private bool _overview;
        private Tween _follow;

        private RectTransform Panel => (RectTransform)transform;
        private Vector2 FullSize => GridSize(map, cellSize, spacing) + Vector2.one * padding * 2f;
        private bool Windowed => windowSize.x > 0f && windowSize.y > 0f && !_overview;

        /// <summary>Size of the grid for a map (builders size the panel with it).</summary>
        public static Vector2 GridSize(FloorMapSO map, Vector2 cellSize, Vector2 spacing)
        {
            if (map == null || map.Rooms.Count == 0) return cellSize;
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (MapRoom r in map.Rooms)
            {
                minX = Mathf.Min(minX, r.Cell.x); maxX = Mathf.Max(maxX, r.Cell.x);
                minY = Mathf.Min(minY, r.Cell.y); maxY = Mathf.Max(maxY, r.Cell.y);
            }
            Vector2 step = cellSize + spacing;
            return new Vector2((maxX - minX + 1) * step.x - spacing.x, (maxY - minY + 1) * step.y - spacing.y);
        }

        private void Awake() => Build();

        private void OnEnable()
        {
            if (mapEvents != null) mapEvents.Raised += OnMapEvent;
        }

        private void OnDisable()
        {
            if (mapEvents != null) mapEvents.Raised -= OnMapEvent;
        }

        private Vector2 CellCentre(Vector2Int c)
        {
            Vector2 step = cellSize + spacing;
            return new Vector2((c.x - _minX) * step.x + cellSize.x * 0.5f, -((c.y - _minY) * step.y + cellSize.y * 0.5f));
        }

        private void Build()
        {
            if (map == null || container == null) return;
            _minX = int.MaxValue; _minY = int.MaxValue;
            foreach (MapRoom r in map.Rooms)
            {
                _minX = Mathf.Min(_minX, r.Cell.x);
                _minY = Mathf.Min(_minY, r.Cell.y);
            }
            container.sizeDelta = GridSize(map, cellSize, spacing);

            // Corridors first, so rooms draw over their ends.
            foreach (MapLink link in map.Links)
            {
                var go = new GameObject($"Corridor_{link.A.x}{link.A.y}_{link.B.x}{link.B.y}", typeof(RectTransform));
                go.transform.SetParent(container, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                Vector2 a = CellCentre(link.A), b = CellCentre(link.B);
                rt.anchoredPosition = (a + b) * 0.5f;
                bool horizontal = link.A.y == link.B.y;
                rt.sizeDelta = horizontal ? new Vector2(Mathf.Abs(a.x - b.x), CorridorWidth) : new Vector2(CorridorWidth, Mathf.Abs(a.y - b.y));
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                img.enabled = false;
                _corridors.Add(new Corridor { Link = link, Image = img });
            }

            // "You are here": a crisp ring that keeps easing out from the current room and fading
            // (the effect kit's ring wave), drawn over the rooms.
            var haloGo = new GameObject("YouAreHere", typeof(RectTransform));
            haloGo.transform.SetParent(container, false);
            _halo = haloGo.AddComponent<Image>();
            _halo.sprite = RoundedRing;
            _halo.type = Image.Type.Sliced;
            _halo.raycastTarget = false;
            _halo.color = FxKit.Alpha(HereColor, 0f);
            var hrt = _halo.rectTransform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 1f);
            hrt.sizeDelta = cellSize + Vector2.one * 6f;

            foreach (MapRoom r in map.Rooms)
            {
                var go = new GameObject($"Cell_{r.Cell.x}_{r.Cell.y}", typeof(RectTransform));
                go.transform.SetParent(container, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = CellCentre(r.Cell);
                rt.sizeDelta = cellSize;

                var frame = go.AddComponent<Image>();
                frame.sprite = Rounded;
                frame.type = Image.Type.Sliced;
                frame.raycastTarget = false;

                Image fill = Child(rt, "Fill", Rounded, 2f);
                bool special = MarkerColor(r.Kind).a > 0f;
                Image marker = null, disc = null, icon = null;
                if (special)
                {
                    // Medallion: ink (or gold) rim, coloured disc, cream stamp of the icon.
                    float m = cellSize.y + 4f;
                    marker = Child(rt, "Medallion", Circle, 0f);
                    marker.type = Image.Type.Simple;
                    var mrt = marker.rectTransform;
                    mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
                    mrt.sizeDelta = Vector2.one * m;
                    mrt.anchoredPosition = Vector2.zero;
                    disc = Child(mrt, "Disc", Circle, 2.2f);
                    disc.type = Image.Type.Simple;
                    Sprite art = IconFor(r.Kind);
                    if (art != null)
                    {
                        icon = Child(mrt, "Icon", Stamp(art), m * 0.17f);
                        icon.type = Image.Type.Simple;
                        icon.preserveAspect = true;
                    }
                }

                var cell = new Cell
                {
                    Room = r, Rect = rt, Frame = frame, Fill = fill, Marker = marker, Disc = disc, Icon = icon,
                    IconMarker = icon != null, HasMarker = special
                };
                _cells[r.Cell] = cell;
                Apply(cell);
            }

            // Container hangs from the window centre by its top-left corner; Frame() slides it.
            container.anchorMin = container.anchorMax = new Vector2(0.5f, 0.5f);
            container.pivot = new Vector2(0f, 1f);
            SetOverview(false);

            // Start room is known from the beginning.
            foreach (MapRoom r in map.Rooms) if (r.Kind == MapRoomKind.Start) Visit(r.Cell);
        }

        /// <summary>Whole map (held map key) or the small window around the current room.</summary>
        public void SetOverview(bool on)
        {
            _overview = on;
            Vector2 full = FullSize;
            Vector2 size = Windowed ? Vector2.Min(windowSize, full) : full;
            if (panelAspect > 0f)
            {
                // Grow the short side so the painted frame is never stretched; the grid stays centred.
                if (size.x / size.y < panelAspect) size.x = size.y * panelAspect;
                else size.y = size.x / panelAspect;
            }
            Panel.sizeDelta = size;
            Frame(instant: true);
        }

        // Keep the current room in the middle of the window (or the whole grid centred in overview).
        private void Frame(bool instant)
        {
            if (container == null) return;
            Vector2 grid = GridSize(map, cellSize, spacing);
            Vector2 target;
            if (!Windowed || !_cells.ContainsKey(_current)) target = new Vector2(-grid.x * 0.5f, grid.y * 0.5f);
            else
            {
                Vector2 p = CellCentre(_current);
                Vector2 half = (Panel.sizeDelta - Vector2.one * padding * 2f) * 0.5f;
                // Do not scroll past the map edges when the map is small along an axis.
                float x = grid.x <= half.x * 2f ? -grid.x * 0.5f : Mathf.Clamp(-p.x, -(grid.x - half.x), -half.x);
                float y = grid.y <= half.y * 2f ? grid.y * 0.5f : Mathf.Clamp(-p.y, half.y, grid.y - half.y);
                target = new Vector2(x, y);
            }
            _follow?.Kill();
            if (instant) container.anchoredPosition = target;
            else _follow = DOTween.To(() => container.anchoredPosition, v => container.anchoredPosition = v, target, 0.25f)
                .SetEase(Ease.OutCubic).SetTarget(container).SetLink(gameObject);
        }

        private Sprite IconFor(MapRoomKind kind)
        {
            switch (kind)
            {
                case MapRoomKind.Start: return startIcon;
                case MapRoomKind.MiniBoss: return miniBossIcon;
                case MapRoomKind.EndBoss: return endBossIcon;
                case MapRoomKind.Upgrade: return upgradeIcon;
                case MapRoomKind.Weapon: return weaponIcon;
                case MapRoomKind.Challenge: return challengeIcon;
                case MapRoomKind.Hidden: return hiddenIcon;
                default: return null;
            }
        }

        private static Image Child(RectTransform parent, string name, Sprite sprite, float inset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Medallion colour per room kind (clear = no medallion).</summary>
        private static Color MarkerColor(MapRoomKind kind)
        {
            switch (kind)
            {
                case MapRoomKind.Start: return new Color(0.3f, 0.62f, 0.52f);      // home: teal
                case MapRoomKind.MiniBoss: return new Color(0.86f, 0.3f, 0.2f);    // FxKit danger, deeper
                case MapRoomKind.EndBoss: return new Color(0.5f, 0.08f, 0.16f);    // crimson, gold rim
                case MapRoomKind.Upgrade: return new Color(0.88f, 0.62f, 0.18f);   // gold
                case MapRoomKind.Weapon: return new Color(0.24f, 0.34f, 0.58f);    // steel
                case MapRoomKind.Challenge: return new Color(0.9f, 0.45f, 0.14f);  // orange
                case MapRoomKind.Hidden: return new Color(0.5f, 0.3f, 0.72f);      // violet
                default: return new Color(0f, 0f, 0f, 0f);
            }
        }

        private static Sprite Circle => CrispCircle;

        private static Sprite _circle;

        /// <summary>Crisp filled circle (the medallion's rim and disc).</summary>
        private static Sprite CrispCircle
        {
            get
            {
                if (_circle != null) return _circle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(n * 0.5f - d));
                }
                tex.SetPixels(px);
                tex.Apply();
                return _circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        /// <summary>Hollow rounded outline, nine-sliced ("you are here").</summary>
        private static Sprite RoundedRing
        {
            get
            {
                if (_roundedRing != null) return _roundedRing;
                const int n = 32;
                const float r = 9f, w = 2.6f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, n - r), cy = Mathf.Clamp(y + 0.5f, r, n - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(r - d + 0.5f) * Mathf.Clamp01(d - (r - w) + 0.5f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
                tex.SetPixels(px);
                tex.Apply();
                return _roundedRing = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(11f, 11f, 11f, 11f));
            }
        }

        /// <summary>Rounded white tile, nine-sliced (rooms).</summary>
        private static Sprite Rounded
        {
            get
            {
                if (_rounded != null) return _rounded;
                const int n = 32;
                const float r = 8f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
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
                return _rounded = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(10f, 10f, 10f, 10f));
            }
        }

        /// <summary>
        /// The sprite's pixels, read through a RenderTexture: works for packed (atlas) and
        /// non-readable textures alike.
        /// </summary>
        private static Color[] ReadPixels(Sprite art, out int w, out int h)
        {
            Texture2D source = art.texture;
            Rect r = art.textureRect;
            w = Mathf.Max(1, Mathf.RoundToInt(r.width));
            h = Mathf.Max(1, Mathf.RoundToInt(r.height));
            if (source == null) return null;
            if (source.isReadable) return source.GetPixels((int)r.x, (int)r.y, w, h);

            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            try
            {
                var scale = new Vector2(r.width / source.width, r.height / source.height);
                var offset = new Vector2(r.x / source.width, r.y / source.height);
                Graphics.Blit(source, rt, scale, offset);
                RenderTexture.active = rt;
                var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                copy.Apply();
                Color[] px = copy.GetPixels();
                Object.Destroy(copy);
                return px;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>
        /// The icon as a cream stamp: its light parts become cream, its dark ink lines turn clear so
        /// the medallion colour shows through them (skull eyes, cracks, outlines). Needs a readable
        /// texture; falls back to the icon as drawn.
        /// </summary>
        private static Sprite Stamp(Sprite art)
        {
            if (art == null) return null;
            if (Stamps.TryGetValue(art, out Sprite cached)) return cached;
            Sprite result = art;
            Color[] src = ReadPixels(art, out int w, out int h);
            if (src != null)
            {
                var dst = new Color[src.Length];
                Color cream = FxKit.Cream;
                for (int i = 0; i < src.Length; i++)
                {
                    Color c = src[i];
                    float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.11f, 0.2f, lum));
                    dst[i] = new Color(cream.r, cream.g, cream.b, c.a * k);
                }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                tex.SetPixels(dst);
                tex.Apply();
                result = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), art.pixelsPerUnit);
            }
            Stamps[art] = result;
            return result;
        }

        private void OnMapEvent(MapEvent e)
        {
            switch (e.Type)
            {
                case MapEventType.Entered:
                    Visit(e.Cell);
                    break;
                case MapEventType.Revealed:
                    if (_cells.TryGetValue(e.Cell, out Cell hidden))
                    {
                        hidden.Revealed = true;
                        if (hidden.Visibility == Visibility.Unknown) hidden.Visibility = Visibility.Seen;
                        Apply(hidden);
                        RefreshCorridors();
                        hidden.Rect.DOPunchScale(Vector3.one * 0.5f, 0.4f, 6, 0.5f).SetLink(gameObject);
                    }
                    break;
            }
        }

        private void Visit(Vector2Int cellPos)
        {
            if (!_cells.TryGetValue(cellPos, out Cell cell)) return;
            if (cell.Room.Kind == MapRoomKind.Hidden) cell.Revealed = true;
            cell.Visibility = Visibility.Visited;

            Vector2Int previous = _current;
            _current = cellPos;
            if (_cells.TryGetValue(previous, out Cell prev)) Apply(prev);
            Apply(cell);

            // Linked neighbours become visible (hidden ones only through a broken wall).
            foreach (MapLink link in map.Links)
            {
                Vector2Int other;
                if (link.A == cellPos) other = link.B;
                else if (link.B == cellPos) other = link.A;
                else continue;
                if (!_cells.TryGetValue(other, out Cell n)) continue;
                if (n.Room.Kind == MapRoomKind.Hidden && !n.Revealed) continue;
                if (n.Visibility == Visibility.Unknown) n.Visibility = Visibility.Seen;
                Apply(n);
            }
            RefreshCorridors();
            Frame(instant: false);

            // The lit room glows and breathes so it is found at a glance.
            _currentPulse?.Kill();
            if (prev != null) prev.Rect.localScale = Vector3.one;
            cell.Rect.localScale = Vector3.one;
            if (_halo != null)
            {
                RectTransform hrt = _halo.rectTransform;
                hrt.anchoredPosition = CellCentre(cellPos);
                hrt.SetAsLastSibling();
                hrt.localScale = Vector3.one;
                _currentPulse = DOTween.Sequence().SetLink(gameObject).SetLoops(-1)
                    .Append(hrt.DOScale(1.45f, 1.1f).From(1f).SetEase(Ease.OutCubic))
                    .Join(DOTween.To(() => _halo.color.a, a => _halo.color = FxKit.Alpha(HereColor, a), 0f, 1.1f).From(1f).SetEase(Ease.InQuad))
                    .AppendInterval(0.25f);
            }
            cell.Rect.DOPunchScale(Vector3.one * 0.18f, 0.35f, 6, 0.5f).SetLink(gameObject);
        }

        private static bool Shown(Cell c) =>
            c.Visibility != Visibility.Unknown && !(c.Room.Kind == MapRoomKind.Hidden && !c.Revealed);

        private void RefreshCorridors()
        {
            foreach (Corridor k in _corridors)
            {
                if (!_cells.TryGetValue(k.Link.A, out Cell a) || !_cells.TryGetValue(k.Link.B, out Cell b)) continue;
                bool show = Shown(a) && Shown(b);
                k.Image.enabled = show;
                if (!show) continue;
                bool walked = a.Visibility == Visibility.Visited && b.Visibility == Visibility.Visited;
                k.Image.color = walked ? CorridorVisited : CorridorSeen;
            }
        }

        private void Apply(Cell cell)
        {
            bool show = Shown(cell);
            cell.Frame.enabled = show;
            cell.Fill.enabled = show;
            if (cell.Marker != null) cell.Marker.gameObject.SetActive(show);
            if (!show) return;

            bool current = cell.Room.Cell == _current;
            bool visited = cell.Visibility == Visibility.Visited;
            cell.Fill.color = current ? FxKit.Gold : visited ? VisitedFill : SeenFill;
            cell.Frame.color = current || visited ? VisitedFrame : SeenFrame;
            if (cell.HasMarker)
            {
                // Rooms not walked yet show their medallion faded, as if pencilled in.
                bool known = visited || current;
                Color kind = MarkerColor(cell.Room.Kind);
                Color washed = Color.Lerp(kind, new Color(0.55f, 0.48f, 0.4f), 0.55f);
                float a = known ? 1f : 0.8f;
                // Rim: gold where you stand (and always on the final boss), ink otherwise.
                cell.Marker.color = FxKit.Alpha(current || cell.Room.Kind == MapRoomKind.EndBoss ? FxKit.Gold : FxKit.Ink, a);
                cell.Marker.rectTransform.sizeDelta = Vector2.one * (cellSize.y + (current ? 8f : 4f));
                cell.Disc.color = FxKit.Alpha(known ? kind : washed, a);
                if (cell.Icon != null) cell.Icon.color = new Color(1f, 1f, 1f, known ? 1f : 0.75f);
            }
            cell.Rect.SetAsLastSibling(); // shown rooms over corridors
        }

        /// <summary>Escape: make the way home obvious.</summary>
        public void BlinkStart(bool on)
        {
            _escapeBlink?.Kill();
            foreach (Cell c in _cells.Values)
            {
                if (c.Room.Kind != MapRoomKind.Start) continue;
                if (!on)
                {
                    c.Marker.transform.localScale = Vector3.one;
                    return;
                }
                _escapeBlink = c.Marker.transform.DOScale(1.6f, 0.35f).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
            }
        }
    }
}
