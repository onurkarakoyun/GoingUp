using Elevator.Combat;
using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Enemies
{
    public enum EliteTrait
    {
        /// <summary>Moves much faster.</summary>
        Swift = 0,
        /// <summary>Bursts into a ring of bullets when it dies.</summary>
        Explosive = 1,
        /// <summary>Takes less damage.</summary>
        Armored = 2,
        /// <summary>Blinks to a spot near the player every few seconds.</summary>
        Blink = 3
    }

    /// <summary>
    /// When a spawned enemy turns elite and what that means. The chance grows with the floor.
    /// Elites glow in their trait's colour, are bigger, tougher and drop more scrap.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Elite Settings", fileName = "EliteSettings")]
    public sealed class EliteSettingsSO : ScriptableObject
    {
        public RunStateSO RunState;

        [Header("Chance")]
        [Range(0f, 1f)] public float BaseChance = 0.07f;
        [Range(0f, 1f)] public float ChancePerFloor = 0.04f;
        [Range(0f, 1f)] public float MaxChance = 0.35f;

        [Header("Stats")]
        [Min(1f)] public float HealthMultiplier = 2.2f;
        [Min(1f)] public float ScaleMultiplier = 1.2f;
        [Min(1)] public int ScrapMultiplier = 3;

        [Header("Look")]
        public Sprite AuraSprite;
        public Color SwiftColor = new Color(0.35f, 1f, 0.55f);
        public Color ExplosiveColor = new Color(1f, 0.45f, 0.15f);
        public Color ArmoredColor = new Color(0.65f, 0.75f, 1f);
        public Color BlinkColor = new Color(0.85f, 0.4f, 1f);

        [Header("Traits")]
        [Min(1f)] public float SwiftSpeedMultiplier = 1.45f;
        [Range(0f, 0.9f)] public float ArmorReduction = 0.4f;
        [Min(0.5f)] public float BlinkInterval = 3.5f;
        public Projectile ExplosionShot;
        public ProjectileDataSO ExplosionShotData;
        [Min(3)] public int ExplosionBullets = 10;

        /// <summary>Elite chance on the current floor (0 outside a run and in the training floors).</summary>
        public float CurrentChance
        {
            get
            {
                int floor = RunState != null && RunState.HasActiveRun ? RunState.Data.CurrentFloor : 0;
                if (floor <= 0) return 0f;
                return Mathf.Min(MaxChance, BaseChance + ChancePerFloor * (floor - 1));
            }
        }

        public Color ColorOf(EliteTrait trait) => trait switch
        {
            EliteTrait.Swift => SwiftColor,
            EliteTrait.Explosive => ExplosiveColor,
            EliteTrait.Armored => ArmoredColor,
            _ => BlinkColor
        };
    }
}
