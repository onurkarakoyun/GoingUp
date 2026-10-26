using System.Collections.Generic;
using Elevator.Core.Map;
using Elevator.Enemies;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Floor 2, the circus: layout from the concept map (7.jpeg). One mini-boss (Karl, Eurl &amp; Hawnk),
    /// end boss Amorphioso, a weapon room, an optional challenge and two secrets. Built by the same
    /// map/scene builders as floor 1.
    /// </summary>
    public static partial class ProjectSetup
    {
        // x = column, y = row (down), as drawn. Tier grows with distance from the elevator (3,4).
        private static readonly (int x, int y, MapRoomKind kind, MapRoomContent content, string console, int tier)[] Floor2Rooms =
        {
            (3, 4, MapRoomKind.Start, MapRoomContent.None, null, 0),

            (2, 4, MapRoomKind.Normal, MapRoomContent.Arena, null, 1),
            (4, 4, MapRoomKind.Normal, MapRoomContent.Arena, null, 1),
            (4, 3, MapRoomKind.Normal, MapRoomContent.Console, "wire_match", 1),
            (5, 3, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (4, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (5, 2, MapRoomKind.Normal, MapRoomContent.Console, "memory_relay", 2),
            (3, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (2, 2, MapRoomKind.Normal, MapRoomContent.Console, "pressure_valve", 2),
            (1, 3, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (0, 3, MapRoomKind.Normal, MapRoomContent.Console, "wire_match", 2),
            (4, 1, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),
            (5, 1, MapRoomKind.Normal, MapRoomContent.Console, "pressure_valve", 2),
            (6, 1, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),
            (7, 1, MapRoomKind.Normal, MapRoomContent.Console, "memory_relay", 3),
            (8, 1, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),
            (9, 1, MapRoomKind.Normal, MapRoomContent.Console, "wire_match", 3),
            (5, 0, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),

            (6, 2, MapRoomKind.MiniBoss, MapRoomContent.None, null, 0),
            (3, 1, MapRoomKind.EndBoss, MapRoomContent.None, null, 0),
            (2, 3, MapRoomKind.Weapon, MapRoomContent.None, null, 0),
            (6, 3, MapRoomKind.Challenge, MapRoomContent.None, null, 0),

            (2, 1, MapRoomKind.Hidden, MapRoomContent.None, null, 0),
            (6, 0, MapRoomKind.Hidden, MapRoomContent.None, null, 0),
        };

        private static readonly (Vector2Int hidden, Vector2Int from)[] Floor2Cracks =
        {
            (new Vector2Int(2, 1), new Vector2Int(2, 2)),
            (new Vector2Int(6, 0), new Vector2Int(6, 1)),
        };

        private static FloorSpec Floor2Spec => new FloorSpec
        {
            MapAsset = "FloorMap_F2",
            ScenePath = ScenesDir + "/Floor_02.unity",
            ElevatorLabel = "2",
            Rooms = Floor2Rooms,
            Cracks = Floor2Cracks,
            ChallengeEntrance = (new Vector2Int(6, 3), new Vector2Int(5, 3)),
            ItemRooms = new[] { new Vector2Int(6, 0) }, // "hidden room that has items"
            RoomTablePrefix = "SpawnTable_F1_Room",
            EscapeTable = "SpawnTable_F1_Escape",
            Arena = CircusArenaWaves,
            Challenge = CircusChallengeWaves,
            Hazard = (cell, tier) => tier == 3,
            MiniBoss = (cell, c) => ("Enemy_MiniBoss_Circus", c + new Vector2(3f, 0f)),
            EndBossDef = "Enemy_EndBoss_Circus",
            EndBossLabel = "AMORPHIOSO",
            EndBossKey = "room.endboss.circus",
            RepairItemId = "repair_button_floor3"
        };

        /// <summary>Floor 2 map data (spawn tables and waves are the shared circus ones).</summary>
        private static void CreateFloor02Assets() => CreateFloorMap(Floor2Spec);

        private static string BuildFloor02Scene() => BuildFloorScene(Floor2Spec);
    }
}
