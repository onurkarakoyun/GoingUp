namespace Elevator.Rooms
{
    public enum RoomType
    {
        /// <summary>Elevator lobby: never locks.</summary>
        Hub,
        /// <summary>Locks on entry until its console is solved; spawner runs meanwhile.</summary>
        Combat,
        /// <summary>Locks on entry until the mini-boss dies.</summary>
        MiniBoss
    }

    public enum RoomState
    {
        Dormant,
        Active,
        Cleared
    }
}
