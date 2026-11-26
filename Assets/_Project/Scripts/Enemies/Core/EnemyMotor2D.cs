using Elevator.Combat;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Dynamic Rigidbody2D mover with simple steering: probes ahead with a circle cast and
    /// rotates the heading in growing steps until it finds a free direction.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyMotor2D : MonoBehaviour, IKnockbackReceiver, ISlowable
    {
        private static readonly float[] ProbeAngles = { 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f, 135f, -135f };

        [SerializeField] private LayerMask obstacleMask;
        [SerializeField, Min(0.1f)] private float probeDistance = 0.9f;
        [SerializeField, Min(0f)] private float knockbackRecovery = 0.2f;

        private Rigidbody2D _rb;
        private float _radius = 0.4f;
        private float _speed = 2.5f;
        private float _acceleration = 20f;
        private float _knockbackResistance;

        private Vector2 _desiredVelocity;
        private bool _dashing;
        private Vector2 _dashVelocity;
        private float _recoverUntil;

        public LayerMask ObstacleMask => obstacleMask;
        public Vector2 Position => Body.position;
        public Vector2 Velocity => Body.linearVelocity;
        /// <summary>Where the brain wants to go (ignores knockback and pushes).</summary>
        public bool IsDashing => _dashing;
        public Vector2 IntendedVelocity => _dashing ? _dashVelocity : _desiredVelocity;

        // Lazy: brains may be created before this component's Awake has run.
        private Rigidbody2D Body => _rb != null ? _rb : (_rb = GetComponent<Rigidbody2D>());

        private void Awake()
        {
            _rb = Body;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            if (_rb.constraints == RigidbodyConstraints2D.None) _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.linearDamping = 0f;
        }

        private float _slowScale = 1f;
        private float _slowUntil;

        /// <summary>Cold Gun: walk at a fraction of normal speed for a while (the stronger slow wins).</summary>
        public void Slow(float speedScale, float seconds)
        {
            if (Time.time >= _slowUntil) _slowScale = 1f;
            _slowScale = Mathf.Min(_slowScale, Mathf.Clamp(speedScale, 0.1f, 1f));
            _slowUntil = Mathf.Max(_slowUntil, Time.time + seconds);
        }

        private float SlowScale => Time.time < _slowUntil ? _slowScale : 1f;

        /// <summary>Under a Cold Gun slow right now.</summary>
        public bool IsSlowed => Time.time < _slowUntil && _slowScale < 1f;

        public void Configure(float speed, float acceleration, float knockbackResistance, float radius)
        {
            _speed = speed;
            _acceleration = acceleration;
            _knockbackResistance = Mathf.Clamp01(knockbackResistance);
            _radius = radius;
        }

        public void MoveToward(Vector2 point, float speedScale = 1f)
        {
            MoveInDirection(point - Body.position, speedScale);
        }

        public void MoveInDirection(Vector2 direction, float speedScale = 1f, bool avoidObstacles = true)
        {
            if (direction.sqrMagnitude < 0.0001f)
            {
                Stop();
                return;
            }
            Vector2 heading = direction.normalized;
            if (avoidObstacles) heading = Steer(heading);
            _desiredVelocity = heading * (_speed * speedScale * SlowScale);
        }

        public void Stop() => _desiredVelocity = Vector2.zero;

        /// <summary>Straight, uncontrolled movement (charges). Ends with EndDash.</summary>
        public void BeginDash(Vector2 velocity)
        {
            _dashing = true;
            _dashVelocity = velocity;
        }

        public void EndDash()
        {
            _dashing = false;
            Body.linearVelocity = Vector2.zero;
            _desiredVelocity = Vector2.zero;
        }

        /// <summary>Turrets: cannot be pushed by the player or knockback.</summary>
        public void SetImmovable(bool immovable)
        {
            Body.constraints = immovable ? RigidbodyConstraints2D.FreezeAll : RigidbodyConstraints2D.FreezeRotation;
            if (immovable) Body.linearVelocity = Vector2.zero;
        }

        public bool HasLineOfSight(Vector2 target)
        {
            return Physics2D.Linecast(Body.position, target, obstacleMask).collider == null;
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            if (_dashing || _rb.constraints == RigidbodyConstraints2D.FreezeAll) return;
            _rb.linearVelocity = Vector2.zero;
            _rb.AddForce(impulse * (1f - _knockbackResistance), ForceMode2D.Impulse);
            _recoverUntil = Time.time + knockbackRecovery;
        }

        private void FixedUpdate()
        {
            if (_dashing)
            {
                _rb.linearVelocity = _dashVelocity;
                return;
            }

            float rate = _acceleration;
            if (Time.time < _recoverUntil) rate *= 0.2f;
            _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, _desiredVelocity, rate * Time.fixedDeltaTime);
        }

        private Vector2 Steer(Vector2 heading)
        {
            if (IsFree(heading)) return heading;
            foreach (float angle in ProbeAngles)
            {
                Vector2 candidate = Quaternion.Euler(0f, 0f, angle) * heading;
                if (IsFree(candidate)) return candidate;
            }
            return heading; // boxed in: keep pushing, physics resolves
        }

        private bool IsFree(Vector2 direction)
        {
            return Physics2D.CircleCast(_rb.position, _radius * 0.9f, direction, probeDistance, obstacleMask).collider == null;
        }
    }
}
