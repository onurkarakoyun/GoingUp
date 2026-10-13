using Elevator.Combat;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// 8-directional top-down movement on a Dynamic Rigidbody2D (gravity 0).
    /// Velocity ramps toward the target with acceleration/deceleration, which gives
    /// the damped feel while keeping physics collisions and knockback for free.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMotor2D : MonoBehaviour, IKnockbackReceiver
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private PlayerStatsSO stats;

        private Rigidbody2D _rb;
        private float _controlLockedUntil;
        private bool _canMove = true;

        public Vector2 Velocity => _rb.linearVelocity;
        public Vector2 LastMoveDirection { get; private set; } = Vector2.down;

        /// <summary>Disable during cutscenes, death or mini-game lockouts.</summary>
        public bool CanMove
        {
            get => _canMove;
            set
            {
                _canMove = value;
                if (!value) _rb.linearVelocity = Vector2.zero;
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.linearDamping = 0f;
        }

        private void OnEnable() => input.EnableGameplay();

        private void FixedUpdate()
        {
            Vector2 desired = _canMove ? input.Move * stats.MoveSpeed : Vector2.zero;
            if (desired.sqrMagnitude > 0.0001f) LastMoveDirection = desired.normalized;

            bool recovering = Time.time < _controlLockedUntil;
            float rate = desired.sqrMagnitude > 0.0001f ? stats.Acceleration : stats.Deceleration;
            if (recovering) rate *= 0.25f; // knockback carries, control returns gradually

            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, desired, rate * Time.fixedDeltaTime);
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.AddForce(impulse, ForceMode2D.Impulse);
            _controlLockedUntil = Time.time + stats.KnockbackRecovery;
        }
    }
}
