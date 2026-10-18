using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Map;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Isaac-style minimap. Rooms appear once seen (visited, or linked to a visited room);
    /// hidden rooms only after their wall breaks. Current room is bright; special rooms show
    /// a colored marker. During the escape the start room blinks.
    /// </summary>
    public sealed class MinimapHUD : MonoBehaviour
    {
        private enum Visibility { Unknown, Seen, Visited }

        private sealed class Cell
        {
            public MapRoom Room;
            public Image Frame;
            public Image Fill;
            public Image Marker;
            public Visibility Visibility;
            public bool Revealed; // hidden rooms
        }

        [SerializeField] private FloorMapSO map;
        [SerializeField] private MapEventChannelSO mapEvents;
        [SerializeField] private RectTransform container;
        [SerializeField] private Sprite cellSprite;
        [SerializeField] private Sprite markerSprite;
        [SerializeField] private Vector2 cellSize = new Vector2(26f, 18f);
        [SerializeField] private Vector2 spacing = new Vector2(4f, 4f);

        [Header("Colors")]
        [SerializeField] private Color seenFill = new Color(0.3f, 0.27f, 0.24f, 0.9f);
        [SerializeField] private Color visitedFill = new Color(0.62f, 0.58f, 0.52f, 0.95f);
        [SerializeField] private Color currentFill = new Color(0.95f, 0.92f, 0.85f, 1f);
        [SerializeField] private Color frameColor = new Color(0.05f, 0.04f, 0.04f, 0.9f);

        private readonly Dictionary<Vector2Int, Cell> _cells = new Dictionary<Vector2Int, Cell>();
        private Vector2Int _current = new Vector2Int(int.MinValue, int.MinValue);
        private Tween _escapeBlink;

        private void Awake() => Build();

        private void OnEnable()
        {
            if (mapEvents != null) mapEvents.Raised += OnMapEvent;
        }

        private void OnDisable()
        {
            if (mapEvents != null) mapEvents.Raised -= OnMapEvent;
        }

        private void Build()
        {
            if (map == null || container == null) return;
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (MapRoom r in map.Rooms)
            {
                minX = Mathf.Min(minX, r.Cell.x); maxX = Mathf.Max(maxX, r.Cell.x);
                minY = Mathf.Min(minY, r.Cell.y); maxY = Mathf.Max(maxY, r.Cell.y);
            }
            Vector2 step = cellSize + spacing;
            container.sizeDelta = new Vector2((maxX - minX + 1) * step.x, (maxY - minY + 1) * step.y);

            foreach (MapRoom r in map.Rooms)
            {
                var go = new GameObject($"Cell_{r.Cell.x}_{r.Cell.y}", typeof(RectTransform));
                go.transform.SetParent(container, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2((r.Cell.x - minX) * step.x, -(r.Cell.y - minY) * step.y);
                rt.sizeDelta = cellSize;

                var frame = go.AddComponent<Image>();
                frame.sprite = cellSprite;
                frame.type = Image.Type.Sliced;
                frame.color = frameColor;
                frame.raycastTarget = false;

                Image fill = Child(rt, "Fill", cellSprite, 2f);
                Image marker = Child(rt, "Marker", markerSprite, 0f);
                marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                marker.rectTransform.sizeDelta = Vector2.one * Mathf.Min(cellSize.x, cellSize.y) * 0.62f;
                marker.color = MarkerColor(r.Kind);
                marker.enabled = MarkerColor(r.Kind).a > 0f;

                var cell = new Cell { Room = r, Frame = frame, Fill = fill, Marker = marker };
                _cells[r.Cell] = cell;
                Apply(cell);
            }

            // Start room is known from the beginning.
            foreach (MapRoom r in map.Rooms) if (r.Kind == MapRoomKind.Start) Visit(r.Cell);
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
                        hidden.Frame.transform.DOPunchScale(Vector3.one * 0.5f, 0.4f, 6, 0.5f).SetLink(gameObject);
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
        }

        private void Apply(Cell cell)
        {
            bool hiddenUnrevealed = cell.Room.Kind == MapRoomKind.Hidden && !cell.Revealed;
            bool show = cell.Visibility != Visibility.Unknown && !hiddenUnrevealed;
            cell.Frame.enabled = show;
            cell.Fill.enabled = show;
            cell.Marker.enabled = show && MarkerColor(cell.Room.Kind).a > 0f;
            if (!show) return;

            bool current = cell.Room.Cell == _current;
            cell.Fill.color = current ? currentFill : cell.Visibility == Visibility.Visited ? visitedFill : seenFill;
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
