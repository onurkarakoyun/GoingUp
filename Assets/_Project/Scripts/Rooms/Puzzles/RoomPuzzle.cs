using System;
using Elevator.Combat;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// A puzzle that is the room's goal (bedroom lamps, chess board, cup game). The RoomController
    /// calls Begin when the player is in, and clears the room when Solved fires. Failing hurts
    /// the player and resets the puzzle (the room stays locked).
    /// </summary>
    public abstract class RoomPuzzle : MonoBehaviour
    {
        [Tooltip("Shut the room's doors until solved. Off for optional puzzles (the cup game).")]
        [SerializeField] private bool locksDoors = true;
        [SerializeField, Min(0f)] private float failDamage = 15f;

        private Transform _player;
        private Health _playerHealth;

        public bool LocksDoors => locksDoors;
        public bool IsRunning { get; private set; }
        public bool IsSolved { get; private set; }

        public event Action<RoomPuzzle> Solved;

        protected Transform Player
        {
            get
            {
                if (_player == null)
                {
                    GameObject go = GameObject.FindGameObjectWithTag("Player");
                    if (go != null)
                    {
                        _player = go.transform;
                        _playerHealth = go.GetComponent<Health>();
                    }
                }
                return _player;
            }
        }

        /// <summary>The room activated with the player inside.</summary>
        public void Begin()
        {
            if (IsRunning || IsSolved) return;
            IsRunning = true;
            OnBegin();
        }

        /// <summary>Escape phase: stop everything where it is.</summary>
        public void Abort()
        {
            if (!IsRunning) return;
            IsRunning = false;
            OnAbort();
        }

        protected abstract void OnBegin();
        protected virtual void OnAbort() { }

        protected void MarkSolved()
        {
            if (IsSolved) return;
            IsSolved = true;
            IsRunning = false;
            Solved?.Invoke(this);
        }

        /// <summary>
        /// Hurt the player from a world point. False if it didn't land (i-frames, dead).
        /// <paramref name="source"/> names the culprit on the defeat screen (threat.&lt;name&gt;.name).
        /// </summary>
        protected bool HurtPlayer(Vector2 from, GameObject source = null)
        {
            if (Player == null || _playerHealth == null || !_playerHealth.IsAlive) return false;
            Vector2 dir = ((Vector2)_player.position - from).normalized;
            return _playerHealth.TakeDamage(new DamageInfo(failDamage, dir, 6f, _player.position, Faction.Enemy, source != null ? source : gameObject));
        }

        /// <summary>Freeze the player's controls for a moment (resets, cutscene beats).</summary>
        protected void FreezePlayer(float seconds)
        {
            if (Player != null && _player.TryGetComponent(out IStunnable stun)) stun.Stun(seconds);
        }

        protected void MovePlayer(Vector2 to)
        {
            if (Player == null) return;
            if (_player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = to;
                body.linearVelocity = Vector2.zero;
            }
            _player.position = new Vector3(to.x, to.y, _player.position.z);
        }
    }
}
