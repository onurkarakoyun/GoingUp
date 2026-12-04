using System;
using System.Collections;
using Elevator.Combat;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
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
            if (!string.IsNullOrEmpty(GuideId)) StartCoroutine(GuideLoop());
        }

        /// <summary>Archive id (minigame.&lt;id&gt;.*) of the rules shown on the side card; null = no card.</summary>
        protected virtual string GuideId => null;

        /// <summary>Rules card on the HUD while the player is inside this room and the puzzle runs.</summary>
        private IEnumerator GuideLoop()
        {
            var room = GetComponentInParent<RoomController>();
            Collider2D area = room != null ? room.GetComponent<Collider2D>() : null;
            string title = Loc.Get($"minigame.{GuideId}.name", GuideId);
            string body = Loc.Get($"minigame.{GuideId}.steps", "") + "\n\n<color=#E8C37A>"
                + Loc.Get("ui.puzzle_guide.reward", "Reward") + ":</color> " + Loc.Get($"minigame.{GuideId}.reward", "");
            var wait = new WaitForSeconds(0.25f);
            while (IsRunning)
            {
                bool inside = Player != null && (area == null || area.OverlapPoint(Player.position));
                if (inside) PuzzleGuide.Show(this, title.ToUpperInvariant(), body);
                else PuzzleGuide.Hide(this);
                yield return wait;
            }
            PuzzleGuide.Hide(this);
        }

        /// <summary>Escape phase: stop everything where it is.</summary>
        public void Abort()
        {
            if (!IsRunning) return;
            IsRunning = false;
            PuzzleGuide.Hide(this);
            OnAbort();
        }

        protected abstract void OnBegin();
        protected virtual void OnAbort() { }

        protected void MarkSolved()
        {
            if (IsSolved) return;
            IsSolved = true;
            IsRunning = false;
            PuzzleGuide.Hide(this);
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

        protected virtual void OnDestroy() => PuzzleGuide.Hide(this);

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
