using Elevator.Combat;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Everything that makes an enemy type. One generic enemy prefab + a definition = one enemy.
    /// Behaviour is a swappable ScriptableObject strategy.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Enemy Definition", fileName = "Enemy_")]
    public sealed class EnemyDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string Id = "enemy";
        public Sprite Sprite;
        [Tooltip("Optional looping animation (replaces Sprite while alive).")]
        public Sprite[] Frames = new Sprite[0];
        [Tooltip("Optional views while moving up / down the screen (the side view is Sprite).")]
        public Sprite SpriteUp;
        public Sprite SpriteDown;
        [Min(1f)] public float FrameRate = 8f;
        public Color Tint = Color.white;
        [Min(0.1f)] public float Scale = 1f;
        [Min(0.05f)] public float ColliderRadius = 0.4f;

        [Header("Stats")]
        [Min(1f)] public float MaxHealth = 30f;
        [Min(0f)] public float MoveSpeed = 2.5f;
        [Min(0f)] public float Acceleration = 20f;
        [Range(0f, 1f)] public float KnockbackResistance = 0f;

        [Header("Contact")]
        [Min(0f)] public float ContactDamage = 10f;
        [Min(0f)] public float ContactKnockback = 8f;

        [Header("Ranged (optional)")]
        public Projectile ProjectilePrefab;
        public ProjectileDataSO ProjectileData;

        [Header("Behaviour")]
        public EnemyBehaviourSO Behaviour;

        [Header("Procedural Animation")]
        [Tooltip("Hop and tilt while walking, breathe while standing.")]
        public bool ProceduralAnim = true;
        [Tooltip("Mirror the body toward the movement direction (art faces left).")]
        public bool FlipWithMovement;

        [Header("Run")]
        [Tooltip("Spawned copies may roll as elites (never for bosses, dummies).")]
        public bool CanBeElite = true;
    }
}
