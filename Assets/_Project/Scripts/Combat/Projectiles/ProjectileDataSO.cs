using UnityEngine;

namespace Elevator.Combat
{
    [CreateAssetMenu(menuName = "Elevator/Combat/Projectile Data", fileName = "ProjectileData")]
    public sealed class ProjectileDataSO : ScriptableObject
    {
        [Min(0f)] public float Speed = 10f;
        [Min(0f)] public float Damage = 10f;
        [Min(0.05f)] public float Lifetime = 0.9f;
        [Min(0f)] public float KnockbackForce = 4f;

        [Tooltip("Non-trigger colliders on these layers destroy the projectile.")]
        public LayerMask ObstacleMask = ~0;

        [Tooltip("Passes through enemies (hits each one once) instead of stopping at the first.")]
        public bool Pierce;
        [Tooltip("Speed scale for slowed targets (1 = no slow).")]
        [Range(0.1f, 1f)] public float SlowScale = 1f;
        [Min(0f)] public float SlowSeconds;
    }
}
