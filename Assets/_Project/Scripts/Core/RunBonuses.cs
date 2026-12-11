namespace Elevator.Core
{
    /// <summary>
    /// Run-wide bonuses that other assemblies read without knowing about the player's items
    /// (set by the player's item effects).
    /// </summary>
    public static class RunBonuses
    {
        /// <summary>Multiplies enemies' chance to drop a candy heart (Double Rewards: 2).</summary>
        public static float DropMultiplier = 1f;
    }
}
