namespace Elevator.Combat
{
    /// <summary>Something whose movement a hit can slow down (the Cold Gun).</summary>
    public interface ISlowable
    {
        /// <summary>Move at <paramref name="speedScale"/> (0..1) of normal speed for a while. Stronger/longer wins.</summary>
        void Slow(float speedScale, float seconds);
    }
}
