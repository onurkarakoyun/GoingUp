using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>Payload for floating damage / heal numbers.</summary>
    public readonly struct DamageNumberEvent
    {
        public readonly Vector3 WorldPosition;
        public readonly float Amount;
        public readonly Faction TargetFaction;
        public readonly bool IsHeal;

        public DamageNumberEvent(Vector3 worldPosition, float amount, Faction targetFaction, bool isHeal)
        {
            WorldPosition = worldPosition;
            Amount = amount;
            TargetFaction = targetFaction;
            IsHeal = isHeal;
        }
    }
}
