namespace Elevator.Combat
{
    /// <summary>Component that changes incoming damage (defense, vulnerability).</summary>
    public interface IDamageModifier
    {
        /// <summary>Lower runs first.</summary>
        int Order { get; }
        float Modify(float amount, in DamageInfo info);
    }
}
