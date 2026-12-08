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
    public sealed class PlayerMotor2D : MonoBehaviour, IKnockbackReceiver, IStunnable, ISlowable
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private PlayerStatsSO stats;

        private Rigidbody2D _rb;
        private PlayerStatManager _statManager;
        private float _controlLockedUntil;
        private float _dashUntil;
        private Vector2 _dashVelocity;
        private bool _canMove = true;
        private float _stunnedUntil;

        /// <summary>Held in place (grabbed): no walking; dashes and attacks still work.</summary>
        public bool IsStunned => Time.time < _stunnedUntil;

        public void Stun(float seconds) => _stunnedUntil = Mathf.Max(_stunnedUntil, Time.time + seconds);

        private float _ignoreSlowUntil;
        private float _slowScale = 1f, _slowUntil;

        /// <summary>Wading through something sticky (boss goo): slower walking for a while. Stronger/longer wins.</summary>
        public void Slow(float speedScale, float seconds)
        {
            if (Time.time >= _slowUntil || speedScale < _slowScale) _slowScale = speedScale;
            _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds);
        }

        private float SlowFactor => Time.time < _slowUntil ? _slowScale : 1f;

        /// <summary>Keep full real-time speed through slow motion for a while (Slow Time skill).</summary>
        public void IgnoreSlowMotionFor(float realSeconds) => _ignoreSlowUntil = Time.unscaledTime + realSeconds;

        public Vector2 Velocity => _rb.linearVelocity;
        public Vector2 LastMoveDirection { get; private set; } = Vector2.down;
        public bool IsDashing => Time.time < _dashUntil;

        /// <summary>Movement speed scale set by actions (e.g. 0.5 while swinging the sword).</summary>
        public float MoveSpeedScale { get; set; } = 1f;

        private float MoveSpeed => _statManager != null ? _statManager.MoveSpeed : stats.MoveSpeed;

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
            _statManager = GetComponent<PlayerStatManager>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.linearDamping = 0f;
        }

        private void OnEnable() => input.EnableGameplay();

        /// <summary>Fixed-velocity burst that overrides input (Mirror Dash).</summary>
        public void Dash(Vector2 velocity, float duration)
        {
            _dashVelocity = velocity;
            _dashUntil = Time.time + duration;
            _rb.linearVelocity = velocity;
        }

        private void FixedUpdate()
        {
            if (IsDashing)
            {
                _rb.linearVelocity = _dashVelocity;
                return;
            }

            Vector2 desired = _canMove && !IsStunned ? input.Move * MoveSpeed * MoveSpeedScale * SlowFactor : Vector2.zero;
            if (Time.unscaledTime < _ignoreSlowUntil && Time.timeScale > 0.05f) desired /= Time.timeScale;
            if (desired.sqrMagnitude > 0.0001f) LastMoveDirection = desired.normalized;

            bool recovering = Time.time < _controlLockedUntil;
            float rate = desired.sqrMagnitude > 0.0001f ? stats.Acceleration : stats.Deceleration;
            if (recovering) rate *= 0.25f; // knockback carries, control returns gradually

            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, desired, rate * Time.fixedDeltaTime);
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            if (IsDashing) return;
            _rb.linearVelocity = Vector2.zero;
            _rb.AddForce(impulse, ForceMode2D.Impulse);
            _controlLockedUntil = Time.time + stats.KnockbackRecovery;
        }
    }
}
