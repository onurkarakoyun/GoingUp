using UnityEngine;

namespace Elevator.Combat
{
    public interface IKnockbackReceiver
    {
        void ApplyKnockback(Vector2 impulse);
    }
}
