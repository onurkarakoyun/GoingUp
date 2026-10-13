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
    }
}
