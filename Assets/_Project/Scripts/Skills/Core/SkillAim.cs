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

        /// <summary>Facing used for attacks: last shot direction, else movement.</summary>
        public static Vector2 Facing(GameObject caster)
        {
            if (caster.TryGetComponent(out PlayerShooter shooter) && shooter.LastShotDirection.sqrMagnitude > 0.01f)
            {
                return shooter.LastShotDirection;
            }
            return Move(caster);
        }
    }
}
