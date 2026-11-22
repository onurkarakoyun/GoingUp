using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Chess room: push both pieces onto the red buttons without waking the king. Bare squares
    /// are loud, so the player (and the pieces) may only touch cushions. On the board the player
    /// moves square by square: holding a direction walks along cushions and stops at a bare
    /// square (a fresh press steps onto it on purpose). E picks up the cushion in front of you or
    /// puts the carried one down there; stepping into a piece pushes it one square. Standing on
    /// bare floor fills a short noise meter (the king stirs) before he wakes: that hurts and
    /// resets the board. Stepping off an entry square toward its door hands walking back.
    /// Grid: column 0 = left, row 0 = top.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ChessPuzzle : RoomPuzzle, IInteractable
    {
        [SerializeField] private InputReaderSO input;

        [Header("Board (world)")]
        [SerializeField] private Rect board;
        [SerializeField, Min(1)] private int columns = 8;
        [SerializeField, Min(1)] private int rows = 5;
        [Tooltip("Squares nothing can go on (under the king's robe).")]
        [SerializeField] private Vector2Int[] blockedCells = new Vector2Int[0];
        [SerializeField] private Vector2Int[] buttonCells = new Vector2Int[0];
        [Tooltip("Where the player is put back after the king wakes (the door squares).")]
        [SerializeField] private Vector2Int[] entryCells = new Vector2Int[0];

        [Header("Pieces")]
        [SerializeField] private Transform[] cushions = new Transform[0];
        [SerializeField] private Vector2Int[] cushionStart = new Vector2Int[0];
        [SerializeField] private Transform[] pieces = new Transform[0];
        [SerializeField] private Vector2Int[] pieceStart = new Vector2Int[0];
        [SerializeField] private SpriteRenderer[] buttons = new SpriteRenderer[0];
        [SerializeField] private float carryHeight = 1.2f;
        [Tooltip("Walking speed between squares (world units per second).")]
        [SerializeField] private float stepSpeed = 6f;

        [Header("King")]
        [SerializeField] private Transform king;
        [SerializeField] private SpriteRenderer star;
        [SerializeField] private Sprite[] starFrames = new Sprite[0];
        [SerializeField] private float starFps = 14f;
        [Tooltip("Seconds on bare floor before he wakes.")]
        [SerializeField] private float wakeAfter = 0.4f;

        [Header("Audio")]
        [SerializeField] private SoundCue pickSound;
        [SerializeField] private SoundCue placeSound;
        [SerializeField] private SoundCue pushSound;
        [SerializeField] private SoundCue buttonSound;
        [SerializeField] private SoundCue wakeSound;
        [SerializeField] private SoundCue solvedSound;

        private readonly Dictionary<Vector2Int, Transform> _cushionAt = new Dictionary<Vector2Int, Transform>();
        private Vector2Int[] _pieceAt;
        private Transform _held;
        private Vector2Int _facing = Vector2Int.right;
        private float _noise;
        private IScriptedMovement _mover;
        private bool _tileMode;
        private bool _stepping;
        private Vector2Int _cell;
        private Vector2 _stepTarget;
        private bool _carryOn; // the direction is still held from the last step: stop at bare squares
        private bool _exiting;
        private bool _busy; // king awake / reset in progress
        private bool _playerNear;
        private Vector3 _kingRest;
        private Sequence _breath;

        private float CellW => board.width / columns;
        private float CellH => board.height / rows;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (king != null)
            {
                _kingRest = king.localPosition;
                Vector3 s = king.localScale;
                _breath = DOTween.Sequence().SetLink(gameObject)
                    .Append(king.DOScale(new Vector3(s.x * 1.01f, s.y * 1.025f, s.z), 1.6f).SetEase(Ease.InOutSine))
                    .SetLoops(-1, LoopType.Yoyo);
            }
            if (star != null) star.enabled = false;
            ResetBoard(instant: true);
        }

        protected override void OnBegin() { }

        // ------------------------------------------------------------------ grid

        public Vector2 CellCenter(Vector2Int c) =>
            new Vector2(board.xMin + (c.x + 0.5f) * CellW, board.yMax - (c.y + 0.5f) * CellH);

        private Vector2Int CellOf(Vector2 p) =>
            new Vector2Int(Mathf.FloorToInt((p.x - board.xMin) / CellW), Mathf.FloorToInt((board.yMax - p.y) / CellH));

        private bool InBoard(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < columns && c.y < rows;
        private bool IsBlocked(Vector2Int c) => System.Array.IndexOf(blockedCells, c) >= 0;
        private bool IsButton(Vector2Int c) => System.Array.IndexOf(buttonCells, c) >= 0;
        private int PieceIndexAt(Vector2Int c) => System.Array.IndexOf(_pieceAt, c);
        private bool HasCushion(Vector2Int c) => _cushionAt.ContainsKey(c);
        private bool IsSoft(Vector2Int c) => HasCushion(c) || IsButton(c);
        private bool IsFree(Vector2Int c) => InBoard(c) && !IsBlocked(c) && PieceIndexAt(c) < 0;

        private Vector2 Feet => Player != null ? (Vector2)Player.position + new Vector2(0f, -0.15f) : Vector2.zero;

        // ------------------------------------------------------------------ loop

        private void Update()
        {
            if (Player == null) return;
            if (!IsRunning)
            {
                ReleaseTiles();
                return;
            }
            if (_busy)
            {
                if (_mover != null) _mover.ScriptedVelocity = Vector2.zero;
                return;
            }

            Vector2Int at = CellOf(Feet);
            if (!_tileMode)
            {
                if (!InBoard(at)) _exiting = false;
                else if (!_exiting) EngageTiles(at);
            }
            if (_tileMode) StepLoop(Cardinal(input != null ? input.Move : Vector2.zero));

            // Noise: bare squares wake him, cushions and the buttons don't. The door sill (off the board) is safe.
            Vector2Int standing = _tileMode ? _cell : at;
            bool loud = InBoard(standing) && !IsSoft(standing);
            _noise = Mathf.Clamp(_noise + (loud ? Time.deltaTime : -Time.deltaTime * 1.5f), 0f, wakeAfter);
            if (king != null)
            {
                float stir = _noise / wakeAfter;
                king.localPosition = _kingRest + new Vector3(Mathf.Sin(Time.time * 55f) * 0.06f * stir, 0f, 0f);
            }
            if (_noise >= wakeAfter)
            {
                Wake(Player.position);
                return;
            }

            if (_held != null)
                _held.position = Vector3.Lerp(_held.position, Player.position + Vector3.up * carryHeight, 1f - Mathf.Exp(-Time.deltaTime * 18f));
        }

        private static Vector2Int Cardinal(Vector2 move)
        {
            if (move.sqrMagnitude < 0.25f) return Vector2Int.zero;
            return Mathf.Abs(move.x) > Mathf.Abs(move.y)
                ? new Vector2Int(move.x > 0f ? 1 : -1, 0)
                : new Vector2Int(0, move.y > 0f ? -1 : 1); // row 0 is the top
        }

        // ------------------------------------------------------------------ square-by-square walking

        private void EngageTiles(Vector2Int at)
        {
            if (_mover == null) _mover = Player.GetComponent<IScriptedMovement>();
            if (_mover == null) return;
            _tileMode = true;
            _mover.Scripted = true;
            _carryOn = true; // whatever was held to walk in doesn't carry onto a bare square
            BeginStep(at);
        }

        private void ReleaseTiles()
        {
            if (!_tileMode) return;
            _tileMode = false;
            _stepping = false;
            if (_mover == null) return;
            _mover.ScriptedVelocity = Vector2.zero;
            _mover.Scripted = false;
        }

        private Vector2 StandPoint(Vector2Int c) => CellCenter(c) + new Vector2(0f, 0.15f); // feet on the square's centre

        private void BeginStep(Vector2Int to)
        {
            _cell = to;
            _stepTarget = StandPoint(to);
            _stepping = true;
        }

        private void StepLoop(Vector2Int dir)
        {
            if (_stepping)
            {
                Vector2 d = _stepTarget - (Vector2)Player.position;
                float reach = stepSpeed * Time.deltaTime;
                if (d.magnitude <= Mathf.Max(reach, 0.04f))
                {
                    MovePlayer(_stepTarget);
                    _mover.ScriptedVelocity = Vector2.zero;
                    _stepping = false;
                }
                else _mover.ScriptedVelocity = d.normalized * stepSpeed;
                return;
            }

            if (dir == Vector2Int.zero)
            {
                _carryOn = false;
                return;
            }
            _facing = dir;
            Vector2Int target = _cell + dir;

            if (!InBoard(target))
            {
                // Off the board only through a door: hand the walking back and let them leave.
                if (System.Array.IndexOf(entryCells, _cell) >= 0 && target.y == _cell.y)
                {
                    ReleaseTiles();
                    _exiting = true;
                }
                _carryOn = true;
                return;
            }
            if (IsBlocked(target))
            {
                _carryOn = true;
                return;
            }

            int piece = PieceIndexAt(target);
            if (piece >= 0)
            {
                if (!TryPush(piece, target, dir)) return;
            }
            else if (_carryOn && !IsSoft(target)) return; // held: stop at the edge; a fresh press steps off on purpose

            BeginStep(target);
            _carryOn = true;
        }

        /// <summary>Push the piece in front one square; the player steps into the square it left.</summary>
        private bool TryPush(int piece, Vector2Int at, Vector2Int dir)
        {
            Transform p = pieces[piece];
            Vector2Int dest = at + dir;
            bool free = IsFree(dest);
            if (!free || (_carryOn && !IsSoft(dest))) // held: don't shove it onto the bare floor either
            {
                if (!free)
                {
                    p.DOComplete();
                    p.DOShakePosition(0.18f, new Vector3(0.08f, 0f, 0f), 20).SetLink(gameObject);
                }
                _carryOn = true;
                return false;
            }

            _pieceAt[piece] = dest;
            pushSound.Play();
            p.DOKill();
            Vector2 to = CellCenter(dest);
            p.DOMove(new Vector3(to.x, to.y, p.position.z), 0.18f).SetEase(Ease.OutQuad).SetLink(gameObject)
                .OnComplete(() => Landed(piece, dest));
            return true;
        }

        private void Landed(int piece, Vector2Int cell)
        {
            if (!IsRunning) return;
            if (!IsSoft(cell))
            {
                Wake(pieces[piece].position); // the piece touched the floor
                return;
            }
            if (!IsButton(cell)) return;

            buttonSound.Play();
            int b = System.Array.IndexOf(buttonCells, cell);
            if (b >= 0 && b < buttons.Length && buttons[b] != null)
            {
                buttons[b].transform.DOComplete();
                buttons[b].transform.DOPunchScale(new Vector3(0.15f, -0.15f, 0f), 0.3f, 6, 0.6f).SetLink(gameObject);
                buttons[b].color = new Color(0.75f, 0.75f, 0.75f);
            }
            foreach (Vector2Int bc in buttonCells) if (PieceIndexAt(bc) < 0) return;

            solvedSound.Play();
            InteractFocus.Exit(this);
            if (king != null) king.localPosition = _kingRest;
            MarkSolved();
        }

        // ------------------------------------------------------------------ king

        private void Wake(Vector2 from)
        {
            _busy = true;
            _noise = 0f;
            wakeSound.Play();
            if (king != null)
            {
                king.localPosition = _kingRest; // the breathing loop owns the scale; the lurch is position only
                king.DOPunchPosition(new Vector3(0f, -0.5f, 0f), 0.45f, 5, 0.5f).SetLink(gameObject);
            }
            PlayStar();
            HurtPlayer(king != null ? (Vector2)king.position : from, king != null ? king.gameObject : null);
            FreezePlayer(0.9f);
            DOVirtual.DelayedCall(1f, () =>
            {
                ResetBoard(instant: false);
                MovePlayerToEntry();
                _busy = false;
            }).SetLink(gameObject);
        }

        private void PlayStar()
        {
            if (star == null || starFrames.Length == 0) return;
            star.enabled = true;
            int frame = 0;
            star.sprite = starFrames[0];
            DOTween.To(() => frame, f => { frame = f; star.sprite = starFrames[Mathf.Clamp(f, 0, starFrames.Length - 1)]; },
                    starFrames.Length - 1, starFrames.Length / starFps)
                .SetEase(Ease.Linear).SetLink(gameObject)
                .OnComplete(() => DOVirtual.DelayedCall(0.15f, () => star.enabled = false).SetLink(gameObject));
        }

        private void MovePlayerToEntry()
        {
            if (Player == null || entryCells.Length == 0) return;
            Vector2Int best = entryCells[0];
            float bestD = float.MaxValue;
            foreach (Vector2Int c in entryCells)
            {
                float d = Vector2.Distance(Player.position, CellCenter(c));
                if (d < bestD) { bestD = d; best = c; }
            }
            MovePlayer(StandPoint(best));
            if (_tileMode)
            {
                _cell = best;
                _stepping = false;
                _carryOn = true;
            }
        }

        private void ResetBoard(bool instant)
        {
            _held = null;
            _cushionAt.Clear();
            for (int i = 0; i < cushions.Length && i < cushionStart.Length; i++)
            {
                if (cushions[i] == null) continue;
                _cushionAt[cushionStart[i]] = cushions[i];
                Place(cushions[i], CellCenter(cushionStart[i]), instant);
            }
            _pieceAt = new Vector2Int[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                _pieceAt[i] = i < pieceStart.Length ? pieceStart[i] : new Vector2Int(-9, -9);
                if (pieces[i] != null) Place(pieces[i], CellCenter(_pieceAt[i]), instant);
            }
            foreach (SpriteRenderer b in buttons) if (b != null) b.color = Color.white;
            InteractFocus.Refresh();
        }

        private void Place(Transform t, Vector2 to, bool instant)
        {
            t.DOKill();
            Vector3 p = new Vector3(to.x, to.y, t.position.z);
            if (instant) t.position = p;
            else t.DOMove(p, 0.35f).SetEase(Ease.OutCubic).SetLink(gameObject);
        }

        // ------------------------------------------------------------------ E: pick up / put down

        private Vector2Int Standing => _tileMode ? _cell : CellOf(Feet);
        private Vector2Int Target => Standing + _facing;

        public bool CanInteract
        {
            get
            {
                if (!IsRunning || _busy || !_playerNear || Player == null) return false;
                Vector2Int t = Target;
                if (_tileMode && _stepping) return false;
                if (_held != null) return IsFree(t) && !HasCushion(t) && !IsButton(t) && t != Standing;
                return HasCushion(t) && PieceIndexAt(t) < 0;
            }
        }

        public float FocusDistance => 0.4f;
        public string PromptTitle => Loc.Get("puzzle.chess.title", "Cushion");
        public string PromptBody => Loc.Get("puzzle.chess.body", "Bare squares wake the king. Get both pieces onto the red buttons.");
        public string PromptAction => _held != null ? Loc.Get("puzzle.chess.place", "Put down") : Loc.Get("puzzle.chess.pick", "Pick up");
        public Vector3 PromptAnchor => Player != null ? Player.position + Vector3.up * 2f : transform.position;

        public void Interact()
        {
            if (!CanInteract) return;
            Vector2Int t = Target;
            if (_held == null)
            {
                _held = _cushionAt[t];
                _cushionAt.Remove(t);
                _held.DOKill();
                _held.DOPunchScale(new Vector3(0.15f, 0.15f, 0f), 0.2f, 6, 0.6f).SetLink(gameObject);
                pickSound.Play();
            }
            else
            {
                Transform c = _held;
                _held = null;
                _cushionAt[t] = c;
                Vector2 to = CellCenter(t);
                c.DOKill();
                c.DOMove(new Vector3(to.x, to.y, c.position.z), 0.16f).SetEase(Ease.InQuad).SetLink(gameObject)
                    .OnComplete(() => c.DOPunchScale(new Vector3(0.18f, -0.14f, 0f), 0.22f, 6, 0.6f).SetLink(gameObject));
                placeSound.Play();
            }
            InteractFocus.Refresh();
        }

        private void LateUpdate()
        {
            // The target square changes as the player moves; keep the prompt honest.
            if (_playerNear) InteractFocus.Refresh();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayerCollider(other)) return;
            _playerNear = true;
            InteractFocus.Enter(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!IsPlayerCollider(other)) return;
            _playerNear = false;
            InteractFocus.Exit(this);
        }

        private void OnDisable()
        {
            InteractFocus.Exit(this);
            ReleaseTiles();
        }

        private static bool IsPlayerCollider(Collider2D other)
        {
            if (other.isTrigger) return false;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null ? body.CompareTag("Player") : other.CompareTag("Player");
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            for (int x = 0; x < columns; x++)
            for (int y = 0; y < rows; y++)
                Gizmos.DrawWireCube(CellCenter(new Vector2Int(x, y)), new Vector3(CellW, CellH, 0f) * 0.95f);
        }
    }
}
