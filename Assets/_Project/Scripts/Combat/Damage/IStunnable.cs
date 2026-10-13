namespace Elevator.Combat
{
    /// <summary>Can be frozen in place (EMP Blast, Charger wall impact).</summary>
    public interface IStunnable
    {
        bool IsStunned { get; }
        void Stun(float seconds);
    }
}
