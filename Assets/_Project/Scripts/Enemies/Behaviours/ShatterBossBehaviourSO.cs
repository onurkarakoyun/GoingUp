using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// "The Shatterling": a body built from loose cubes. It never shoots and always clings to the
    /// left or right edge of its room. After a rest it trembles, then comes apart cube by cube:
    /// each cube flies on its own smooth arc to the opposite edge and snaps into place there, so
    /// the body rebuilds itself on the other side (front cubes leave first, the wall side fills
    /// first). The flying cubes are its weapon. It can only be hurt while assembled. Below half
    /// health the cubes fly faster on wilder arcs and it rests less.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Shatter Boss", fileName = "Behaviour_ShatterBoss")]
    public sealed class ShatterBossBehaviourSO : EnemyBehaviourSO
    {
        [Header("Body ('#' cube, 'o' eye cube; drawn facing LEFT, mirrored on the left edge)")]
        public string[] Shape =
        {
            "####",
            ".o##",
            "..##",
            "..##",
            ".###",
            ".###"
        };
        [Min(0.1f)] public float CellSize = 0.5f;
        public Sprite CubeSprite;
        public Sprite EyeSprite;
        public Color CubeColor = new Color(0.78f, 0.9f, 1f);

        [Header("Arena (relative to where the boss was placed)")]
        [Min(1f)] public float EdgeOffset = 7f;
        [Min(0.5f)] public float LaneHalfHeight = 2.6f;
        [Min(0f)] public float DriftSpeed = 0.9f;

        [Header("Timing")]
        [Min(0f)] public float IntroDelay = 1.2f;
        [Min(0.2f)] public float RestSeconds = 2.4f;
        [Min(0.1f)] public float TelegraphSeconds = 0.7f;
        [Min(0.2f)] public float CubeTravelSeconds = 1.25f;
        [Min(0f)] public float CubeStagger = 0.07f;
        [Min(0f)] public float ArcHeight = 2.2f;

        [Header("Flying cubes")]
        [Min(0f)] public float CubeDamage = 12f;
        [Min(0f)] public float CubeKnockback = 5f;

        [Header("Enrage")]
        [Range(0f, 1f)] public float EnrageHealthFraction = 0.5f;
        [Range(0.2f, 1f)] public float EnrageRestScale = 0.6f;
        [Range(0.3f, 1f)] public float EnrageTravelScale = 0.75f;
        [Min(1f)] public float EnrageArcScale = 1.5f;

        [Header("Path warning")]
        [Tooltip("Faint arcs showing where each cube will fly, drawn during the telegraph.")]
        public Material PathMaterial;
        public Color PathColor = new Color(0.55f, 0.9f, 1f, 0.28f);
        [Min(0.01f)] public float PathWidth = 0.09f;

        [Header("Feedback")]
        public Color TelegraphColor = new Color(0.45f, 0.95f, 1f);
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest BurstShake = new CameraShakeRequest(0.2f, 0.15f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Intro, Rest, Telegraph, Travelling }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly ShatterBossBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly Rigidbody2D _body;
            private readonly List<Collider2D> _colliders = new List<Collider2D>();
            private readonly Transform _root;   // cubes live under the Body transform
            private readonly List<ShatterCube> _cubes = new List<ShatterCube>();
            private readonly List<Vector2Int> _cells = new List<Vector2Int>(); // shape cell of each cube (x,y in drawing)
            private readonly Vector2 _anchor;
            private readonly int _w, _h;
            private Phase _phase = Phase.Intro;
            private float _phaseEnds;
            private int _side = 1;            // +1 right edge, -1 left edge
            private int _inFlight;
            private bool _enraged;

            // Flight plan, made when the telegraph starts so the paths can be shown in advance.
            private struct Flight
            {
                public int Cube;
                public Vector2Int Slot;
                public Vector2 End;
                public float Bend, Delay, Spin;
            }
            private readonly List<Flight> _plan = new List<Flight>();
            private readonly List<LineRenderer> _paths = new List<LineRenderer>();
            private Vector2 _planTo;
            private const int PathPoints = 18;

            public Runtime(ShatterBossBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _body = owner.GetComponent<Rigidbody2D>();
                _anchor = owner.transform.position;
                _phaseEnds = Time.time + cfg.IntroDelay;
                owner.Motor.SetImmovable(true);

                _h = cfg.Shape.Length;
                _w = 0;
                foreach (string row in cfg.Shape) _w = Mathf.Max(_w, row.Length);

                // The single body sprite is replaced by the cube cluster.
                _root = owner.Body != null ? owner.Body.transform : owner.transform;
                if (owner.Body != null) owner.Body.sprite = null;

                // Hit box covering the whole cluster (in addition to the small round body collider).
                var box = owner.gameObject.AddComponent<BoxCollider2D>();
                float s = owner.transform.lossyScale.x;
                box.size = new Vector2(_w, _h) * cfg.CellSize / Mathf.Max(0.01f, s);
                _colliders.AddRange(owner.GetComponents<Collider2D>());

                // Start on the right edge.
                Vector2 start = new Vector2(_anchor.x + _cfg.EdgeOffset, _anchor.y);
                if (_body != null) _body.position = start;
                owner.transform.position = start;

                BuildCubes();
                PlaceCubesAtRest(_side);
                SetAssembled(true);
                if (owner.Shadow != null)
                {
                    Transform st = owner.Shadow.transform;
                    Vector3 rs = owner.transform.lossyScale;
                    st.localPosition = new Vector3(0f, -(_h * cfg.CellSize * 0.5f + 0.02f) / Mathf.Max(0.01f, rs.y), 0f);
                    st.localScale = new Vector3(_w * cfg.CellSize * 1.15f / Mathf.Max(0.01f, rs.x), 0.45f / Mathf.Max(0.01f, rs.y), 1f);
                }

                owner.Health.Damaged += OnDamaged;
                owner.Died += OnOwnerDied;
            }

            private bool Enraged
            {
                get
                {
                    if (_enraged) return true;
                    Health h = _owner.Health;
                    _enraged = h != null && h.Current <= h.Max * _cfg.EnrageHealthFraction;
                    return _enraged;
                }
            }

            public void Tick(float dt)
            {
                _owner.Motor.Stop();
                switch (_phase)
                {
                    case Phase.Intro:
                        if (Time.time >= _phaseEnds) BeginRest();
                        break;
                    case Phase.Rest:
                        Drift(dt);
                        if (Time.time >= _phaseEnds) BeginTelegraph();
                        break;
                    case Phase.Telegraph:
                        if (Time.time >= _phaseEnds) Shatter();
                        break;
                    case Phase.Travelling:
                        if (_inFlight == 0) Reassembled();
                        break;
                }
            }

            public void OnStunned() { }
            public void OnCollision(Collision2D collision) { }

            // ---------------------------------------------------------- cubes

            private void BuildCubes()
            {
                int order = _owner.Body != null ? _owner.Body.sortingOrder : 10;
                for (int y = 0; y < _h; y++)
                {
                    string row = _cfg.Shape[y];
                    for (int x = 0; x < row.Length; x++)
                    {
                        char ch = row[x];
                        if (ch != '#' && ch != 'o') continue;
                        var go = new GameObject("Cube");
                        go.transform.SetParent(_root, false);
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = ch == 'o' && _cfg.EyeSprite != null ? _cfg.EyeSprite : _cfg.CubeSprite;
                        sr.color = _cfg.CubeColor;
                        sr.sortingOrder = order + (ch == 'o' ? 1 : 0);
                        go.AddComponent<BoxCollider2D>().size = Vector2.one * 0.9f;
                        go.AddComponent<Rigidbody2D>();
                        _cubes.Add(go.AddComponent<ShatterCube>());
                        _cells.Add(new Vector2Int(x, y));
                    }
                }
                SetWorldCubeScale();
            }

            private void SetWorldCubeScale()
            {
                foreach (ShatterCube c in _cubes)
                {
                    Transform t = c.transform;
                    Vector3 parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
                    t.localScale = new Vector3(_cfg.CellSize / Mathf.Max(0.01f, parent.x), _cfg.CellSize / Mathf.Max(0.01f, parent.y), 1f);
                }
            }

            /// <summary>World offset of a shape cell from the body centre on the given edge.</summary>
            private Vector2 CellOffset(Vector2Int cell, int side)
            {
                // The drawing faces left (toward the room) for the right edge; mirror on the left.
                float cx = cell.x - (_w - 1) * 0.5f;
                if (side < 0) cx = -cx;
                float cy = (_h - 1) * 0.5f - cell.y;
                return new Vector2(cx, cy) * _cfg.CellSize;
            }

            private void PlaceCubesAtRest(int side)
            {
                for (int i = 0; i < _cubes.Count; i++)
                {
                    Transform t = _cubes[i].transform;
                    t.SetParent(_root, false);
                    SetWorldCubeScaleOne(t);
                    t.position = (Vector2)_root.position + CellOffset(_cells[i], side);
                    t.rotation = Quaternion.identity;
                    _cubes[i].Disarm();
                }
            }

            // ---------------------------------------------------------- phases

            private void BeginRest()
            {
                _phase = Phase.Rest;
                _phaseEnds = Time.time + _cfg.RestSeconds * (Enraged ? _cfg.EnrageRestScale : 1f);
            }

            private void Drift(float dt)
            {
                Transform target = _owner.Target;
                if (target == null || _body == null) return;
                float y = Mathf.MoveTowards(_body.position.y, target.position.y, _cfg.DriftSpeed * dt);
                y = ClampY(y);
                _body.MovePosition(new Vector2(_body.position.x, y));
            }

            private float ClampY(float y) => Mathf.Clamp(y, _anchor.y - _cfg.LaneHalfHeight, _anchor.y + _cfg.LaneHalfHeight);

            private void BeginTelegraph()
            {
                _phase = Phase.Telegraph;
                _phaseEnds = Time.time + _cfg.TelegraphSeconds;
                PlanFlights();
                ShowPaths();
                foreach (ShatterCube c in _cubes)
                {
                    Transform t = c.transform;
                    t.DOKill(true);
                    t.DOShakePosition(_cfg.TelegraphSeconds, 0.07f, 30, 90f, false, false).SetLink(_owner.gameObject);
                    SpriteRenderer sr = c.Renderer;
                    sr.DOKill();
                    DOTween.To(() => sr.color, col => sr.color = col, _cfg.TelegraphColor, _cfg.TelegraphSeconds * 0.8f).SetTarget(sr).SetLink(_owner.gameObject);
                }
            }

            /// <summary>
            /// Decide where every cube goes: departure order front-first, arrival slots wall-side
            /// first, each with its own arc, delay and spin.
            /// </summary>
            private void PlanFlights()
            {
                _plan.Clear();
                int newSide = -_side;
                float toX = _anchor.x + newSide * _cfg.EdgeOffset;
                _planTo = new Vector2(toX, PickDestinationY(toX));

                var leave = new List<int>();
                for (int i = 0; i < _cubes.Count; i++) leave.Add(i);
                float dir = Mathf.Sign(newSide - _side); // < 0 when moving left
                leave.Sort((a, b) =>
                {
                    int cmp = (CellOffset(_cells[b], _side).x * dir).CompareTo(CellOffset(_cells[a], _side).x * dir);
                    return cmp != 0 ? cmp : _cells[a].y.CompareTo(_cells[b].y);
                });
                var arrive = new List<int>(leave);
                arrive.Sort((a, b) =>
                {
                    int cmp = (CellOffset(_cells[b], newSide).x * dir).CompareTo(CellOffset(_cells[a], newSide).x * dir);
                    return cmp != 0 ? cmp : _cells[a].y.CompareTo(_cells[b].y);
                });

                float arc = _cfg.ArcHeight * (Enraged ? _cfg.EnrageArcScale : 1f);
                for (int k = 0; k < leave.Count; k++)
                {
                    Vector2Int slot = _cells[arrive[k]];
                    _plan.Add(new Flight
                    {
                        Cube = leave[k],
                        Slot = slot,
                        End = _planTo + CellOffset(slot, newSide),
                        Bend = Random.Range(-arc, arc),
                        Delay = k * _cfg.CubeStagger + Random.Range(0f, _cfg.CubeStagger * 0.5f),
                        Spin = Random.Range(180f, 420f) * (Random.value < 0.5f ? -1f : 1f)
                    });
                }
            }

            private static Vector2 ArcPoint(Vector2 start, Vector2 end, float bend, float p)
            {
                Vector2 pos = Vector2.Lerp(start, end, p);
                pos.y += Mathf.Sin(p * Mathf.PI) * bend;
                return pos;
            }

            /// <summary>Faint arcs from each cube to its future slot, fading in over the telegraph.</summary>
            private void ShowPaths()
            {
                if (_cfg.PathMaterial == null) return;
                while (_paths.Count < _plan.Count)
                {
                    var go = new GameObject("ShatterPath");
                    var lr = go.AddComponent<LineRenderer>();
                    lr.sharedMaterial = _cfg.PathMaterial;
                    lr.useWorldSpace = true;
                    lr.positionCount = PathPoints;
                    lr.numCapVertices = 2;
                    lr.sortingOrder = 2;
                    _paths.Add(lr);
                }
                for (int i = 0; i < _paths.Count; i++)
                {
                    LineRenderer lr = _paths[i];
                    bool on = i < _plan.Count;
                    lr.gameObject.SetActive(on);
                    if (!on) continue;
                    Flight f = _plan[i];
                    Vector2 start = _cubes[f.Cube].transform.position;
                    for (int j = 0; j < PathPoints; j++) lr.SetPosition(j, ArcPoint(start, f.End, f.Bend, j / (PathPoints - 1f)));
                    lr.startWidth = lr.endWidth = _cfg.PathWidth;
                    Color c = _cfg.PathColor;
                    SetLineColor(lr, new Color(c.r, c.g, c.b, 0f));
                    float d = _cfg.TelegraphSeconds * 0.7f;
                    DOTween.To(() => 0f, a => SetLineColor(lr, new Color(c.r, c.g, c.b, a)), c.a, d)
                        .SetTarget(lr).SetLink(_owner.gameObject);
                }
            }

            private void HidePaths(float seconds)
            {
                foreach (LineRenderer lr in _paths)
                {
                    if (lr == null || !lr.gameObject.activeSelf) continue;
                    DOTween.Kill(lr);
                    Color c = lr.startColor;
                    DOTween.To(() => c.a, a => SetLineColor(lr, new Color(c.r, c.g, c.b, a)), 0f, seconds)
                        .SetTarget(lr).SetLink(_owner.gameObject)
                        .OnComplete(() => { if (lr != null) lr.gameObject.SetActive(false); });
                }
            }

            private static void SetLineColor(LineRenderer lr, Color c)
            {
                if (lr == null) return;
                lr.startColor = lr.endColor = c;
            }

            /// <summary>Come apart: every cube flies on its own to its planned slot on the other edge.</summary>
            private void Shatter()
            {
                _phase = Phase.Travelling;
                SetAssembled(false);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.BurstShake);

                int newSide = -_side;
                foreach (ShatterCube c in _cubes) c.transform.SetParent(null, true);
                if (_body != null) _body.position = _planTo;
                _owner.transform.position = _planTo;

                float travel = _cfg.CubeTravelSeconds * (Enraged ? _cfg.EnrageTravelScale : 1f);
                var newCells = new Vector2Int[_cubes.Count];
                _inFlight = _cubes.Count;
                foreach (Flight f in _plan)
                {
                    newCells[f.Cube] = f.Slot;
                    ShatterCube cube = _cubes[f.Cube];
                    Fly(cube, cube.transform.position, f.End, f.Bend, f.Spin, travel, f.Delay);
                }
                for (int i = 0; i < _cubes.Count; i++) _cells[i] = newCells[i];
                _side = newSide;
                HidePaths(travel * 0.8f + (_plan.Count > 0 ? _plan[_plan.Count - 1].Delay : 0f));
            }

            private void Fly(ShatterCube cube, Vector2 start, Vector2 end, float bend, float spin, float duration, float delay)
            {
                Transform t = cube.transform;
                t.DOKill();
                cube.Renderer.DOKill();
                cube.Renderer.color = _cfg.CubeColor;
                DOTween.Sequence()
                    .AppendInterval(delay)
                    .AppendCallback(() => cube.Arm(_cfg.CubeDamage, _cfg.CubeKnockback, _owner.gameObject))
                    .Append(DOTween.To(() => 0f, p =>
                    {
                        t.position = ArcPoint(start, end, bend, p);
                        t.rotation = Quaternion.Euler(0f, 0f, spin * Mathf.Sin(p * Mathf.PI));
                    }, 1f, duration).SetEase(Ease.InOutSine))
                    .AppendCallback(() =>
                    {
                        cube.Disarm();
                        t.rotation = Quaternion.identity;
                        t.SetParent(_root, true);
                        SetWorldCubeScaleOne(t);
                        t.DOPunchScale(t.localScale * 0.3f, 0.18f, 6, 0.5f).SetLink(_owner.gameObject);
                        _inFlight--;
                    })
                    .SetLink(_owner.gameObject);
            }

            private void SetWorldCubeScaleOne(Transform t)
            {
                Vector3 parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
                t.localScale = new Vector3(_cfg.CellSize / Mathf.Max(0.01f, parent.x), _cfg.CellSize / Mathf.Max(0.01f, parent.y), 1f);
            }

            private float PickDestinationY(float x)
            {
                Transform target = _owner.Target;
                if (target == null) return _anchor.y;
                float y = ClampY(target.position.y + Random.Range(-1.2f, 1.2f));
                // Don't rebuild right on top of a player hugging that wall.
                float halfW = _w * _cfg.CellSize * 0.5f + 0.6f, halfH = _h * _cfg.CellSize * 0.5f + 0.6f;
                Vector2 p = target.position;
                if (Mathf.Abs(p.x - x) < halfW && Mathf.Abs(p.y - y) < halfH)
                    y = ClampY(p.y > _anchor.y ? p.y - halfH * 2f : p.y + halfH * 2f);
                return y;
            }

            private void Reassembled()
            {
                PlaceCubesAtRest(_side); // snap exactly into the grid
                SetAssembled(true);
                BeginRest();
            }

            private void SetAssembled(bool on)
            {
                foreach (Collider2D c in _colliders) if (c != null) c.enabled = on;
                if (_owner.Shadow != null) _owner.Shadow.enabled = on;
            }

            // ---------------------------------------------------------- feedback / cleanup

            private void OnDamaged(DamageInfo info, float applied)
            {
                foreach (ShatterCube c in _cubes)
                {
                    if (c == null) continue;
                    SpriteRenderer sr = c.Renderer;
                    sr.DOKill();
                    sr.color = Color.white;
                    DOTween.To(() => sr.color, col => sr.color = col, _cfg.CubeColor, 0.12f).SetDelay(0.05f).SetTarget(sr).SetLink(_owner.gameObject);
                }
            }

            private void OnOwnerDied(EnemyBase _)
            {
                _owner.Health.Damaged -= OnDamaged;
                foreach (LineRenderer lr in _paths) if (lr != null) Object.Destroy(lr.gameObject);
                _paths.Clear();
                // Cubes still in the air would be orphaned: pull them back into the body.
                foreach (ShatterCube c in _cubes)
                {
                    if (c == null) continue;
                    c.transform.DOKill();
                    c.Disarm();
                    if (c.transform.parent != _root) Object.Destroy(c.gameObject);
                }
            }
        }
    }
}
