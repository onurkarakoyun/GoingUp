using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Base player values. The StatModifierSystem milestone will layer run-buffs on top
    /// of these; nothing writes to this asset at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Player/Player Stats", fileName = "PlayerStats")]
    public sealed class PlayerStatsSO : ScriptableObject
    {
        [Header("Health")]
        [Min(1f)] public float MaxHealth = 100f;
        [Tooltip("Fraction of incoming damage removed. 0.1 = -10% damage taken.")]
        [Range(0f, 0.9f)] public float Defense = 0f;
        [Min(0f)] public float InvulnerabilitySeconds = 1f;

        [Header("Movement")]
        [Min(0f)] public float MoveSpeed = 6f;
        [Min(0f)] public float Acceleration = 60f;
        [Min(0f)] public float Deceleration = 45f;
        [Tooltip("Seconds of reduced control after being knocked back.")]
        [Min(0f)] public float KnockbackRecovery = 0.15f;

        [Header("Shooting")]
        [Tooltip("Shots per second.")]
        [Min(0.1f)] public float FireRate = 3f;
        [Min(0f)] public float DamageMultiplier = 1f;
    }
}
