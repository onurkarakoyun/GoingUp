using System;
using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Enemies;
using Elevator.MiniGames;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// One room of a floor. Owns its area trigger, doors, spawner, console and boss.
    /// Dormant → (player fully inside) Active → (console solved / boss dead) Cleared.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RoomController : MonoBehaviour
    {
        [SerializeField] private string roomId = "Room";
        [SerializeField] private RoomType type = RoomType.Combat;

        [Header("Activation")]
        [Tooltip("Player must be this far inside the room bounds before it locks.")]
        [SerializeField] private float lockInset = 1.4f;

        [Header("Contents")]
        [SerializeField] private List<RoomDoor> doors = new List<RoomDoor>();
        [SerializeField] private ContinuousSpawner spawner;
        [SerializeField] private WorldMiniGameBase miniGame;
        [SerializeField] private EnemyBase boss;
        [SerializeField] private List<GameObject> activateOnStart = new List<GameObject>();

        [Header("Channels")]
        [SerializeField] private RoomEnteredChannelSO roomEnteredChannel;
        [Tooltip("Raised when this room's mini-boss dies.")]
        [SerializeField] private VoidEventChannelSO miniBossDefeatedChannel;

        private BoxCollider2D _area;
        private RoomState _state = RoomState.Dormant;

        public string RoomId => roomId;
        public RoomType Type => type;
        public RoomState State => _state;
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
            if (boss != null) boss.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (miniGame != null) miniGame.Solved += OnMiniGameSolved;
        }

        private void OnDisable()
        {
            if (miniGame != null) miniGame.Solved -= OnMiniGameSolved;
            if (boss != null) boss.Died -= OnBossDied;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            if (roomEnteredChannel != null) roomEnteredChannel.Raise(new RoomInfo(roomId, Bounds));
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_state != RoomState.Dormant || !IsPlayer(other)) return;

            Rect inner = Bounds;
            inner.xMin += lockInset;
            inner.xMax -= lockInset;
            inner.yMin += lockInset;
            inner.yMax -= lockInset;
            if (inner.Contains(other.transform.position)) Activate();
        }

        public void Activate()
        {
            if (_state != RoomState.Dormant) return;
            _state = RoomState.Active;

            foreach (GameObject go in activateOnStart) if (go != null) go.SetActive(true);

            switch (type)
            {
                case RoomType.Hub:
                    Clear();
                    return;

                case RoomType.Combat:
                    SetDoorsLocked(true);
                    if (spawner != null) spawner.StartSpawning();
                    if (miniGame != null) miniGame.Activate();
                    else Clear();
                    break;

                case RoomType.MiniBoss:
                    SetDoorsLocked(true);
                    if (boss != null)
                    {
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

        private void OnBossDied(EnemyBase deadBoss)
        {
            deadBoss.Died -= OnBossDied;
            if (spawner != null) spawner.StopSpawning(true);
            Clear();
            if (miniBossDefeatedChannel != null) miniBossDefeatedChannel.Raise();
        }

        private void Clear()
        {
            if (_state == RoomState.Cleared) return;
            _state = RoomState.Cleared;
            SetDoorsLocked(false);
            Cleared?.Invoke(this);
        }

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
            Gizmos.color = type == RoomType.MiniBoss ? Color.red : type == RoomType.Hub ? Color.cyan : Color.yellow;
            Gizmos.DrawWireCube(transform.position + (Vector3)area.offset, area.size);
        }
    }
}
