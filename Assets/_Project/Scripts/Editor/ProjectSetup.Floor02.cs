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
            RoomTablePrefix = "SpawnTable_F2_Room",
            EscapeTable = "SpawnTable_F2_Escape",
            Arena = Floor2ArenaWaves,
            Challenge = Floor2ChallengeWaves,
            Hazard = (cell, tier) => tier == 3,
            MiniBoss = (cell, c) => ("Enemy_MiniBoss_Circus", c + new Vector2(3f, 0f)),
            EndBossDef = "Enemy_EndBoss_Circus",
            EndBossLabel = "AMORPHIOSO",
            EndBossKey = "room.endboss.circus",
            RepairItemId = "repair_button_floor3"
        };

        /// <summary>Map data and spawn tables (needs the circus enemies).</summary>
        private static void CreateFloor02Assets()
        {
            CreateFloorMap(Floor2Spec);
            var blingo = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            var screw = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset");
            var bigshot = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");
            var chaser = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Chaser.asset");
            DefineTable("SpawnTable_F2_Room1", 4, new Vector2(1.6f, 2.6f), (blingo, 2f), (chaser, 1f));
            DefineTable("SpawnTable_F2_Room2", 4, new Vector2(1.8f, 2.8f), (bigshot, 2f), (blingo, 1.5f));
            DefineTable("SpawnTable_F2_Room3", 5, new Vector2(1.6f, 2.6f), (blingo, 2f), (bigshot, 1.5f), (screw, 0.6f));
            DefineTable("SpawnTable_F2_Escape", 5, new Vector2(0.8f, 1.4f), (blingo, 3f), (chaser, 2f));
            var escape = Load<SpawnTableSO>(DataEnemies + "/SpawnTable_F2_Escape.asset");
            escape.InitialDelay = 0.4f;
            escape.TelegraphSeconds = 0.5f;
            EditorUtility.SetDirty(escape);
        }

        private static List<Wave> Floor2ArenaWaves(int tier)
        {
            var blingo = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            var screw = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset");
            var bigshot = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");
            var chaser = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Chaser.asset");
            switch (tier)
            {
                case 1:
                    return new List<Wave> { MakeWave(0.6f, (blingo, 2), (bigshot, 1)) };
                case 2:
                    return new List<Wave> { MakeWave(0.6f, (blingo, 2), (bigshot, 2), (screw, 1)) };
                default:
                    return new List<Wave>
                    {
                        MakeWave(0.6f, (screw, 2), (bigshot, 2)),
                        MakeWave(1f, (blingo, 2), (chaser, 2))
                    };
            }
        }

        private static List<Wave> Floor2ChallengeWaves()
        {
            var blingo = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            var screw = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset");
            var bigshot = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");
            var chaser = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Chaser.asset");
            return new List<Wave>
            {
                MakeWave(0.8f, (blingo, 4), (chaser, 2)),
                MakeWave(1.2f, (bigshot, 3), (screw, 2)),
                MakeWave(1.4f, (screw, 2), (bigshot, 2), (blingo, 3), (chaser, 2))
            };
        }

        private static string BuildFloor02Scene() => BuildFloorScene(Floor2Spec);
    }
}
