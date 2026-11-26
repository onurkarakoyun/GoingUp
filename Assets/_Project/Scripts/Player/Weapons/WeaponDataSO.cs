using System;
using Elevator.Combat;
using UnityEngine;

namespace Elevator.Player
{
    public enum WeaponKind
    {
        /// <summary>Combo of strikes that hit in an arc and can cut projectiles.</summary>
        Melee,
        /// <summary>Fires projectiles; no melee, no parry.</summary>
        Ranged
    }

    /// <summary>One strike of a melee combo. Timings are at base attack speed.</summary>
    [Serializable]
    public sealed class MeleeStrike
    {
        public string Name = "Slash";

        [Header("Hit")]
        [Min(0f)] public float Damage = 10f;
        [Tooltip("Reach from the player's center.")]
        [Min(0.1f)] public float Range = 1.35f;
        [Range(10f, 360f)] public float ArcDegrees = 110f;
        [Tooltip("Light on combo openers so the combo keeps connecting; finishers push back.")]
        [Min(0f)] public float Knockback = 1.5f;

        [Header("Timing (seconds at base speed)")]
        [Min(0f)] public float Windup = 0.05f;
        [Min(0.01f)] public float Active = 0.1f;
        [Min(0f)] public float Recovery = 0.12f;

        [Header("Motion")]
        [Tooltip("Weapon angle relative to the aim at the start / end of the swing.")]
        public float SwingFrom = 70f;
        public float SwingTo = -70f;
        [Tooltip("Thrust: the weapon stabs forward instead of sweeping.")]
        public bool Thrust;
        [Min(0f)] public float ThrustReach = 0.45f;
        [Min(0f)] public float LungeSpeed;
        [Min(0f)] public float LungeSeconds;
        [Range(0f, 1f)] public float MoveSpeedScale = 0.55f;
        [Tooltip("Camera shake when this strike lands.")]
        public bool ShakeOnHit;
    }

    /// <summary>
    /// A weapon the player can hold. Melee weapons are combos of strikes; ranged weapons fire
    /// projectiles. Picked up in weapon rooms; replaces the current weapon.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Player/Weapon", fileName = "Weapon_")]
    public sealed class WeaponDataSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id used by the save file.")]
        public string Id = "sword";
        public string DisplayName = "Sword";
        public Sprite Icon;

        [Header("Held Visual")]
        public Sprite HeldSprite;
        public Vector2 HeldOffset = new Vector2(0.14f, 0f);
        [Min(0.05f)] public float HeldScale = 0.85f;
        [Tooltip("Angle relative to the facing while idle (melee). Ranged weapons point at the aim.")]
        public float RestAngle = -115f;
        public Color TrailColor = new Color(1f, 0.96f, 0.88f, 0.55f);

        [Header("Kind")]
        public WeaponKind Kind = WeaponKind.Melee;

        [Header("Melee")]
        public MeleeStrike[] Strikes = new MeleeStrike[0];
        [Tooltip("Time after a strike's recovery in which the next input continues the combo.")]
        [Min(0f)] public float ComboWindow = 0.35f;
        [Tooltip("Hits closer than this always connect, whatever the angle.")]
        [Min(0f)] public float PointBlankRadius = 0.45f;
        [Tooltip("Strikes cut enemy projectiles out of the air.")]
        public bool CanParry = true;
        [Tooltip("Melee: every swing also fires this projectile while the player is at full health (Guardian's Blade).")]
        public bool BeamAtFullHealth;

        [Header("Own attack animation (optional; the body frames already hold this weapon)")]
        public Sprite[] AttackSide = new Sprite[0];
        public Sprite[] AttackUp = new Sprite[0];
        public Sprite[] AttackDown = new Sprite[0];
        [Tooltip("The side frames are drawn facing left.")]
        public bool AttackSideFacesLeft;

        [Header("Ranged (or the full-health beam)")]
        public Projectile ProjectilePrefab;
        public ProjectileDataSO ProjectileData;
        [Tooltip("Shots per second at base attack speed.")]
        [Min(0.1f)] public float ShotsPerSecond = 1.6f;
        [Range(0f, 1f)] public float MoveSpeedScaleWhileFiring = 0.8f;

        // ------------------------------------------------------------------ comparison stats

        /// <summary>Average damage per second while attacking non-stop (base stats).</summary>
        public float DamagePerSecond
        {
            get
            {
                if (Kind == WeaponKind.Ranged) return ProjectileData != null ? ProjectileData.Damage * ShotsPerSecond : 0f;
                float dmg = 0f, time = 0f;
                foreach (MeleeStrike s in Strikes) { dmg += s.Damage; time += s.Windup + s.Active + s.Recovery; }
                return time > 0f ? dmg / time : 0f;
            }
        }

        /// <summary>Attacks per second.</summary>
        public float AttackSpeed
        {
            get
            {
                if (Kind == WeaponKind.Ranged) return ShotsPerSecond;
                float time = 0f;
                foreach (MeleeStrike s in Strikes) time += s.Windup + s.Active + s.Recovery;
                return time > 0f ? Strikes.Length / time : 0f;
            }
        }

        /// <summary>How far it hits, in world units.</summary>
        public float Reach
        {
            get
            {
                if (Kind == WeaponKind.Ranged) return ProjectileData != null ? ProjectileData.Speed * ProjectileData.Lifetime : 0f;
                float r = 0f;
                foreach (MeleeStrike s in Strikes) r = Mathf.Max(r, s.Range + (s.Thrust ? s.ThrustReach : 0f));
                return r;
            }
        }
    }
}
