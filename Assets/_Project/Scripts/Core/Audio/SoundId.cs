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
        SkillReady = 17,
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
        Heartbeat = 75,
        Stamp = 76,
        DoorSlam = 77,
        VendBuy = 78,
        VendDeny = 79,

        // Ambience
        AmbIndustrialDrone = 100,

        // Music (looped through the ambience channel)
        MusicMenu = 110,
        MusicExplore = 111,
        MusicCombat = 112,
        MusicBoss = 113,
        MusicDeath = 114
    }
}
