using System;
using Elevator.Core.Feel;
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

        // Shared FxKit look: a soft glow behind, a bright core and a short fading trail.
        private const int TrailLength = 5;
        private SpriteRenderer _body;
        private SpriteRenderer _halo;
        private readonly SpriteRenderer[] _trail = new SpriteRenderer[TrailLength];
        private readonly Vector3[] _history = new Vector3[TrailLength];
        private float _nextTrailSample;

        private void Awake()
        {
            BuildLook();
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
            ResetTrail();
        }

        private void Update()
        {
            if (_active && Time.time >= _despawnAt) Despawn();
        }

        private void BuildLook()
        {
            _body = GetComponent<SpriteRenderer>();
            if (_body == null) return;
            Color c = _body.color;
            float size = _body.sprite != null ? Mathf.Max(_body.sprite.bounds.size.x, _body.sprite.bounds.size.y) : 0.5f;
            _halo = FxKit.Halo(transform, FxKit.Alpha(c, 0.6f), size * 2.6f, _body.sortingLayerID, _body.sortingOrder - 1, 0.18f);
            SpriteRenderer core = FxKit.Spawn("Core", FxKit.Disc, transform.position, FxKit.Alpha(FxKit.Cream, 0.85f),
                                              _body.sortingLayerID, _body.sortingOrder + 1);
            core.transform.SetParent(transform, false);
            core.transform.localPosition = Vector3.zero;
            core.transform.localScale = Vector3.one * size * 0.45f;
            for (int i = 0; i < TrailLength; i++)
            {
                float k = 1f - (i + 1f) / (TrailLength + 1f);
                _trail[i] = FxKit.Spawn("Trail", FxKit.Disc, transform.position, FxKit.Alpha(FxKit.Lighten(c, 0.2f), 0.45f * k),
                                        _body.sortingLayerID, _body.sortingOrder - 2);
                _trail[i].transform.SetParent(transform, false);
                _trail[i].transform.localScale = Vector3.one * size * (0.35f + 0.6f * k);
            }
        }

        private void ResetTrail()
        {
            for (int i = 0; i < TrailLength; i++) _history[i] = transform.position;
            _nextTrailSample = 0f;
        }

        private void LateUpdate()
        {
            if (_trail[0] == null) return;
            if (Time.time >= _nextTrailSample)
            {
                _nextTrailSample = Time.time + 0.025f;
                for (int i = TrailLength - 1; i > 0; i--) _history[i] = _history[i - 1];
                _history[0] = transform.position;
            }
            for (int i = 0; i < TrailLength; i++) _trail[i].transform.position = _history[i];
        }

        private void PopFx()
        {
            if (_body == null) return;
            FxKit.Burst(transform.position, _body.color, 0.28f, _body.sortingLayerID, _body.sortingOrder + 2, 3);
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
                if (!_data.Pierce) { PopFx(); Despawn(); }
                return;
            }

            bool isObstacle = !other.isTrigger && (_data.ObstacleMask.value & (1 << other.gameObject.layer)) != 0;
            if (isObstacle) { PopFx(); Despawn(); }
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
