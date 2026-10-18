namespace Elevator.Rooms
{
    public enum RoomType
    {
        /// <summary>Elevator lobby: never locks.</summary>
        Hub,
        /// <summary>Locks on entry until its console is solved; spawner runs meanwhile.</summary>
        Combat,
        /// <summary>Locks on entry until the mini-boss dies.</summary>
        MiniBoss,
        /// <summary>Locks on entry until a fixed wave of enemies is dead.</summary>
        Arena,
        /// <summary>Never locks; holds free rewards (hidden rooms).</summary>
        Treasure,
        /// <summary>Never locks; pick 1 of N (upgrade / weapon rooms).</summary>
        Choice,
        /// <summary>Locks on entry for several escalating waves; big reward on clear.</summary>
        Challenge,
        /// <summary>Walk-through until its seal opens (all mini-bosses dead), then a boss fight.</summary>
        EndBoss
    }

    public enum RoomState
    {
        Dormant,
        Active,
        Cleared
    }
}
