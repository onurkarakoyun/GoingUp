using Elevator.Combat;
using Elevator.Core.Targeting;
using Elevator.Player;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// Space: short directional burst with i-frames. Leaves a mirror decoy at the start
    /// point that pulls enemy aggro for a few seconds.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Mirror Dash", fileName = "Skill_MirrorDash")]
    public sealed class MirrorDashSkill : SkillData
    {
        [Header("Dash")]
        [Min(0f)] public float DashSpeed = 16f;
        [Min(0.01f)] public float DashDuration = 0.16f;
        [Min(0f)] public float InvulnerabilitySeconds = 0.3f;

        [Header("Decoy")]
        public TargetRegistrySO TargetRegistry;
        [Min(0f)] public float DecoyLifetime = 2f;
        [Tooltip("Higher than the player's priority (0) so enemies switch to the decoy.")]
        public int DecoyPriority = 100;
        public Color DecoyTint = new Color(0.55f, 0.8f, 1f, 0.7f);

        public override bool Execute(GameObject caster)
        {
            if (!caster.TryGetComponent(out PlayerMotor2D motor)) return false;

            Vector2 direction = SkillAim.Move(caster);
            SpriteRenderer body = caster.GetComponentInChildren<SpriteRenderer>();

            MirrorDecoy.Spawn(caster.transform.position, body, TargetRegistry, DecoyPriority, DecoyLifetime, DecoyTint);

            motor.Dash(direction * DashSpeed, DashDuration);
            if (caster.TryGetComponent(out InvulnerabilityWindow iFrames)) iFrames.Activate(InvulnerabilitySeconds);
            return true;
        }
    }
}
