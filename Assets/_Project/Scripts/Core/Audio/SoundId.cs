namespace Elevator.Core.Audio
{
    /// <summary>Every sound the game can request. The clip behind each id lives in SoundLibrarySO.</summary>
    public enum SoundId
    {
        None = 0,

        // UI / menu
        UiHover = 10,
        UiClick = 11,
        UiPause = 16,
        ElevatorDing = 12,
        GrateDoor = 13,
        ElevatorRumble = 14,
        PowerDown = 15,

        // Combat
        Shoot = 30,
        HitEnemy = 31,
        EnemyDeath = 35,
        PlayerHurt = 32,
        SwordSwing = 33,
        SwordParry = 34,

        // Mini-games
        MiniGameClick = 50,
        MiniGameSpark = 51,
        MiniGameComplete = 52,

        // Floor events
        EscapeSiren = 70,
        EscapeSirenUrgent = 71,
        RoomClear = 72,
        ItemPickup = 73,
        WallCrack = 74,

        // Ambience
        AmbIndustrialDrone = 100
    }
}
