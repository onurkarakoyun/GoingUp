using UnityEngine;
using UnityEngine.Serialization;

namespace Elevator.Player
{
    /// <summary>
    /// Base player values. PlayerStatManager layers item modifiers on top of these;
    /// nothing writes to this asset at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Player/Player Stats", fileName = "PlayerStats")]
    public sealed class PlayerStatsSO : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 100f;
        [Tooltip("Base i-frame length after a hit. The Defense stat scales this.")]
        [Min(0f)] public float InvulnerabilitySeconds = 1f;

        [Header("Movement")]
        [Min(0f)] public float MoveSpeed = 6f;
        [Min(0f)] public float Acceleration = 60f;
        [Min(0f)] public float Deceleration = 45f;
        [Tooltip("Seconds of reduced control after being knocked back.")]
        [Min(0f)] public float KnockbackRecovery = 0.15f;

        [Header("Sword")]
        [Tooltip("Sword strikes per second at base speed. The Attack Speed stat scales this.")]
        [FormerlySerializedAs("FireRate")]
        [Min(0.1f)] public float AttackRate = 3f;
        [Min(0f)] public float DamageMultiplier = 1f;
    }
}
