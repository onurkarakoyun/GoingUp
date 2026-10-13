namespace Elevator.Combat
{
    /// <summary>Component that can veto incoming damage (i-frames, shields, phases).</summary>
    public interface IDamageGate
    {
        bool CanReceiveDamage(in DamageInfo info);
    }
}
