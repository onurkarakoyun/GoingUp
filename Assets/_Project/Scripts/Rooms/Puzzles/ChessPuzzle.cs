using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Chess room: push both pieces onto the red buttons without waking the king. Bare squares
    /// are loud, so the player (and the pieces) may only touch cushions. E acts on the square in
    /// front of you (a gold frame marks it): pick up a cushion, put the carried one down, or push
    /// a piece one square. Standing on bare floor fills a short noise meter (the king stirs)
    /// before he wakes: that hurts and puts the player back on the last safe square, but the
    /// board stays as it is. Facing the door from a door square offers a manual board reset.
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

        [Header("Targeting")]
        [Tooltip("The cushion E would pick up glows between these.")]
        [SerializeField] private Color litColor = new Color(1f, 0.93f, 0.55f);
        [SerializeField, Min(0.1f)] private float litPulseHz = 2.2f;
        [Tooltip("Ghost of the carried cushion where E would put it down (red where it cannot go).")]
        [SerializeField] private Color ghostColor = new Color(0.9f, 0.95f, 1f, 0.72f);
        [SerializeField] private Color ghostBlockedColor = new Color(1f, 0.35f, 0.3f, 0.45f);
        [Tooltip("Frame on the square E acts on.")]
        [SerializeField] private Color frameColor = new Color(1f, 0.84f, 0.3f, 0.95f);
        [SerializeField] private Color frameBlockedColor = new Color(1f, 0.3f, 0.25f, 0.9f);

        [Header("King")]
        [SerializeField] private Transform king;
        [SerializeField] private SpriteRenderer star;
        [SerializeField] private Sprite[] starFrames = new Sprite[0];
        [SerializeField] private float starFps = 14f;
        [Tooltip("Seconds on bare floor before he wakes.")]
        [SerializeField] private float wakeAfter = 2f;

        [Header("Haunting")]
        [Tooltip("Streams the odd flying ghost while the board is being worked (stops and clears on solve).")]
        [SerializeField] private Elevator.Enemies.ContinuousSpawner haunt;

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
        private bool _dirty; // anything moved since the last reset: the door squares offer a reset
        private Vector2 _lastSafe;
        private SpriteRenderer _frame;
        private bool _busy; // king awake / reset in progress
        private bool _playerNear;
        private Vector3 _kingRest;
        private Sequence _breath;
        private SpriteRenderer _lit;
        private SpriteRenderer _ghost;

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

        protected override void OnBegin()
        {
            if (Player != null) _lastSafe = Player.position;
            if (haunt != null) haunt.StartSpawning();
        }

        protected override void OnAbort()
        {
            if (haunt != null) haunt.StopSpawning(true);
        }

        protected override string GuideId => "sleeping_king";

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
            if (!IsRunning || _busy || Player == null) return;

            Vector2Int at = CellOf(Feet);
            bool onBoard = InBoard(at);
            Vector2 move = input != null ? input.Move : Vector2.zero;
            if (move.sqrMagnitude > 0.25f)
                _facing = Mathf.Abs(move.x) > Mathf.Abs(move.y) ? new Vector2Int(move.x > 0f ? 1 : -1, 0) : new Vector2Int(0, move.y > 0f ? -1 : 1);

            // Noise: bare squares wake him, cushions and the buttons don't. The door sill (off the board) is safe.
            bool loud = onBoard && !IsSoft(at);
            if (!loud) _lastSafe = Player.position;
            // Back on a cushion the king settles again quickly.
            _noise = Mathf.Clamp(_noise + (loud ? Time.deltaTime : -Time.deltaTime * 2.5f), 0f, wakeAfter);
            if (king != null)
            {
                float stir = _noise / wakeAfter;
                king.localPosition = _kingRest + new Vector3(Mathf.Sin(Time.time * 55f) * 0.06f * stir, 0f, 0f);
            }
            if (_noise >= wakeAfter)
            {
                Wake(Player.position, -1);
                return;
            }

            if (_held != null)
            {
                // Carried cushion bobs over the head so it is obvious you hold it.
                Vector3 over = Player.position + Vector3.up * (carryHeight + Mathf.Sin(Time.time * 5f) * 0.06f);
                _held.position = Vector3.Lerp(_held.position, over, 1f - Mathf.Exp(-Time.deltaTime * 18f));
            }
        }

        private bool CanPull(Vector2Int at)
        {
            Vector2Int behind = at - _facing;
            return InBoard(behind) && IsFree(behind) && _held == null;
        }

        /// <summary>E on a stuck piece: the player steps back a square and drags it along.</summary>
        private void DoPull(int piece, Vector2Int from)
        {
            Vector2Int at = from - _facing;   // the player's square: the piece comes here
            Vector2Int behind = at - _facing; // the player steps back to here
            Transform p = pieces[piece];
            _dirty = true;
            _pieceAt[piece] = at;
            pushSound.Play();

            Vector2 start = Player.position;
            Vector2 end = CellCenter(behind) + new Vector2(0f, 0.15f);
            float k = 0f;
            DOTween.To(() => k, v => { k = v; MovePlayer(Vector2.Lerp(start, end, v)); }, 1f, 0.2f)
                .SetEase(Ease.OutQuad).SetLink(gameObject);
            p.DOKill();
            Vector2 to = CellCenter(at);
            p.DOMove(new Vector3(to.x, to.y, p.position.z), 0.22f).SetEase(Ease.OutQuad).SetLink(gameObject)
                .OnComplete(() => Landed(piece, at, from));
        }

        /// <summary>E on a piece: it slides one square away from the player (no walking into it).</summary>
        private void DoPush(int piece, Vector2Int from)
        {
            Transform p = pieces[piece];
            Vector2Int dest = from + _facing;
            if (!IsFree(dest))
            {
                p.DOComplete();
                p.DOShakePosition(0.18f, new Vector3(0.08f, 0f, 0f), 20).SetLink(gameObject);
                return;
            }

            _dirty = true;
            _pieceAt[piece] = dest;
            pushSound.Play();
            p.DOKill();
            Vector2 to = CellCenter(dest);
            p.DOMove(new Vector3(to.x, to.y, p.position.z), 0.18f).SetEase(Ease.OutQuad).SetLink(gameObject)
                .OnComplete(() => Landed(piece, dest, from));
        }

        private void Landed(int piece, Vector2Int cell, Vector2Int from)
        {
            if (!IsRunning) return;
            if (!IsSoft(cell))
            {
                // The piece touched the floor: he wakes and the piece goes back where it was.
                _pieceAt[piece] = from;
                Wake(pieces[piece].position, piece);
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
            if (haunt != null) haunt.StopSpawning(true);
            MarkSolved();
        }

        // ------------------------------------------------------------------ king

        private void Wake(Vector2 from, int pieceBack)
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
                // The board stays as it is: only the noisy thing goes back.
                if (pieceBack >= 0 && pieces[pieceBack] != null) Place(pieces[pieceBack], CellCenter(_pieceAt[pieceBack]), false);
                else MovePlayer(_lastSafe);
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

        private void ResetBoard(bool instant)
        {
            if (_lit != null) { _lit.color = Color.white; _lit = null; }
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
            _dirty = false;
            InteractFocus.Refresh();
        }

        private void Place(Transform t, Vector2 to, bool instant)
        {
            t.DOKill();
            Vector3 p = new Vector3(to.x, to.y, t.position.z);
            if (instant) t.position = p;
            else t.DOMove(p, 0.35f).SetEase(Ease.OutCubic).SetLink(gameObject);
        }

        // ------------------------------------------------------------------ E: pick up / put down / push / reset

        private enum Act { None, Pick, Place, Push, Pull, Reset }

        private Vector2Int Target => CellOf(Feet) + _facing;

        /// <summary>What E would do right now (and whether it would work).</summary>
        private Act Current(out bool blocked)
        {
            blocked = false;
            if (!IsRunning || _busy || !_playerNear || Player == null) return Act.None;
            Vector2Int at = CellOf(Feet);
            Vector2Int t = at + _facing;
            if (InBoard(at) && PieceIndexAt(t) >= 0)
            {
                // Against a wall or another piece it can't go forward: pull it back toward you
                // instead (you step back one square), so a piece is never stuck in a corner.
                if (!IsFree(t + _facing) && CanPull(at)) return Act.Pull;
                blocked = !IsFree(t + _facing);
                return Act.Push;
            }
            if (_held != null)
            {
                if (!InBoard(t) || t == at) return Act.None;
                blocked = !IsFree(t) || HasCushion(t) || IsButton(t);
                return Act.Place;
            }
            if (HasCushion(t) && PieceIndexAt(t) < 0) return Act.Pick;
            // From a door square, facing the door: start the board over.
            if (_dirty && System.Array.IndexOf(entryCells, at) >= 0 && !InBoard(t)) return Act.Reset;
            return Act.None;
        }

        public bool CanInteract
        {
            get
            {
                Act a = Current(out bool blocked);
                return a != Act.None && !(a == Act.Place && blocked);
            }
        }

        public float FocusDistance => 0.4f;

        public string PromptTitle
        {
            get
            {
                switch (Current(out _))
                {
                    case Act.Push:
                    case Act.Pull: return Loc.Get("puzzle.chess.piece_title", "PIECE");
                    case Act.Reset: return Loc.Get("puzzle.chess.reset_title", "BOARD");
                    default: return Loc.Get("puzzle.chess.title", "Cushion");
                }
            }
        }

        public string PromptBody
        {
            get
            {
                switch (Current(out _))
                {
                    case Act.Push: return Loc.Get("puzzle.chess.push_body", "Moves one square. If it lands on a bare square the king wakes.");
                    case Act.Pull: return Loc.Get("puzzle.chess.pull_body", "It can't go further: you step back and drag it one square toward you.");
                    case Act.Reset: return Loc.Get("puzzle.chess.reset_body", "Pieces and cushions go back to the start.");
                    default: return Loc.Get("puzzle.chess.body", "Bare squares wake the king. Get both pieces onto the red buttons.");
                }
            }
        }

        public string PromptAction
        {
            get
            {
                switch (Current(out _))
                {
                    case Act.Push: return Loc.Get("puzzle.chess.push", "Push");
                    case Act.Pull: return Loc.Get("puzzle.chess.pull", "Pull back");
                    case Act.Reset: return Loc.Get("puzzle.chess.reset", "Reset board");
                    case Act.Place: return Loc.Get("puzzle.chess.place", "Put down");
                    default: return Loc.Get("puzzle.chess.pick", "Pick up");
                }
            }
        }

        public Vector3 PromptAnchor => Player != null ? Player.position + Vector3.up * 2f : transform.position;

        public void Interact()
        {
            Act act = Current(out bool blocked);
            if (act == Act.None || (act == Act.Place && blocked)) return;
            Vector2Int at = CellOf(Feet);
            Vector2Int t = at + _facing;
            switch (act)
            {
                case Act.Push:
                    DoPush(PieceIndexAt(t), t);
                    break;
                case Act.Pull:
                    DoPull(PieceIndexAt(t), t);
                    break;
                case Act.Reset:
                    ResetBoard(instant: false);
                    placeSound.Play();
                    break;
                case Act.Pick:
                    _dirty = true;
                    _held = _cushionAt[t];
                    _cushionAt.Remove(t);
                    _held.DOKill();
                    _held.DOPunchScale(new Vector3(0.25f, 0.25f, 0f), 0.25f, 6, 0.6f).SetLink(gameObject);
                    pickSound.Play();
                    break;
                case Act.Place:
                    Transform c = _held;
                    _held = null;
                    _cushionAt[t] = c;
                    Vector2 to = CellCenter(t);
                    c.DOKill();
                    c.DOMove(new Vector3(to.x, to.y, c.position.z), 0.16f).SetEase(Ease.InQuad).SetLink(gameObject)
                        .OnComplete(() => c.DOPunchScale(new Vector3(0.22f, -0.18f, 0f), 0.25f, 6, 0.6f).SetLink(gameObject));
                    placeSound.Play();
                    break;
            }
            InteractFocus.Refresh();
        }

        private void LateUpdate()
        {
            // The target square changes as the player moves; keep the prompt honest.
            if (_playerNear) InteractFocus.Refresh();
            UpdateTargeting();
        }

        // Which cushion E would take (it glows), or a ghost of the carried one where E would drop it.
        private void UpdateTargeting()
        {
            bool active = IsRunning && !_busy && _playerNear && Player != null;
            Vector2Int t = Target;
            UpdateFrame(active, t);

            SpriteRenderer lit = null;
            if (active && _held == null && _cushionAt.TryGetValue(t, out Transform c) && PieceIndexAt(t) < 0)
                lit = c.GetComponentInChildren<SpriteRenderer>();
            if (lit != _lit)
            {
                if (_lit != null) _lit.color = Color.white;
                _lit = lit;
            }
            if (_lit != null)
            {
                float k = Mathf.Sin(Time.time * litPulseHz * Mathf.PI * 2f) * 0.5f + 0.5f;
                _lit.color = Color.Lerp(Color.white, litColor, 0.55f + 0.45f * k);
            }

            bool showGhost = active && _held != null && InBoard(t) && t != CellOf(Feet);
            if (!showGhost)
            {
                if (_ghost != null) _ghost.enabled = false;
                return;
            }
            SpriteRenderer src = _held.GetComponentInChildren<SpriteRenderer>();
            if (src == null) return;
            if (_ghost == null)
            {
                var go = new GameObject("CushionGhost");
                go.transform.SetParent(transform, false);
                _ghost = go.AddComponent<SpriteRenderer>();
            }
            _ghost.enabled = true;
            _ghost.sprite = src.sprite;
            _ghost.sortingLayerID = src.sortingLayerID;
            _ghost.sortingOrder = src.sortingOrder;
            _ghost.transform.localScale = Vector3.one;
            Vector3 parentScale = transform.lossyScale;
            Vector3 s = src.transform.lossyScale;
            _ghost.transform.localScale = new Vector3(s.x / parentScale.x, s.y / parentScale.y, 1f);
            Vector2 to = CellCenter(t);
            _ghost.transform.position = new Vector3(to.x, to.y + Mathf.Sin(Time.time * 4f) * 0.03f, src.transform.position.z);
            bool ok = IsFree(t) && !HasCushion(t) && !IsButton(t);
            Color gc = ok ? ghostColor : ghostBlockedColor;
            _ghost.color = new Color(gc.r, gc.g, gc.b, gc.a * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f)));
        }

        /// <summary>Gold frame on the square E acts on (red when the action can't happen there).</summary>
        private void UpdateFrame(bool active, Vector2Int t)
        {
            Act act = active ? Current(out bool blocked) : Act.None;
            bool show = act != Act.None && act != Act.Reset && InBoard(t);
            if (!show)
            {
                if (_frame != null) _frame.enabled = false;
                return;
            }
            if (_frame == null)
            {
                var go = new GameObject("HedefÇerçevesi");
                go.transform.SetParent(transform, false);
                _frame = go.AddComponent<SpriteRenderer>();
                _frame.sprite = Elevator.Core.Utils.FxSprites.Frame;
                SpriteRenderer any = cushions.Length > 0 && cushions[0] != null ? cushions[0].GetComponentInChildren<SpriteRenderer>() : null;
                if (any != null)
                {
                    _frame.sortingLayerID = any.sortingLayerID;
                    _frame.sortingOrder = any.sortingOrder + 1;
                }
            }
            blocked = act == Act.Push ? !IsFree(t + _facing) : act == Act.Place && (!IsFree(t) || HasCushion(t) || IsButton(t));
            _frame.enabled = true;
            Vector3 ps = transform.lossyScale;
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.03f;
            _frame.transform.localScale = new Vector3(CellW * 0.98f / ps.x, CellH * 0.98f / ps.y, 1f) * pulse;
            Vector2 c = CellCenter(t);
            _frame.transform.position = new Vector3(c.x, c.y, transform.position.z);
            Color fc = blocked ? frameBlockedColor : frameColor;
            _frame.color = new Color(fc.r, fc.g, fc.b, fc.a * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f)));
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

        private void OnDisable() => InteractFocus.Exit(this);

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
