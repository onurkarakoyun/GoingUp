using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>Immutable description of one hit.</summary>
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector2 Direction;
        public readonly float KnockbackForce;
        public readonly Vector2 HitPoint;
        public readonly Faction SourceFaction;
        public readonly GameObject Source;

        public DamageInfo(float amount, Vector2 direction, float knockbackForce, Vector2 hitPoint,
                          Faction sourceFaction, GameObject source)
        {
            Amount = amount;
            Direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.zero;
            KnockbackForce = knockbackForce;
            HitPoint = hitPoint;
            SourceFaction = sourceFaction;
            Source = source;
        }

        public DamageInfo WithAmount(float amount) =>
            new DamageInfo(amount, Direction, KnockbackForce, HitPoint, SourceFaction, Source);
    }
}
