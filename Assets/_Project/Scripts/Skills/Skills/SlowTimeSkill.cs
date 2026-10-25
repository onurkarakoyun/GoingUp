using Elevator.Core.Timing;
using Elevator.Player;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Q: the world slows down for a few seconds; you keep moving at full speed.</summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Slow Time", fileName = "Skill_SlowTime")]
    public sealed class SlowTimeSkill : SkillData
    {
        [Range(0.1f, 1f)] public float TimeScale = 0.4f;
        [Tooltip("Real-time seconds.")]
        [Min(0.1f)] public float Seconds = 3f;

        public override bool Execute(GameObject caster)
        {
            GameTime.SlowMotion(TimeScale, Seconds);
            if (caster.TryGetComponent(out PlayerMotor2D motor)) motor.IgnoreSlowMotionFor(Seconds);
            return true;
        }
    }
}
