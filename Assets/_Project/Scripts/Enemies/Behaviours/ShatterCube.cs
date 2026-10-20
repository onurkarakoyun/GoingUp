using System.Collections.Generic;
using Elevator.Combat;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// One cube of the Shatterling. Harmless while it is part of the body; while it flies to the
    /// other edge it hurts the player on touch (once per flight per target).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
    public sealed class ShatterCube : MonoBehaviour
    {
        private readonly HashSet<IDamageable> _hit = new HashSet<IDamageable>();
        private Collider2D _col;
        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private float _damage;
        private float _knockback;
        private GameObject _owner;
        private Vector2 _lastPos;

        public SpriteRenderer Renderer => _sr;

        private void Awake()
        {
            _col = GetComponent<BoxCollider2D>();
            _col.isTrigger = true;
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.gravityScale = 0f;
            _sr = GetComponent<SpriteRenderer>();
            Disarm();
        }

        public void Arm(float damage, float knockback, GameObject owner)
        {
            _damage = damage;
            _knockback = knockback;
            _owner = owner;
            _hit.Clear();
            _lastPos = transform.position;
            _rb.simulated = true;
            _col.enabled = true;
        }

        public void Disarm()
        {
            _col.enabled = false;
            _rb.simulated = false;
        }

        private void LateUpdate() => _lastPos = transform.position;

        private void OnTriggerEnter2D(Collider2D other) => TryHit(other);
        private void OnTriggerStay2D(Collider2D other) => TryHit(other);

        private void TryHit(Collider2D other)
        {
            if (!_col.enabled) return;
            IDamageable target = other.TryGetComponent(out IDamageable d) ? d
                : other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out IDamageable viaBody) ? viaBody : null;
            if (target == null || target.Faction != Faction.Player || !target.IsAlive || _hit.Contains(target)) return;
            Vector2 dir = (Vector2)transform.position - _lastPos;
            if (dir.sqrMagnitude < 0.0001f) dir = (Vector2)(other.transform.position - transform.position);
            if (target.TakeDamage(new DamageInfo(_damage, dir, _knockback, other.ClosestPoint(transform.position), Faction.Enemy, _owner)))
                _hit.Add(target);
        }
    }
}
