namespace Elevator.Combat
{
    public interface IHealable
    {
        void Heal(float amount);

        /// <summary>Raises max health. If healByAmount is true, current health rises by the same amount.</summary>
        void IncreaseMaxHealth(float amount, bool healByAmount);
    }
}
