using DG.Tweening;
using System;
using System.Collections.Generic;
using Elevator.Core.Events;
using Elevator.Core.Map;
using Elevator.Enemies;
using Elevator.MiniGames;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// One room of a floor. Owns its area trigger, doors and contents (spawners, console,
    /// boss, rewards). Dormant → (player fully inside) Active → (goal met) Cleared.
    /// During the escape phase rooms never lock; the one the player is in gets infested.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RoomController : MonoBehaviour
    {
        [SerializeField] private string roomId = "Room";
        [SerializeField] private RoomType type = RoomType.Combat;
        [SerializeField] private Vector2Int cell;

        [Header("Activation")]
        [Tooltip("Player must be this far inside the room bounds before it locks.")]
        [SerializeField] private float lockInset = 1.4f;
        [Tooltip("Camera half-height while in this room (0 = the camera's default). Painted rooms are framed whole.")]
        [SerializeField, Min(0f)] private float cameraSize;

        [Header("Contents")]
        [SerializeField] private List<RoomDoor> doors = new List<RoomDoor>();
        [SerializeField] private ContinuousSpawner spawner;
        [SerializeField] private WaveSpawner waves;
        [SerializeField] private WorldMiniGameBase miniGame;
        [Tooltip("Optional: picks the room's console from a pool (overrides miniGame).")]
        [SerializeField] private ConsoleSlot consoleSlot;
        [SerializeField] private EnemyBase boss;
        [SerializeField] private EndBossSeal seal;
        [Tooltip("Optional: a room puzzle (bedroom lamps, chess, cups). The room clears when it is solved.")]
        [SerializeField] private RoomPuzzle puzzle;
        [SerializeField] private List<GameObject> activateOnStart = new List<GameObject>();
        [Tooltip("Hidden until the room is cleared (challenge rewards, boss drops).")]
        [SerializeField] private List<GameObject> revealOnClear = new List<GameObject>();

        [Header("Escape")]
        [Tooltip("Streams enemies while the player is here during the escape phase.")]
        [SerializeField] private ContinuousSpawner escapeSpawner;

        [Header("Channels")]
        [SerializeField] private RoomEnteredChannelSO roomEnteredChannel;
        [SerializeField] private MapEventChannelSO mapChannel;
        [Tooltip("Raised when this room's mini-boss dies.")]
        [SerializeField] private VoidEventChannelSO miniBossDefeatedChannel;
        [Tooltip("Raised when the room clears (e.g. challenge -> skill reward).")]
        [SerializeField] private VoidEventChannelSO clearedRewardChannel;
        [Tooltip("Raised with the boss id when a boss fight starts (boss bar name).")]
        [SerializeField] private StringEventChannelSO bossIntroChannel;
        [Tooltip("Raised when this room's puzzle is solved (e.g. lights a lamp on the boss seal).")]
        [SerializeField] private VoidEventChannelSO puzzleSolvedChannel;

        private BoxCollider2D _area;
        private RoomState _state = RoomState.Dormant;
        private bool _escapeMode;
        [Tooltip("Escape: entering an infested room shuts its doors for this long.")]
        [SerializeField, Min(0f)] private float escapeAmbushSeconds = 3.5f;

        public string RoomId => roomId;
        public RoomType Type => type;
        public RoomState State => _state;
        public Vector2Int Cell => cell;
        public Rect Bounds
        {
            get
            {
                Vector2 size = Vector2.Scale(_area.size, transform.lossyScale);
                Vector2 center = (Vector2)transform.position + Vector2.Scale(_area.offset, transform.lossyScale);
                return new Rect(center - size * 0.5f, size);
            }
        }

        public event Action<RoomController> Activated;
        public event Action<RoomController> Cleared;

        private void Awake()
        {
            _area = GetComponent<BoxCollider2D>();
            _area.isTrigger = true;
            if (consoleSlot != null && consoleSlot.Chosen != null) miniGame = consoleSlot.Chosen;
            if (boss != null) boss.gameObject.SetActive(false);
            foreach (GameObject go in revealOnClear) if (go != null) go.SetActive(false);
        }

        private void OnEnable()
        {
            if (miniGame != null) miniGame.Solved += OnMiniGameSolved;
            if (waves != null) waves.Completed += OnWavesCompleted;
            if (puzzle != null) puzzle.Solved += OnPuzzleSolved;
        }

        private void OnDisable()
        {
            if (miniGame != null) miniGame.Solved -= OnMiniGameSolved;
            if (waves != null) waves.Completed -= OnWavesCompleted;
            if (puzzle != null) puzzle.Solved -= OnPuzzleSolved;
            if (boss != null) boss.Died -= OnBossDied;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            if (roomEnteredChannel != null) roomEnteredChannel.Raise(new RoomInfo(roomId, Bounds, cameraSize));
            if (mapChannel != null) mapChannel.Raise(new MapEvent(cell, MapEventType.Entered));
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_state != RoomState.Dormant || _escapeMode || !IsPlayer(other)) return;
            if (type == RoomType.EndBoss && seal != null && !seal.IsOpen) return; // walk-through until unsealed (no seal = open)
            // The boss only shows up once every listed room is cleared; until then the room stays an empty walk-through.
            if (!PrerequisitesCleared) { BossNotYet(); return; }

            Rect inner = Bounds;
            inner.xMin += lockInset;
            inner.xMax -= lockInset;
            inner.yMin += lockInset;
            inner.yMax -= lockInset;
            if (inner.Contains(other.transform.position)) Activate();
        }

        [Tooltip("This room stays dormant (boss hidden, doors open) until all of these rooms are cleared.")]
        [SerializeField] private RoomController[] requiredCleared = new RoomController[0];
        private float _nextNotice;

        private bool PrerequisitesCleared
        {
            get
            {
                foreach (RoomController r in requiredCleared)
                    if (r != null && r != this && r.State != RoomState.Cleared) return false;
                return true;
            }
        }

        private void BossNotYet()
        {
            if (Time.time < _nextNotice) return;
            _nextNotice = Time.time + 6f;
            var go = new GameObject("BossNotYet");
            go.transform.position = (Vector2)transform.position + Vector2.up * 1.5f;
            var t = go.AddComponent<TMPro.TextMeshPro>();
            t.text = Elevator.Core.Localization.Loc.Get("room.boss.locked", "Clear every room first");
            t.fontSize = 6f;
            t.alignment = TMPro.TextAlignmentOptions.Center;
            t.color = new Color(1f, 0.85f, 0.55f);
            t.outlineWidth = 0.25f;
            t.outlineColor = new Color32(30, 8, 12, 255);
            t.rectTransform.sizeDelta = new Vector2(14f, 2f);
            t.sortingOrder = 400;
            DOTween.To(() => t.alpha, a => t.alpha = a, 0f, 2.5f).SetDelay(1f).SetLink(go)
                .OnComplete(() => Destroy(go));
        }

        public void Activate()
        {
            if (_state != RoomState.Dormant) return;
            _state = RoomState.Active;

            foreach (GameObject go in activateOnStart) if (go != null) go.SetActive(true);

            switch (type)
            {
                case RoomType.Hub:
                case RoomType.Treasure:
                case RoomType.Choice:
                    Clear();
                    return;

                case RoomType.Combat when puzzle != null:
                    if (puzzle.LocksDoors) SetDoorsLocked(true);
                    puzzle.Begin();
                    break;

                case RoomType.Combat:
                    SetDoorsLocked(true);
                    if (spawner != null) spawner.StartSpawning();
                    if (miniGame != null) miniGame.Activate();
                    else if (waves == null) Clear();
                    if (waves != null) waves.Begin();
                    break;

                case RoomType.Arena:
                case RoomType.Challenge:
                    SetDoorsLocked(true);
                    if (waves != null) waves.Begin();
                    else Clear();
                    break;

                case RoomType.MiniBoss:
                case RoomType.EndBoss:
                    SetDoorsLocked(true);
                    if (seal != null) seal.Release();
                    if (boss != null)
                    {
                        if (bossIntroChannel != null)
                        {
                            bossIntroChannel.Raise(boss.Definition != null ? boss.Definition.Id
                                : boss.name.StartsWith("Enemy_") ? boss.name.Substring(6) : boss.name);
                        }
                        boss.gameObject.SetActive(true);
                        boss.Died += OnBossDied;
                    }
                    else Clear();
                    break;
            }

            Activated?.Invoke(this);
        }

        private void OnMiniGameSolved(IWorldMiniGame _)
        {
            if (spawner != null) spawner.StopSpawning(false);
            Clear();
        }

        private void OnPuzzleSolved(RoomPuzzle _)
        {
            Clear();
            if (puzzleSolvedChannel != null) puzzleSolvedChannel.Raise();
        }

        private void OnWavesCompleted()
        {
            if (miniGame != null && !miniGame.IsSolved) return; // console rooms clear on the console
            Clear();
        }

        private void OnBossDied(EnemyBase deadBoss)
        {
            deadBoss.Died -= OnBossDied;
            if (spawner != null) spawner.StopSpawning(true);
            Clear();
            if (type == RoomType.MiniBoss && miniBossDefeatedChannel != null) miniBossDefeatedChannel.Raise();
        }

        private void Clear()
        {
            if (_state == RoomState.Cleared) return;
            _state = RoomState.Cleared;
            SetDoorsLocked(false);
            foreach (GameObject go in revealOnClear) if (go != null) go.SetActive(true);
            if (clearedRewardChannel != null) clearedRewardChannel.Raise();
            if (mapChannel != null) mapChannel.Raise(new MapEvent(cell, MapEventType.Cleared));
            // Each fight won makes the next enemies hit harder (see EnemyDamageScale).
            if (type != RoomType.Hub && type != RoomType.Treasure && type != RoomType.Choice) Elevator.Core.RunBonuses.RoomsCleared++;
            Cleared?.Invoke(this);
        }

        // ------------------------------------------------------------------ escape

        /// <summary>Escape phase: doors open everywhere, unvisited rooms no longer lock.</summary>
        public void EnterEscapeMode()
        {
            _escapeMode = true;
            if (_state == RoomState.Active)
            {
                if (spawner != null) spawner.StopSpawning(false);
            }
            if (puzzle != null) puzzle.Abort();
            SetDoorsLocked(false);
        }

        public bool CanBeInfested => escapeSpawner != null;

        public void SetInfested(bool on)
        {
            if (escapeSpawner == null) return;
            if (!on)
            {
                escapeSpawner.StopSpawning(false);
                return;
            }
            escapeSpawner.StartSpawning();
            // Ambush: the doors slam for a moment, so the way back can't just be run through.
            if (escapeAmbushSeconds <= 0f) return;
            SetDoorsLocked(true);
            DOVirtual.DelayedCall(escapeAmbushSeconds, () => { if (_escapeMode) SetDoorsLocked(false); }).SetLink(gameObject);
        }

        // ------------------------------------------------------------------ helpers

        private void SetDoorsLocked(bool locked)
        {
            foreach (RoomDoor door in doors)
            {
                if (door == null) continue;
                if (locked) door.Lock();
                else door.Unlock();
            }
        }

        private static bool IsPlayer(Collider2D other)
        {
            if (other.isTrigger) return false;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null ? body.CompareTag("Player") : other.CompareTag("Player");
        }

        private void OnDrawGizmos()
        {
            var area = GetComponent<BoxCollider2D>();
            if (area == null) return;
            Gizmos.color = type == RoomType.MiniBoss || type == RoomType.EndBoss ? Color.red
                : type == RoomType.Hub ? Color.cyan : Color.yellow;
            Gizmos.DrawWireCube(transform.position + (Vector3)area.offset, area.size);
        }
    }
}
