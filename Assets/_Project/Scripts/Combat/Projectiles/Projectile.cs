using System;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Pooled straight-flying projectile (tears, enemy shots). Needs a kinematic
    /// Rigidbody2D and a trigger Collider2D.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Projectile : MonoBehaviour
    {
        [Tooltip("Rotate the sprite to the flight direction (bolts, arrows).")]
        [SerializeField] private bool alignToDirection;

        private Rigidbody2D _rb;
        private ProjectileDataSO _data;
        private Faction _faction;
        private GameObject _owner;
        private float _damage;
        private float _despawnAt;
        private Vector2 _direction;
        private Action<Projectile> _release;
        private bool _active;
        private readonly System.Collections.Generic.HashSet<IDamageable> _hit = new System.Collections.Generic.HashSet<IDamageable>();

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.gravityScale = 0f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public Faction Faction => _faction;
        public bool IsActive => _active;

        /// <summary>Removes the projectile now (e.g. cut by a sword).</summary>
        public GameObject Owner => _owner;

        /// <summary>
        /// Sends the shot back (reflect shield), now hurting its old side: straight at its shooter
        /// when it is still around, else the way it came. Lifetime restarts so it can get there.
        /// </summary>
        public void Reflect(Faction newFaction, GameObject newOwner)
        {
            if (!_active) return;
            GameObject shooter = _owner;
            _faction = newFaction;
            _owner = newOwner;
            _direction = shooter != null && shooter.activeInHierarchy
                ? ((Vector2)(shooter.transform.position - transform.position)).normalized
                : -_direction;
            if (_data != null) _despawnAt = Time.time + _data.Lifetime;
            _rb.linearVelocity = _direction * (_data != null ? _data.Speed : _rb.linearVelocity.magnitude);
            if (alignToDirection) transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
        }

        public void Cancel() => Despawn();

        public void Launch(ProjectileDataSO data, Vector2 position, Vector2 direction, Faction faction,
                           GameObject owner, float damageMultiplier, Action<Projectile> release)
        {
            _data = data;
            _faction = faction;
            _owner = owner;
            _damage = data.Damage * damageMultiplier;
            _direction = direction.normalized;
            _release = release;
            _despawnAt = Time.time + data.Lifetime;
            _active = true;
            _hit.Clear();

            transform.position = position;
            if (alignToDirection) transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
            _rb.position = position;
            _rb.linearVelocity = _direction * data.Speed;
        }

        private void Update()
        {
            if (_active && Time.time >= _despawnAt) Despawn();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_active) return;

            IDamageable target = FindDamageable(other);
            if (target != null)
            {
                if (target.Faction == _faction) return; // pass through allies
                if (!_hit.Add(target)) return;        // piercing shots hit each target once
                target.TakeDamage(new DamageInfo(_damage, _direction, _data.KnockbackForce,
                                                 other.ClosestPoint(transform.position), _faction, _owner));
                if (_data.SlowSeconds > 0f && _data.SlowScale < 1f)
                {
                    Rigidbody2D body = other.attachedRigidbody;
                    ISlowable slow = body != null ? body.GetComponent<ISlowable>() : other.GetComponent<ISlowable>();
                    slow?.Slow(_data.SlowScale, _data.SlowSeconds);
                }
                if (!_data.Pierce) Despawn();
                return;
            }

            bool isObstacle = !other.isTrigger && (_data.ObstacleMask.value & (1 << other.gameObject.layer)) != 0;
            if (isObstacle) Despawn();
        }

        private static IDamageable FindDamageable(Collider2D other)
        {
            if (other.TryGetComponent(out IDamageable direct)) return direct;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null && body.TryGetComponent(out IDamageable viaBody) ? viaBody : null;
        }

        private void Despawn()
        {
            if (!_active) return;
            _active = false;
            _rb.linearVelocity = Vector2.zero;

            if (_release != null) _release(this);
            else Destroy(gameObject);
        }
    }
}
