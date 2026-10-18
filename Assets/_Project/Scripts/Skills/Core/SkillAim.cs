using Elevator.Player;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Shared direction helpers for skills.</summary>
    public static class SkillAim
    {
        /// <summary>Movement direction (falls back to last move direction).</summary>
        public static Vector2 Move(GameObject caster)
        {
            return caster.TryGetComponent(out PlayerMotor2D motor) ? motor.LastMoveDirection : Vector2.down;
        }

        /// <summary>Facing used for attacks: the sword's facing, else movement.</summary>
        public static Vector2 Facing(GameObject caster)
        {
            if (caster.TryGetComponent(out PlayerWeapon sword) && sword.Facing.sqrMagnitude > 0.01f)
            {
                return sword.Facing;
            }
            return Move(caster);
        }
    }
}
