using Elevator.Combat;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// Added to a cabled enemy for a short window. Hitting a wall during the window
    /// deals bonus damage and stuns. Removes itself afterwards.
    /// </summary>
    public sealed class CableSlam : MonoBehaviour
    {
        private LayerMask _wallMask;
        private float _damage;
        private float _stunSeconds;
        private float _expiresAt;
        private GameObject _source;
        private bool _consumed;

        public void Init(LayerMask wallMask, float damage, float stunSeconds, float window, GameObject source)
        {
            _wallMask = wallMask;
            _damage = damage;
            _stunSeconds = stunSeconds;
            _expiresAt = Time.time + window;
            _source = source;
        }

        private void Update()
        {
            if (Time.time >= _expiresAt) Destroy(this);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_consumed) return;
            if ((_wallMask.value & (1 << collision.gameObject.layer)) == 0) return;

            _consumed = true;
            Vector2 normal = collision.contactCount > 0 ? collision.GetContact(0).normal : Vector2.zero;
            if (TryGetComponent(out IDamageable target))
            {
                target.TakeDamage(new DamageInfo(_damage, normal, 0f, transform.position, Faction.Player, _source));
            }
            if (TryGetComponent(out IStunnable stunnable)) stunnable.Stun(_stunSeconds);
            Destroy(this);
        }
    }
}
