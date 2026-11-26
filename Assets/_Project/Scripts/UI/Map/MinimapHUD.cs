using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Map;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Isaac-style minimap. Rooms appear once seen (visited, or linked to a visited room);
    /// hidden rooms only after their wall breaks. Linked rooms are joined by short corridors,
    /// the current room is lit, special rooms carry a painted icon. During the escape the
    /// elevator room pulses.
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
            public Image Marker;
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
        [SerializeField] private Sprite cellSprite;
        [SerializeField] private Sprite markerSprite;
        [SerializeField] private Vector2 cellSize = new Vector2(36f, 26f);
        [SerializeField] private Vector2 spacing = new Vector2(10f, 10f);
        [SerializeField, Min(1f)] private float corridorWidth = 5f;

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

        [Header("Colors")]
        [SerializeField] private Color seenFill = new Color(0.1f, 0.085f, 0.075f, 0.9f);
        [SerializeField] private Color visitedFill = new Color(0.34f, 0.26f, 0.18f, 0.96f);
        [SerializeField] private Color currentFill = new Color(0.98f, 0.82f, 0.5f, 1f);
        [SerializeField] private Color seenFrame = new Color(0.45f, 0.37f, 0.26f, 0.75f);
        [SerializeField] private Color visitedFrame = new Color(0.78f, 0.62f, 0.36f, 1f);
        [SerializeField] private Color currentFrame = new Color(1f, 0.95f, 0.8f, 1f);
        [SerializeField] private Color corridorSeen = new Color(0.4f, 0.33f, 0.24f, 0.7f);
        [SerializeField] private Color corridorVisited = new Color(0.74f, 0.6f, 0.36f, 0.95f);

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
                rt.sizeDelta = horizontal ? new Vector2(Mathf.Abs(a.x - b.x), corridorWidth) : new Vector2(corridorWidth, Mathf.Abs(a.y - b.y));
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                img.enabled = false;
                _corridors.Add(new Corridor { Link = link, Image = img });
            }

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
                frame.sprite = cellSprite;
                frame.type = Image.Type.Sliced;
                frame.raycastTarget = false;

                Image fill = Child(rt, "Fill", cellSprite, 2.5f);
                Image marker = Child(rt, "Marker", null, 0f);
                var mrt = marker.rectTransform;
                mrt.anchorMin = mrt.anchorMax = new Vector2(0.5f, 0.5f);
                Sprite icon = IconFor(r.Kind);
                marker.type = Image.Type.Simple;
                if (icon != null)
                {
                    marker.sprite = icon;
                    marker.preserveAspect = true;
                    marker.color = Color.white;
                    mrt.sizeDelta = Vector2.one * (cellSize.y + 6f); // icons may overhang the cell a little
                }
                else
                {
                    marker.sprite = markerSprite;
                    marker.color = MarkerColor(r.Kind);
                    mrt.sizeDelta = Vector2.one * Mathf.Min(cellSize.x, cellSize.y) * 0.5f;
                }
                mrt.anchoredPosition = Vector2.zero;

                var cell = new Cell
                {
                    Room = r, Rect = rt, Frame = frame, Fill = fill, Marker = marker,
                    IconMarker = icon != null, HasMarker = icon != null || MarkerColor(r.Kind).a > 0f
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

        private static Color MarkerColor(MapRoomKind kind)
        {
            switch (kind)
            {
                case MapRoomKind.Start: return new Color(0.35f, 0.9f, 0.45f);
                case MapRoomKind.MiniBoss: return new Color(0.95f, 0.3f, 0.25f);
                case MapRoomKind.EndBoss: return new Color(0.7f, 0.05f, 0.1f);
                case MapRoomKind.Upgrade: return new Color(1f, 0.82f, 0.25f);
                case MapRoomKind.Weapon: return new Color(0.4f, 0.85f, 1f);
                case MapRoomKind.Challenge: return new Color(1f, 0.5f, 0.15f);
                case MapRoomKind.Hidden: return new Color(0.7f, 0.45f, 1f);
                default: return new Color(0f, 0f, 0f, 0f);
            }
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

            // The lit room breathes a little so it is found at a glance.
            _currentPulse?.Kill();
            if (prev != null) prev.Rect.localScale = Vector3.one;
            cell.Rect.localScale = Vector3.one;
            _currentPulse = cell.Rect.DOScale(1.1f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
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
                k.Image.color = walked ? corridorVisited : corridorSeen;
            }
        }

        private void Apply(Cell cell)
        {
            bool show = Shown(cell);
            cell.Frame.enabled = show;
            cell.Fill.enabled = show;
            cell.Marker.enabled = show && cell.HasMarker;
            if (!show) return;

            bool current = cell.Room.Cell == _current;
            bool visited = cell.Visibility == Visibility.Visited;
            cell.Fill.color = current ? currentFill : visited ? visitedFill : seenFill;
            cell.Frame.color = current ? currentFrame : visited ? visitedFrame : seenFrame;
            if (cell.IconMarker) cell.Marker.color = visited || current ? Color.white : new Color(0.75f, 0.7f, 0.65f, 0.85f);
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
