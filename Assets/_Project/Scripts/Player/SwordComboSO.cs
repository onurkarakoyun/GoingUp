using System;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>One strike of the sword combo. Timings are at base attack speed.</summary>
    [Serializable]
    public sealed class SwordStrike
    {
        public string Name = "Slash";

        [Header("Hit")]
        [Min(0f)] public float Damage = 10f;
        [Tooltip("Reach from the player's center.")]
        [Min(0.1f)] public float Range = 1.35f;
        [Range(10f, 360f)] public float ArcDegrees = 110f;
        [Tooltip("Light on slashes so the combo keeps connecting; the thrust finisher pushes back.")]
        [Min(0f)] public float Knockback = 1.5f;

        [Header("Timing (seconds at base speed)")]
        [Min(0f)] public float Windup = 0.05f;
        [Min(0.01f)] public float Active = 0.1f;
        [Min(0f)] public float Recovery = 0.12f;

        [Header("Motion")]
        [Tooltip("Sword angle relative to the aim at the start / end of the swing.")]
        public float SwingFrom = 70f;
        public float SwingTo = -70f;
        [Tooltip("Thrust: the blade stabs forward instead of sweeping.")]
        public bool Thrust;
        [Min(0f)] public float ThrustReach = 0.45f;
        [Min(0f)] public float LungeSpeed;
        [Min(0f)] public float LungeSeconds;
        [Range(0f, 1f)] public float MoveSpeedScale = 0.55f;
    }

    /// <summary>
    /// The player's sword: a 3-hit combo (slash, back-slash, thrust). The next strike chains if
    /// attack is pressed/held before the combo window closes; otherwise it restarts at strike 1.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Player/Sword Combo", fileName = "SwordCombo")]
    public sealed class SwordComboSO : ScriptableObject
    {
        public SwordStrike[] Strikes =
        {
            new SwordStrike { Name = "Slash", Damage = 10f, Range = 1.35f, ArcDegrees = 110f, Knockback = 1.5f, SwingFrom = 75f, SwingTo = -75f },
            new SwordStrike { Name = "Back Slash", Damage = 10f, Range = 1.35f, ArcDegrees = 110f, Knockback = 1.5f, SwingFrom = -75f, SwingTo = 75f },
            new SwordStrike
            {
                Name = "Thrust", Damage = 18f, Range = 1.75f, ArcDegrees = 40f, Knockback = 7f,
                Windup = 0.09f, Active = 0.12f, Recovery = 0.22f, SwingFrom = 0f, SwingTo = 0f,
                Thrust = true, ThrustReach = 0.55f, LungeSpeed = 9f, LungeSeconds = 0.08f, MoveSpeedScale = 0.3f
            }
        };

        [Tooltip("Time after a strike's recovery in which the next input continues the combo.")]
        [Min(0f)] public float ComboWindow = 0.35f;

        [Tooltip("Hits closer than this always connect, whatever the angle (enemies on top of you).")]
        [Min(0f)] public float PointBlankRadius = 0.45f;
    }
}
