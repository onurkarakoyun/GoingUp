namespace Elevator.Combat
{
    public interface IDamageable
    {
        Faction Faction { get; }
        bool IsAlive { get; }

        /// <summary>Returns true if the hit was applied (not blocked by i-frames, faction, death).</summary>
        bool TakeDamage(in DamageInfo info);
    }
}
