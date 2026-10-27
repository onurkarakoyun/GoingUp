using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Deals damage on touch (enemy bodies, hazards). Target i-frames prevent spam.
    /// With RequiresArming (enemies) a touch only hurts while an attack has armed it (dash, lunge),
    /// so simply bumping into an enemy is safe.
    /// </summary>
    public sealed class ContactDamageDealer : MonoBehaviour
    {
        [SerializeField] private Faction faction = Faction.Enemy;
        [SerializeField, Min(0f)] private float damage = 10f;
        [SerializeField, Min(0f)] private float knockbackForce = 8f;

        public void Configure(Faction newFaction, float newDamage, float newKnockback)
        {
            faction = newFaction;
            damage = newDamage;
            knockbackForce = newKnockback;
        }

        /// <summary>Disable while stunned or dead.</summary>
        public bool Active { get; set; } = true;

        /// <summary>Touch is harmless unless <see cref="Arm"/> was called recently.</summary>
        public bool RequiresArming { get; set; }

        private float _armedUntil = -1f;

        /// <summary>Make the body dangerous for the next seconds (an attack is in motion).</summary>
        public void Arm(float seconds) => _armedUntil = Mathf.Max(_armedUntil, Time.time + seconds);

        private void OnCollisionStay2D(Collision2D collision) => TryHit(collision.collider);
        private void OnTriggerStay2D(Collider2D other) => TryHit(other);

        private void TryHit(Collider2D other)
        {
            if (!Active) return;
            if (RequiresArming && Time.time > _armedUntil) return;
            if (!other.TryGetComponent(out IDamageable target) &&
                (other.attachedRigidbody == null || !other.attachedRigidbody.TryGetComponent(out target)))
            {
                return;
            }
            if (target.Faction == faction || !target.IsAlive) return;

            Vector2 direction = (Vector2)(other.transform.position - transform.position);
            target.TakeDamage(new DamageInfo(damage, direction, knockbackForce, other.ClosestPoint(transform.position),
                                             faction, gameObject));
        }
    }
}
