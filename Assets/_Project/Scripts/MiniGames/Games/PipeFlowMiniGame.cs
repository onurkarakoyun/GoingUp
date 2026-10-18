using System.Collections.Generic;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Pipe grid: click a tile to turn it 90°. Water enters the left edge of the middle row;
    /// connect it to the lit outlet on the right edge. A fresh solvable layout is generated on
    /// every activation (a random path, then every tile spun). Parts = tiles, row-major.
    /// </summary>
    public sealed class PipeFlowMiniGame : WorldMiniGameBase
    {
        private const int N = 1, E = 2, S = 4, W = 8;

        // Grid coordinates: x right, y down.
        private static readonly (int bit, Vector2Int d, int back)[] Neighbours =
        {
            (N, new Vector2Int(0, -1), S), (E, new Vector2Int(1, 0), W), (S, new Vector2Int(0, 1), N), (W, new Vector2Int(-1, 0), E)
        };

        [SerializeField, Min(2)] private int size = 3;
        [SerializeField] private Sprite straightSprite;
        [SerializeField] private Sprite cornerSprite;
        [Tooltip("One outlet marker per row on the right edge; only the active one is shown.")]
        [SerializeField] private SpriteRenderer[] outlets = new SpriteRenderer[0];
        [SerializeField] private Color dryColor = new Color(0.55f, 0.55f, 0.6f);
        [SerializeField] private Color wetColor = new Color(0.35f, 0.8f, 1f);

        private bool[] _corner;
        private int[] _rotation;
        private int _inRow;
        private int _outRow;

        protected override void Awake()
        {
            base.Awake();
            _corner = new bool[size * size];
            _rotation = new int[size * size];
            _inRow = size / 2;
            foreach (SpriteRenderer o in outlets) if (o != null) o.enabled = false;
        }

        protected override void OnActivated()
        {
            List<Vector2Int> path = RandomPath();
            _outRow = path[path.Count - 1].y;
            var onPath = new HashSet<int>();

            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int c = path[i];
                Vector2Int prev = i == 0 ? c + Vector2Int.left : path[i - 1];
                Vector2Int next = i == path.Count - 1 ? c + Vector2Int.right : path[i + 1];
                int need = Dir(c, prev) | Dir(c, next);
                _corner[Idx(c)] = need != (E | W) && need != (N | S);
                onPath.Add(Idx(c));
            }
            for (int i = 0; i < _corner.Length; i++)
            {
                if (!onPath.Contains(i)) _corner[i] = Random.value < 0.5f;
                _rotation[i] = Random.Range(0, 4);
            }
            if (IsConnected()) _rotation[Idx(path[0])] = (_rotation[Idx(path[0])] + 1) % 4; // never start solved

            for (int i = 0; i < outlets.Length; i++) if (outlets[i] != null) outlets[i].enabled = i == _outRow;
            RefreshAll();
        }

        protected override void OnPartClicked(MiniGamePart part)
        {
            int i = part.Index;
            _rotation[i] = (_rotation[i] + 1) % 4;
            RefreshAll();
            if (IsConnected()) Complete();
        }

        // ------------------------------------------------------------------ grid

        private int Idx(Vector2Int c) => c.y * size + c.x;

        private static int Dir(Vector2Int from, Vector2Int to)
        {
            Vector2Int d = to - from;
            if (d.x > 0) return E;
            if (d.x < 0) return W;
            return d.y > 0 ? S : N;
        }

        private int Openings(int i)
        {
            int mask = _corner[i] ? (N | E) : (E | W);
            for (int r = 0; r < _rotation[i]; r++) mask = ((mask << 1) | (mask >> 3)) & 0xF; // clockwise
            return mask;
        }

        private List<Vector2Int> RandomPath()
        {
            for (int attempt = 0; attempt < 50; attempt++)
            {
                var path = new List<Vector2Int> { new Vector2Int(0, _inRow) };
                var used = new HashSet<Vector2Int>(path);
                while (path.Count < size * size)
                {
                    Vector2Int c = path[path.Count - 1];
                    if (c.x == size - 1 && (path.Count >= size + 1 || Random.value < 0.35f)) return path;
                    var options = new List<Vector2Int>();
                    foreach ((int _, Vector2Int d, int __) in Neighbours)
                    {
                        Vector2Int n = c + d;
                        if (n.x < 0 || n.y < 0 || n.x >= size || n.y >= size || used.Contains(n)) continue;
                        options.Add(n);
                    }
                    if (options.Count == 0) break;
                    Vector2Int pick = options[Random.Range(0, options.Count)];
                    path.Add(pick);
                    used.Add(pick);
                }
                if (path[path.Count - 1].x == size - 1) return path;
            }
            var straight = new List<Vector2Int>();
            for (int x = 0; x < size; x++) straight.Add(new Vector2Int(x, _inRow));
            return straight;
        }

        /// <summary>Floods from the inlet into <paramref name="wet"/>; true if the outlet is reached.</summary>
        private bool Flood(HashSet<int> wet)
        {
            var start = new Vector2Int(0, _inRow);
            if ((Openings(Idx(start)) & W) == 0) return false;
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            wet.Add(Idx(start));
            bool reached = false;
            while (queue.Count > 0)
            {
                Vector2Int c = queue.Dequeue();
                int open = Openings(Idx(c));
                if (c.x == size - 1 && c.y == _outRow && (open & E) != 0) reached = true;
                foreach ((int bit, Vector2Int d, int back) in Neighbours)
                {
                    if ((open & bit) == 0) continue;
                    Vector2Int n = c + d;
                    if (n.x < 0 || n.y < 0 || n.x >= size || n.y >= size) continue;
                    int ni = Idx(n);
                    if (wet.Contains(ni) || (Openings(ni) & back) == 0) continue;
                    wet.Add(ni);
                    queue.Enqueue(n);
                }
            }
            return reached;
        }

        private bool IsConnected() => Flood(new HashSet<int>());

        private void RefreshAll()
        {
            var wet = new HashSet<int>();
            Flood(wet);
            for (int i = 0; i < parts.Length && i < _corner.Length; i++)
            {
                MiniGamePart p = parts[i];
                if (p == null || p.Visual == null) continue;
                p.Visual.sprite = _corner[i] ? cornerSprite : straightSprite;
                p.Visual.transform.localRotation = Quaternion.Euler(0f, 0f, -90f * _rotation[i]);
                Tint(p.Visual, wet.Contains(i) ? wetColor : dryColor, 0.08f);
            }
        }
    }
}
