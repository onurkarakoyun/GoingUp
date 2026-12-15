using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.Interaction;
using Elevator.Core.Map;
using Elevator.Enemies;
using Elevator.Input;
using Elevator.Items;
using Elevator.MiniGames;
using Elevator.Player;
using Elevator.Rooms;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Floor 1 from the hand-drawn design sheet: 27 rooms on a 9x5 grid, two mini-bosses, a
    /// sealed end boss, upgrade / weapon / challenge rooms and four hidden rooms behind
    /// cracked walls. The layout lives in FloorMap_F1 (data); the scene is generated from it.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string DataMap = Root + "/Data/Map";

        // x = column, y = row (down), as drawn on the 24.07.2026 sketch. Tier = arena difficulty (1..3).
        // The coloured rooms are the painted puzzle rooms; every other room is a plain arena.
        private static readonly (int x, int y, MapRoomKind kind, MapRoomContent content, string console, int tier)[] Floor1Rooms =
        {
            (0, 2, MapRoomKind.Start, MapRoomContent.None, null, 0),

            (1, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 1),
            (2, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 1),
            (4, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (5, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (2, 1, MapRoomKind.Normal, MapRoomContent.Arena, null, 1),
            (2, 0, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (3, 0, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (4, 1, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),
            (6, 0, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),
            (6, 1, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),

            (4, 0, MapRoomKind.Normal, MapRoomContent.Puzzle, "chess", 0),
            (3, 2, MapRoomKind.Normal, MapRoomContent.Puzzle, "bedroom", 0), // swapped with the mini-boss (playtest)
            (5, 3, MapRoomKind.Normal, MapRoomContent.Puzzle, "cup", 0),
            (5, 4, MapRoomKind.Normal, MapRoomContent.Puzzle, "abandoned", 0),

            (1, 1, MapRoomKind.Normal, MapRoomContent.Arena, null, 1),
            (1, 3, MapRoomKind.Normal, MapRoomContent.Arena, null, 1),

            (5, 1, MapRoomKind.MiniBoss, MapRoomContent.None, null, 0),
            (4, 3, MapRoomKind.Normal, MapRoomContent.Arena, null, 2),  // was the item room: FloorItemScatter switched its offer off, so it stood empty
            (5, 0, MapRoomKind.Weapon, MapRoomContent.None, null, 0),

            // Boss block on the right: the boss room and the three rooms under it.
            (7, 1, MapRoomKind.EndBoss, MapRoomContent.None, null, 0),
            (7, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),
            (8, 2, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),
            (8, 3, MapRoomKind.Normal, MapRoomContent.Arena, null, 3),

            (5, 5, MapRoomKind.Hidden, MapRoomContent.None, null, 0), // secret, through the tear in the abandoned room's lower-left
            (7, 0, MapRoomKind.Hidden, MapRoomContent.None, "fur", 0),  // behind the boss, through her fur: holds the floor-2 button
        };

        // Hidden room -> the neighbour it opens from (a plain doorway on this floor: OpenSecrets).
        private static readonly (Vector2Int hidden, Vector2Int from)[] Floor1Cracks =
        {
            (new Vector2Int(5, 5), new Vector2Int(5, 4)),
            (new Vector2Int(7, 0), new Vector2Int(7, 1)),
        };

        // Painted rooms only open where their picture has a doorway.
        private static readonly Dictionary<Vector2Int, Side[]> Floor1DoorSides = new Dictionary<Vector2Int, Side[]>
        {
            [new Vector2Int(0, 2)] = new[] { Side.East },
            [new Vector2Int(4, 0)] = new[] { Side.West, Side.East },
            [new Vector2Int(3, 2)] = new[] { Side.West, Side.East }, // the bedroom's south doorway stays shut here
            [new Vector2Int(5, 3)] = new[] { Side.West, Side.North, Side.South },
            [new Vector2Int(5, 4)] = new[] { Side.North, Side.South },
            [new Vector2Int(7, 1)] = new[] { Side.West, Side.South, Side.North },
            [new Vector2Int(7, 0)] = new[] { Side.South },
        };

        // No challenge room on this floor.
        private static readonly (Vector2Int room, Vector2Int onlyFrom) Floor1ChallengeEntrance =
            (new Vector2Int(-99, -99), new Vector2Int(-99, -99));

        private static Vector2 CellCenter(Vector2Int cell) => new Vector2(cell.x * RoomW, -cell.y * RoomH);

        /// <summary>Everything that differs between floors; the map and scene builders are shared.</summary>
        private sealed class FloorSpec
        {
            public string MapAsset;
            public string ScenePath;
            public string ElevatorLabel;
            public (int x, int y, MapRoomKind kind, MapRoomContent content, string console, int tier)[] Rooms;
            public (Vector2Int hidden, Vector2Int from)[] Cracks;
            public (Vector2Int room, Vector2Int onlyFrom) ChallengeEntrance;
            /// <summary>Hidden rooms that hold an item (the others hold health).</summary>
            public Vector2Int[] ItemRooms;
            /// <summary>Console-room stream table prefix; the tier (1..3) is appended.</summary>
            public string RoomTablePrefix;
            public string EscapeTable;
            public System.Func<int, List<Wave>> Arena;
            public System.Func<List<Wave>> Challenge;
            public System.Func<Vector2Int, int, bool> Hazard;
            /// <summary>Mini-boss definition and spawn position for a mini-boss cell (room centre given).</summary>
            public System.Func<Vector2Int, Vector2, (string def, Vector2 pos)> MiniBoss;
            public string EndBossDef, EndBossLabel, EndBossKey;
            /// <summary>Repair part the end-boss room drops (installs the next floor's button).</summary>
            public string RepairItemId;
            /// <summary>Secret rooms open through a plain doorway instead of a cracked wall.</summary>
            public bool OpenSecrets;
            /// <summary>Optional: may a room open a door on this side? (painted rooms)</summary>
            public System.Func<Vector2Int, Side, bool> AllowSide;
        }

        private static FloorSpec Floor1Spec => new FloorSpec
        {
            MapAsset = "FloorMap_F1",
            ScenePath = ScenesDir + "/Floor_01.unity",
            ElevatorLabel = "1",
            Rooms = Floor1Rooms,
            Cracks = Floor1Cracks,
            ChallengeEntrance = Floor1ChallengeEntrance,
            ItemRooms = new Vector2Int[0], // items are out for now: the secret room holds health
            RoomTablePrefix = "SpawnTable_F1_Room",
            EscapeTable = "SpawnTable_F1_Escape",
            Arena = CircusArenaWaves,
            Challenge = CircusChallengeWaves,
            Hazard = (cell, tier) => false,
            MiniBoss = (cell, c) => ("Enemy_MiniBoss_Circus", c + new Vector2(3f, 0f)),
            EndBossDef = "Enemy_EndBoss_Velour",
            EndBossLabel = "MADAM VELOUR",
            EndBossKey = "room.endboss.velour",
            RepairItemId = "repair_button_floor2",
            OpenSecrets = true,
            AllowSide = (cell, side) => !Floor1DoorSides.TryGetValue(cell, out Side[] sides) || System.Array.IndexOf(sides, side) >= 0
        };

        // =============================================================== data

        private static FloorMapSO CreateFloor01Map() => CreateFloorMap(Floor1Spec);

        private static FloorMapSO CreateFloorMap(FloorSpec spec)
        {
            EnsureFolder(DataMap);
            var map = GetOrCreate<FloorMapSO>(DataMap, spec.MapAsset);
            map.Rooms = new List<MapRoom>();
            foreach (var r in spec.Rooms)
            {
                map.Rooms.Add(new MapRoom
                {
                    Id = $"{r.kind}_{r.x}_{r.y}",
                    Cell = new Vector2Int(r.x, r.y),
                    Kind = r.kind,
                    Content = r.content,
                    Console = r.console
                });
            }

            // Doors between every pair of neighbours, except hidden rooms (cracked walls)
            // and the challenge room (one entrance only).
            map.Links = new List<MapLink>();
            var dirs = new[] { Vector2Int.right, Vector2Int.up }; // grid y is "down" but only adjacency matters
            foreach (MapRoom a in map.Rooms)
            {
                foreach (Vector2Int d in dirs)
                {
                    MapRoom b = map.Find(a.Cell + d);
                    if (b == null) continue;
                    if (a.Kind == MapRoomKind.Hidden || b.Kind == MapRoomKind.Hidden) continue;
                    if (IsChallengeBlocked(a.Cell, b.Cell, spec.ChallengeEntrance)) continue;
                    if (spec.AllowSide != null && (!spec.AllowSide(a.Cell, SideToward(a.Cell, b.Cell)) || !spec.AllowSide(b.Cell, SideToward(b.Cell, a.Cell)))) continue;
                    map.Links.Add(new MapLink { A = a.Cell, B = b.Cell, Type = MapLinkType.Door });
                }
            }
            foreach (var c in spec.Cracks)
            {
                map.Links.Add(new MapLink { A = c.from, B = c.hidden, Type = spec.OpenSecrets ? MapLinkType.Door : MapLinkType.CrackedWall });
            }
            EditorUtility.SetDirty(map);
            return map;
        }

        private static bool IsChallengeBlocked(Vector2Int a, Vector2Int b, (Vector2Int room, Vector2Int onlyFrom) entrance)
        {
            var (room, onlyFrom) = entrance;
            if (a == room) return b != onlyFrom;
            if (b == room) return a != onlyFrom;
            return false;
        }

        /// <summary>Second mini-boss, end boss, wave/escape tables, new items.</summary>
        private static void CreateFloor01MapAssets()
        {
            CreateExtraItems();
        }

        private static Wave MakeWave(float delay, params (EnemyDefinitionSO def, int count)[] entries)
        {
            var w = new Wave { Delay = delay };
            foreach (var e in entries) w.Entries.Add(new WaveEntry { Enemy = e.def, Count = e.count });
            return w;
        }

        // =============================================================== scene

        private static string BuildFloor01Scene() => BuildPaintedFloorScene(Floor1Spec);

        private static string BuildFloorScene(FloorSpec spec)
        {
            string path = spec.ScenePath;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            var f = new FloorAssets
            {
                A = CreateAssets(),
                EnemyPrefab = Load<GameObject>(PrefabsEnemies + "/Enemy.prefab").GetComponent<EnemyBase>(),
                PickupPrefab = Load<GameObject>(PrefabsItems + "/ItemPickup.prefab").GetComponent<ItemPickup2D>(),
                RoomEntered = Load<RoomEnteredChannelSO>(DataEvents + "/RoomEntered.asset"),
                BossHealth = Load<HealthChangedChannelSO>(DataEvents + "/BossHealthChanged.asset"),
                WireMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture)
            };
            FloorMapSO map = Load<FloorMapSO>($"{DataMap}/{spec.MapAsset}.asset");
            _roomTheme = "Floor" + spec.ElevatorLabel;

            Transform systems = new GameObject("--- Systems").transform;
            Transform roomsRoot = new GameObject("--- Rooms").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform cameras = new GameObject("--- Cameras").transform;

            // Every item drops once, from a random room left of the boss side.
            var scatter = new GameObject("ItemScatter").AddComponent<FloorItemScatter>();
            scatter.transform.SetParent(systems, false);
            Set(scatter, "pool", f.A.ItemDatabase);
            Set(scatter, "pickupPrefab", f.PickupPrefab);
            Set(scatter, "runState", f.A.RunState);
            Transform ui = new GameObject("--- UI").transform;
            AddGlobalLight(systems);
            AudioSetup.AddFloorMusic(systems);

            // ---------------- doors and cracked walls (shared between two rooms)
            Transform linksRoot = new GameObject("Doors").transform;
            linksRoot.SetParent(roomsRoot, false);
            var doorsByRoom = new Dictionary<Vector2Int, List<RoomDoor>>();
            var openSides = new Dictionary<Vector2Int, HashSet<Side>>();
            foreach (MapRoom r in map.Rooms)
            {
                doorsByRoom[r.Cell] = new List<RoomDoor>();
                openSides[r.Cell] = new HashSet<Side>();
            }

            foreach (MapLink link in map.Links)
            {
                Vector2 a = CellCenter(link.A), b = CellCenter(link.B);
                Vector2 mid = (a + b) * 0.5f;
                bool vertical = link.A.x == link.B.x; // rooms stacked -> horizontal door
                openSides[link.A].Add(SideToward(link.A, link.B));
                openSides[link.B].Add(SideToward(link.B, link.A));

                if (link.Type == MapLinkType.CrackedWall)
                {
                    Vector2Int hidden = map.Find(link.A).Kind == MapRoomKind.Hidden ? link.A : link.B;
                    CreateCrackedWall(linksRoot, $"Cracked_{link.A.x}{link.A.y}_{link.B.x}{link.B.y}", mid, vertical, hidden, f);
                    continue;
                }

                RoomDoor door = CreateDoor(linksRoot, $"Door_{link.A.x}{link.A.y}_{link.B.x}{link.B.y}", mid, horizontal: vertical);
                MapRoom ra = map.Find(link.A), rb = map.Find(link.B);
                if (ra.Kind == MapRoomKind.Challenge || rb.Kind == MapRoomKind.Challenge) TintDoorFrame(door, new Color(1f, 0.5f, 0.15f));
                if (ra.Kind == MapRoomKind.EndBoss || rb.Kind == MapRoomKind.EndBoss) TintDoorFrame(door, new Color(0.75f, 0.1f, 0.12f));
                AddDoorIcons(door.transform, ra, rb, mid);
                doorsByRoom[link.A].Add(door);
                doorsByRoom[link.B].Add(door);
            }

            // ---------------- rooms
            var rooms = new List<RoomController>();
            Vector2 startCenter = Vector2.zero;
            EnemyBase endBoss = null;
            foreach (MapRoom r in map.Rooms)
            {
                var info = System.Array.Find(spec.Rooms, t => t.x == r.Cell.x && t.y == r.Cell.y);
                Vector2 c = CellCenter(r.Cell);
                RoomType type = ToRoomType(r);
                RoomController room = CreateRoom(roomsRoot, r.Id, c, type, f, new List<Side>(openSides[r.Cell]).ToArray());
                rooms.Add(room);
                Set(room, "cell", r.Cell);
                Set(room, "mapChannel", f.A.MapEvents);
                TintRoomFloor(room, r.Kind);
                if (r.Kind != MapRoomKind.Start) ApplyRoomArt(room, openSides[r.Cell], (r.Cell.x * 7 + r.Cell.y * 3) % 3, doorsByRoom[r.Cell]);

                ContinuousSpawner streamer = null;
                WaveSpawner waves = null;
                ConsoleSlot console = null;
                EnemyBase boss = null;
                var reveal = new List<GameObject>();

                switch (r.Kind)
                {
                    case MapRoomKind.Start:
                        startCenter = c;
                        // The first room IS the elevator: the cabin interior, doors open toward the floor.
                        // Painted cabin interior when the art exists (Rooms/Elevator_Room0), procedural otherwise.
                        bool painted = RoomBackground("Elevator", 0) != null;
                        if (painted) ApplyRoomArt(room, openSides[r.Cell], 0, null, "Elevator");
                        BuildElevatorInterior(room.transform, c, new List<Side>(openSides[r.Cell])[0], spec.ElevatorLabel, painted);
                        break;

                    case MapRoomKind.Normal:
                        if (r.Content == MapRoomContent.Console)
                        {
                            // Room centre (a bit low, below the wall face): every door lane stays open around it.
                            Vector2 pos = c + new Vector2(0f, -0.4f);
                            // Pool: the room picks a console at runtime (least used on the floor / in the run).
                            console = BuildConsoleSlot(room.transform, pos, f, "", (r.Cell.x + r.Cell.y) % 2 == 0 ? 3.4f : -3.4f); // opposite the vending machine
                            streamer = CreateRoomSpawner(room.transform, c, $"{spec.RoomTablePrefix}{Mathf.Clamp(info.tier, 1, 3)}", f);
                        }
                        else
                        {
                            waves = CreateWaveSpawner(room.transform, c, spec.Arena(info.tier), f);
                        }
                        if (spec.Hazard(r.Cell, info.tier))
                        {
                            CreateHazardStrip(room.transform, c + new Vector2(-4.5f, -1.5f), new Vector2(1.2f, 4f));
                            CreateHazardStrip(room.transform, c + new Vector2(4.5f, -1.5f), new Vector2(1.2f, 4f));
                        }
                        break;

                    case MapRoomKind.Hidden:
                        BuildHiddenReward(room.transform, c, System.Array.IndexOf(spec.ItemRooms, r.Cell) >= 0, f);
                        break;

                    case MapRoomKind.Upgrade:
                        BuildUpgradeRoom(room.transform, c, f);
                        break;

                    case MapRoomKind.Weapon:
                        BuildWeaponRoom(room.transform, c);
                        break;

                    case MapRoomKind.Challenge:
                        AddLocalizedLabel(room.transform, "CHALLENGE", "room.challenge", c + new Vector2(0f, 3.8f));
                        waves = CreateWaveSpawner(room.transform, c, spec.Challenge(), f);
                        reveal.Add(BuildRewardItem(room.transform, c, f));
                        break;

                    case MapRoomKind.MiniBoss:
                        AddLocalizedLabel(room.transform, "MINI-BOSS", "room.miniboss", c + new Vector2(0f, 4f));
                        var (miniDef, miniPos) = spec.MiniBoss(r.Cell, c);
                        boss = SpawnBoss(scene, room.transform, miniPos, miniDef, f);
                        break;

                    case MapRoomKind.EndBoss:
                        AddLocalizedLabel(room.transform, spec.EndBossLabel, spec.EndBossKey, c + new Vector2(0f, 4f));
                        boss = SpawnBoss(scene, room.transform, c, spec.EndBossDef, f);
                        endBoss = boss;
                        // One lamp per mini-boss on this floor; the seal opens when all are lit.
                        EndBossSeal seal = BuildSeal(room.transform, c, map.Rooms.FindAll(m => m.Kind == MapRoomKind.MiniBoss).Count, f);
                        Set(room, "seal", seal);
                        reveal.Add(BuildProgressionPickup(room.transform, c + new Vector2(0f, 2.6f), spec.RepairItemId, f));
                        break;
                }

                // Every normal room can be infested during the escape.
                ContinuousSpawner escape = r.Kind == MapRoomKind.Normal || r.Kind == MapRoomKind.Upgrade || r.Kind == MapRoomKind.Weapon
                    ? CreateRoomSpawner(room.transform, c, spec.EscapeTable, f, "EscapeSpawner") : null;

                var so = new SerializedObject(room);
                SerializedProperty doorList = so.FindProperty("doors");
                List<RoomDoor> roomDoors = doorsByRoom[r.Cell];
                doorList.arraySize = roomDoors.Count;
                for (int i = 0; i < roomDoors.Count; i++) doorList.GetArrayElementAtIndex(i).objectReferenceValue = roomDoors[i];
                so.FindProperty("spawner").objectReferenceValue = streamer;
                so.FindProperty("waves").objectReferenceValue = waves;
                so.FindProperty("miniGame").objectReferenceValue = null;
                so.FindProperty("consoleSlot").objectReferenceValue = console;
                so.FindProperty("boss").objectReferenceValue = boss;
                so.FindProperty("escapeSpawner").objectReferenceValue = escape;
                SerializedProperty revealList = so.FindProperty("revealOnClear");
                revealList.arraySize = reveal.Count;
                for (int i = 0; i < reveal.Count; i++) revealList.GetArrayElementAtIndex(i).objectReferenceValue = reveal[i];
                if (r.Kind == MapRoomKind.MiniBoss)
                {
                    so.FindProperty("miniBossDefeatedChannel").objectReferenceValue = f.A.MiniBossDefeated;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---------------- player, camera, HUD
            GameObject player = BuildPlayer(actors, f.A);
            player.transform.position = startCenter + new Vector2(-4f, 0f);

            BuildCamera(cameras, f.A, player.transform);
            Transform rig = cameras.GetChild(0);
            Object.DestroyImmediate(rig.GetComponent<CameraFollow2D>());
            rig.position = new Vector3(startCenter.x, startCenter.y, -10f);
            rig.GetComponentInChildren<Camera>().orthographicSize = 5.6f;
            var roomCam = rig.gameObject.AddComponent<CameraRoomController>();
            Set(roomCam, "roomEntered", f.RoomEntered);

            BuildHud(ui, f.A);
            BuildBossBar(ui, f.BossHealth);
            MinimapHUD minimap = BuildMapHud(ui, map, f.A, out EscapeTimerHUD timer);
            AddMinimapExpander(minimap, f.A);
            BuildPolishUi(ui, f.A, withSummary: true);
            BuildJuiceUi(ui, f.A, int.TryParse(spec.ElevatorLabel, out int floorNo) ? floorNo : 0);
            BuildEventSystem(systems);

            var numbers = new GameObject("DamageNumberSpawner").AddComponent<DamageNumberSpawner>();
            numbers.transform.SetParent(systems, false);
            Set(numbers, "channel", f.A.DamageNumbers);

            var raycaster = new GameObject("WorldPointerRaycaster").AddComponent<WorldPointerRaycaster>();
            raycaster.transform.SetParent(systems, false);
            Set(raycaster, "input", f.A.InputReader);
            BuildInteractPrompt(ui);

            // ---------------- escape
            var escapeGo = new GameObject("EscapeController");
            escapeGo.transform.SetParent(systems, false);
            var escapeCtrl = escapeGo.AddComponent<EscapeController>();
            Set(escapeCtrl, "escapeTriggered", f.A.EscapeTriggered);
            Set(escapeCtrl, "gameStateChanged", f.A.GameStateChanged);
            Set(escapeCtrl, "roomEntered", f.RoomEntered);
            Set(escapeCtrl, "timeLeftChannel", f.A.EscapeTimeLeft);
            Set(escapeCtrl, "ambienceChannel", AudioSetup.AmbienceChannel);
            Set(escapeCtrl, "player", player.GetComponent<Health>());
            WireEscapeAtmosphere(escapeCtrl, rig.GetComponentInChildren<Camera>().transform, f.A);
            var escSo = new SerializedObject(escapeCtrl);
            SerializedProperty roomList = escSo.FindProperty("rooms");
            roomList.arraySize = rooms.Count;
            for (int i = 0; i < rooms.Count; i++) roomList.GetArrayElementAtIndex(i).objectReferenceValue = rooms[i];
            escSo.ApplyModifiedPropertiesWithoutUndo();

            // Elevator exit trigger inside the cabin (armed only during the escape).
            var exitGo = new GameObject("ElevatorExit");
            exitGo.transform.SetParent(roomsRoot, false);
            exitGo.transform.position = startCenter;
            var exitCol = exitGo.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = new Vector2(RoomW - 5f, RoomH - 3f); // anywhere inside the cabin
            var exit = exitGo.AddComponent<ElevatorExit>();
            Set(exit, "gameStateChanged", f.A.GameStateChanged);
            Set(exit, "reachedElevator", f.A.ReachedElevator);
            Set(exit, "escape", escapeCtrl);

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        // =============================================================== room helpers

        private static RoomType ToRoomType(MapRoom r)
        {
            switch (r.Kind)
            {
                case MapRoomKind.Start: return RoomType.Hub;
                case MapRoomKind.Normal: return r.Content == MapRoomContent.Console ? RoomType.Combat : RoomType.Arena;
                case MapRoomKind.Hidden: return RoomType.Treasure;
                case MapRoomKind.MiniBoss: return RoomType.MiniBoss;
                case MapRoomKind.Upgrade:
                case MapRoomKind.Weapon: return RoomType.Choice;
                case MapRoomKind.Challenge: return RoomType.Challenge;
                case MapRoomKind.EndBoss: return RoomType.EndBoss;
                default: return RoomType.Hub;
            }
        }

        private static Side SideToward(Vector2Int from, Vector2Int to)
        {
            Vector2Int d = to - from;
            if (d.x > 0) return Side.East;
            if (d.x < 0) return Side.West;
            return d.y > 0 ? Side.South : Side.North; // grid y points down
        }

        private static void TintRoomFloor(RoomController room, MapRoomKind kind)
        {
            var floor = room.transform.Find("Floor").GetComponent<SpriteRenderer>();
            floor.color = kind switch
            {
                MapRoomKind.MiniBoss => new Color(1f, 0.8f, 0.8f),
                MapRoomKind.EndBoss => new Color(0.85f, 0.6f, 0.62f),
                MapRoomKind.Hidden => new Color(0.82f, 0.75f, 1f),
                MapRoomKind.Upgrade => new Color(1f, 0.95f, 0.75f),
                MapRoomKind.Weapon => new Color(0.8f, 0.95f, 1f),
                MapRoomKind.Challenge => new Color(1f, 0.85f, 0.7f),
                MapRoomKind.Start => new Color(0.85f, 1f, 0.88f),
                _ => Color.white
            };
        }

        private static void TintDoorFrame(RoomDoor door, Color color)
        {
            var bars = door.transform.Find("Bars").GetComponent<SpriteRenderer>();
            bars.color = new Color(color.r, color.g, color.b, 0.95f);
        }

        private static void AddLocalizedLabel(Transform parent, string fallback, string key, Vector2 position)
        {
            AddRoomLabel(parent, fallback, position);
            Transform label = parent.Find("Label");
            if (label != null) Localize(label.GetComponent<TMP_Text>(), key);
        }

        private static ContinuousSpawner CreateRoomSpawner(Transform room, Vector2 center, string table, FloorAssets f, string name)
        {
            ContinuousSpawner spawner = CreateRoomSpawner(room, center, table, f);
            spawner.gameObject.name = name;
            return spawner;
        }

        private static WaveSpawner CreateWaveSpawner(Transform room, Vector2 center, List<Wave> waveList, FloorAssets f)
        {
            var go = new GameObject("Waves");
            go.transform.SetParent(room, false);
            Vector2[] spots =
            {
                new Vector2(-6.5f, 3f), new Vector2(6.5f, 3f), new Vector2(-6.5f, -3f), new Vector2(6.5f, -3f),
                new Vector2(0f, 3.3f), new Vector2(0f, -3.3f), new Vector2(-3.5f, 0f), new Vector2(3.5f, 0f)
            };
            var points = new List<Transform>();
            for (int i = 0; i < spots.Length; i++)
            {
                var p = new GameObject($"Point_{i}").transform;
                p.SetParent(go.transform, false);
                p.position = center + spots[i];
                points.Add(p);
            }
            var spawner = go.AddComponent<WaveSpawner>();
            Set(spawner, "enemyPrefab", f.EnemyPrefab);
            Set(spawner, "targets", f.A.TargetRegistry);
            Set(spawner, "telegraphSprite", GetCircleSprite());
            Set(spawner, "minDistanceFromTarget", 3.5f);
            var so = new SerializedObject(spawner);
            SerializedProperty arr = so.FindProperty("spawnPoints");
            arr.arraySize = points.Count;
            for (int i = 0; i < points.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            WriteWaves(spawner, waveList);
            return spawner;
        }

        private static void WriteWaves(WaveSpawner spawner, List<Wave> waveList)
        {
            var so = new SerializedObject(spawner);
            SerializedProperty waves = so.FindProperty("waves");
            waves.arraySize = waveList.Count;
            for (int w = 0; w < waveList.Count; w++)
            {
                SerializedProperty wave = waves.GetArrayElementAtIndex(w);
                wave.FindPropertyRelative("Delay").floatValue = waveList[w].Delay;
                SerializedProperty entries = wave.FindPropertyRelative("Entries");
                entries.arraySize = waveList[w].Entries.Count;
                for (int e = 0; e < waveList[w].Entries.Count; e++)
                {
                    SerializedProperty entry = entries.GetArrayElementAtIndex(e);
                    entry.FindPropertyRelative("Enemy").objectReferenceValue = waveList[w].Entries[e].Enemy;
                    entry.FindPropertyRelative("Count").intValue = waveList[w].Entries[e].Count;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Rewrites Floor 1's arena waves from CircusArenaWaves without rebuilding the scene.</summary>
        public static void RetuneFloor1Waves()
        {
            Scene scene = EditorSceneManager.OpenScene(Root + "/Scenes/Floor_01.unity", OpenSceneMode.Single);
            int n = 0;
            foreach (RoomController room in Object.FindObjectsByType<RoomController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                WaveSpawner spawner = room.GetComponentInChildren<WaveSpawner>(true);
                if (spawner == null) continue;
                int tier = 0;
                foreach (var r in Floor1Rooms) if (r.x == room.Cell.x && r.y == room.Cell.y) tier = r.tier;
                if (tier <= 0) continue; // challenge / boss rooms keep their own waves
                WriteWaves(spawner, CircusArenaWaves(tier));
                n++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Setup] Floor 1 arena waves retuned in {n} rooms.");
        }

        private static EnemyBase SpawnBoss(Scene scene, Transform room, Vector2 position, string definition, FloorAssets f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(f.EnemyPrefab.gameObject, scene);
            go.name = definition.Replace("Enemy_", "");
            go.transform.SetParent(room, false);
            go.transform.position = position;
            var enemy = go.GetComponent<EnemyBase>();
            Set(enemy, "definition", Load<EnemyDefinitionSO>($"{DataEnemies}/{definition}.asset"));
            Set(go.GetComponent<Health>(), "healthChangedChannel", f.BossHealth);
            var death = go.GetComponent<DestroyOnDeath>();
            Set(death, "deathHitStop", 0.2f);
            Set(death, "deathSlowSeconds", 0.9f);
            Set(death, "deathPopScale", 1.45f);
            go.AddComponent<BossHitStop>(); // hit-stop is a boss-only treat
            go.SetActive(false);
            return enemy;
        }

        // ---------------- cracked wall

        private static void CreateCrackedWall(Transform parent, string name, Vector2 position, bool horizontal, Vector2Int hiddenCell, FloorAssets f)
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(ObstaclesLayer) };
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Vector2 size = horizontal ? new Vector2(DoorGap, WallT * 2f) : new Vector2(WallT * 2f, DoorGap);
            var blocker = go.AddComponent<BoxCollider2D>();
            blocker.size = size;

            var wall = new GameObject("Wall");
            wall.transform.SetParent(go.transform, false);
            var wallSr = wall.AddComponent<SpriteRenderer>();
            wallSr.sprite = LoadSprite("Assets/_Project/Art/Basic/dungeon_wall.png");
            // Darkened to sit in the painted room walls: a slightly odd patch is the hint.
            wallSr.color = new Color(0.52f, 0.4f, 0.32f);
            wallSr.sortingOrder = -40;
            FitSprite(wallSr, size.x, size.y);

            Sprite white = GetWhiteSprite();
            var cracks = new List<SpriteRenderer>();
            var rng = new System.Random(position.GetHashCode());
            for (int stage = 0; stage < 4; stage++)
            {
                var crack = new GameObject($"Crack_{stage}");
                crack.transform.SetParent(go.transform, false);
                float along = (float)(rng.NextDouble() - 0.5) * (horizontal ? size.x : size.y) * 0.7f;
                crack.transform.localPosition = horizontal ? new Vector2(along, 0f) : new Vector2(0f, along);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, (float)(rng.NextDouble() * 140 - 70));
                crack.transform.localScale = new Vector3(0.06f, 0.5f + stage * 0.15f, 1f);
                var sr = crack.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = new Color(0.08f, 0.05f, 0.04f, 0.9f);
                sr.sortingOrder = -39;
                if (stage > 0) cracks.Add(sr); // stage 0 = hint crack, always visible
            }

            var cw = go.AddComponent<CrackedWall>();
            Set(cw, "hitsToBreak", 3);
            Set(cw, "blocker", blocker);
            Set(cw, "wallRenderer", wallSr);
            Set(cw, "hiddenCell", hiddenCell);
            Set(cw, "mapChannel", f.A.MapEvents);
            var so = new SerializedObject(cw);
            SerializedProperty arr = so.FindProperty("crackStages");
            arr.arraySize = cracks.Count;
            for (int i = 0; i < cracks.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = cracks[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            AudioSetup.SetCue(cw, "hitSound", SoundId.WallCrack);
            AudioSetup.SetCue(cw, "breakSound", SoundId.GrateDoor);
            Set(cw, "hitVfx", Load<GameObject>(VfxDustPuffPath));
            Set(cw, "breakVfx", Load<GameObject>(VfxDustBurstPath));
        }

        // ---------------- special rooms

        /// <summary>Spot an item or weapon floats over. No stand under it: the pickup hangs in the air on its own.</summary>
        private static GameObject Plinth(Transform parent, string name, Vector2 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }

        private static void BuildUpgradeRoom(Transform room, Vector2 c, FloorAssets f, float spread = 4f, float plinthY = 0.6f, float labelY = 3.8f)
        {
            AddLocalizedLabel(room, "UPGRADE: CHOOSE ONE", "room.upgrade", c + new Vector2(0f, labelY));
            var holder = new GameObject("ItemChoice");
            holder.transform.SetParent(room, false);
            var points = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject plinth = Plinth(holder.transform, $"Plinth_{i}", c + new Vector2((i - 1) * spread, plinthY));
                points[i] = plinth.transform;
            }
            var spawner = holder.AddComponent<ItemChoiceSpawner>();
            Set(spawner, "pool", f.A.ItemDatabase);
            Set(spawner, "pickupPrefab", f.PickupPrefab);
            Set(spawner, "runState", f.A.RunState);
            SetArray(spawner, "points", points);
            holder.AddComponent<ChoiceGroup>();
        }

        private static void BuildWeaponRoom(Transform room, Vector2 c)
        {
            AddLocalizedLabel(room, "ARMORY: SWAP YOUR WEAPON", "room.weapon", c + new Vector2(0f, 3.8f));
            var holder = new GameObject("WeaponChoice");
            holder.transform.SetParent(room, false);
            // For now the armory holds only the Guardian's Blade.
            WeaponDataSO guardianBlade = null;
            foreach (WeaponDataSO w in Load<WeaponDatabaseSO>(WeaponSetup.DatabasePath).Weapons)
                if (w != null && w.Id == "guardians_blade") guardianBlade = w;
            var pedestals = new WeaponPedestal[1];
            for (int i = 0; i < 1; i++)
            {
                GameObject plinth = Plinth(holder.transform, $"Pedestal_{i}", c + new Vector2(0f, 0.6f));
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(plinth.transform, false);
                iconGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                var icon = iconGo.AddComponent<SpriteRenderer>();
                icon.sortingOrder = 8;
                var labelGo = new GameObject("Label");
                labelGo.transform.SetParent(plinth.transform, false);
                labelGo.transform.localPosition = new Vector3(0f, -0.8f, 0f);
                var label = labelGo.AddComponent<TextMeshPro>();
                label.fontSize = 3f;
                label.alignment = TextAlignmentOptions.Top;
                label.color = new Color(0.85f, 0.95f, 1f);
                label.rectTransform.pivot = new Vector2(0.5f, 1f);
                label.rectTransform.sizeDelta = new Vector2(3.8f, 2.4f);
                label.sortingOrder = 8;
                var col = plinth.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.6f;
                var pedestal = plinth.AddComponent<WeaponPedestal>();
                Set(pedestal, "icon", icon);
                Set(pedestal, "label", label);
                AudioSetup.SetCue(pedestal, "equipSound", SoundId.SwordParry);
                pedestals[i] = pedestal;
            }
            Set(pedestals[0], "weapon", guardianBlade);
            // Taken once, like an item: the pedestal empties when you pick the weapon up.
        }

        private static void BuildHiddenReward(Transform room, Vector2 c, bool itemRoom, FloorAssets f)
        {
            AddLocalizedLabel(room, "SECRET", "room.hidden", c + new Vector2(0f, 3.8f));
            if (itemRoom)
            {
                var holder = new GameObject("SecretItem");
                holder.transform.SetParent(room, false);
                GameObject plinth = Plinth(holder.transform, "Plinth", c + new Vector2(0f, 0.4f));
                var spawner = holder.AddComponent<ItemChoiceSpawner>();
                Set(spawner, "pool", f.A.ItemDatabase);
                Set(spawner, "pickupPrefab", f.PickupPrefab);
                Set(spawner, "runState", f.A.RunState);
                SetArray(spawner, "points", new[] { plinth.transform });
                return;
            }
            // No max-health heart here: playtest asked for it gone, the two candy hearts stay.
            CreatePickup<HealthPickup>(room, "Secret_Heal_A", c + new Vector2(-2f, -0.8f), Color.white);
            CreatePickup<HealthPickup>(room, "Secret_Heal_B", c + new Vector2(2f, -0.8f), Color.white);
        }

        private static GameObject BuildRewardItem(Transform room, Vector2 c, FloorAssets f)
        {
            var holder = new GameObject("ChallengeReward");
            holder.transform.SetParent(room, false);
            GameObject plinth = Plinth(holder.transform, "Plinth", c + new Vector2(0f, 0.6f));
            var spawner = holder.AddComponent<ItemChoiceSpawner>();
            Set(spawner, "pool", f.A.ItemDatabase);
            Set(spawner, "pickupPrefab", f.PickupPrefab);
            Set(spawner, "runState", f.A.RunState);
            SetArray(spawner, "points", new[] { plinth.transform });
            CreatePickup<MaxHealthPickup>(holder.transform, "Reward_MaxHealth", c + new Vector2(2.4f, 0.6f), new Color(1f, 0.85f, 0.4f));
            return holder;
        }

        private static EndBossSeal BuildSeal(Transform room, Vector2 c, int lampCount, FloorAssets f)
        {
            var go = new GameObject("EndBossSeal");
            go.transform.SetParent(room, false);
            go.transform.position = c;
            var visual = new GameObject("Seal");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * 3.2f;
            var ring = visual.AddComponent<SpriteRenderer>();
            ring.sprite = GetRingSprite();
            ring.color = new Color(0.75f, 0.1f, 0.12f, 0.9f);
            ring.sortingOrder = -60;
            var core = new GameObject("Core");
            core.transform.SetParent(visual.transform, false);
            core.transform.localScale = Vector3.one * 0.55f;
            var coreSr = core.AddComponent<SpriteRenderer>();
            coreSr.sprite = GetCircleSprite();
            coreSr.color = new Color(0.25f, 0.03f, 0.05f, 0.85f);
            coreSr.sortingOrder = -59;

            lampCount = Mathf.Max(1, lampCount);
            var lamps = new SpriteRenderer[lampCount];
            for (int i = 0; i < lampCount; i++)
            {
                var lamp = new GameObject($"Lamp_{i}");
                lamp.transform.SetParent(go.transform, false);
                // Spread along the seal's width; a single lamp sits on top.
                float x = lampCount == 1 ? 0f : Mathf.Lerp(-2.6f, 2.6f, i / (float)(lampCount - 1));
                lamp.transform.localPosition = new Vector3(x, lampCount == 1 ? 2.2f : 0f, 0f);
                lamp.transform.localScale = Vector3.one * 0.7f;
                var sr = lamp.AddComponent<SpriteRenderer>();
                sr.sprite = GetCircleSprite();
                sr.sortingOrder = -58;
                lamps[i] = sr;
            }

            var seal = go.AddComponent<EndBossSeal>();
            Set(seal, "miniBossDefeated", f.A.MiniBossDefeated);
            Set(seal, "sealVisual", visual.transform);
            SetArray(seal, "lamps", lamps);
            SetArray(seal, "sealRenderers", new[] { ring, coreSr });
            AudioSetup.SetCue(seal, "lampSound", SoundId.MiniGameComplete);
            AudioSetup.SetCue(seal, "openSound", SoundId.PowerDown);
            return seal;
        }

        private static GameObject BuildProgressionPickup(Transform room, Vector2 position, string repairItemId, FloorAssets f)
        {
            var go = new GameObject("ProgressionItem_RepairPlate");
            go.transform.SetParent(room, false);
            go.transform.position = position;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var glow = new GameObject("Glow");
            glow.transform.SetParent(visual.transform, false);
            glow.transform.localScale = Vector3.one * 1.6f;
            var glowSr = glow.AddComponent<SpriteRenderer>();
            glowSr.sprite = GetCircleSprite();
            glowSr.color = new Color(1f, 0.8f, 0.3f, 0.35f);
            glowSr.sortingOrder = 7;
            var icon = new GameObject("Icon");
            icon.transform.SetParent(visual.transform, false);
            var sr = icon.AddComponent<SpriteRenderer>();
            // The floor-2 brass button from the hub's panel: it is what gets installed there.
            Sprite button = LoadArtSprite("Hub2/Button_2", 1f, new Vector2(0.5f, 0.5f));
            sr.sprite = button != null ? button : LoadSprite($"{Generated}/Icon_Repair_Plate.png");
            sr.sortingOrder = 8;
            FitSprite(sr, 1.1f, 1.1f);

            var pickup = go.AddComponent<ProgressionPickup>();
            Set(pickup, "repairItemId", repairItemId);
            Set(pickup, "runState", f.A.RunState);
            Set(pickup, "escapeTriggered", f.A.EscapeTriggered);
            Set(pickup, "visual", visual.transform);
            AudioSetup.SetCue(pickup, "pickupSound", SoundId.ElevatorDing);
            return go;
        }

        internal static void SetArray<T>(Object target, string field, T[] values) where T : Object
        {
            var so = new SerializedObject(target);
            SerializedProperty arr = so.FindProperty(field);
            arr.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- map HUD

        private static MinimapHUD BuildMapHud(Transform ui, FloorMapSO map, Assets a, out EscapeTimerHUD timer)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var canvasGo = new GameObject("Map_Canvas");
            canvasGo.transform.SetParent(ui, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // Expand: the 1920x1080 layout always fits, whatever the aspect ratio.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // Alarm overlay (escape) under everything else on this canvas.
            Image alarm = CreateImage(canvasGo.transform, "AlarmOverlay", null, new Color(0.8f, 0f, 0f, 0f), false);
            Stretch(alarm.rectTransform, 0f);
            alarm.raycastTarget = false;

            // Minimap panel (bottom-left, above the health bar): sized to this floor's map.
            Vector2 mapCell = new Vector2(36f, 26f), mapGap = new Vector2(18f, 18f); // wide enough that a missing corridor reads as "no way through"
            Vector2 grid = MinimapHUD.GridSize(map, mapCell, mapGap);
            const float mapPad = 18f;
            Image panel = CreateImage(canvasGo.transform, "Minimap_Panel", uiSprite, new Color(0.035f, 0.03f, 0.03f, 0.72f), false);
            RectTransform prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0f, 0f);
            prt.anchoredPosition = new Vector2(24f, 116f); // bottom-left, above the health bar
            // The painted marquee frame, drawn whole: the panel keeps the shape of its paper
            // (x60-730, y45-440 of 790x486) so the art is never stretched; the lights hang outside.
            Sprite mapFrame = LoadArtSprite("UI/Map_Frame", 1f, new Vector2(0.5f, 0.5f));
            if (mapFrame != null)
            {
                panel.sprite = null;
                panel.color = new Color(0f, 0f, 0f, 0f);
                Image frameImg = CreateImage(panel.transform, "MapFrame", mapFrame, Color.white, false);
                frameImg.type = Image.Type.Simple;
                frameImg.raycastTarget = false;
                RectTransform frt = frameImg.rectTransform;
                frt.anchorMin = new Vector2(-60f / 670f, -46f / 395f);
                frt.anchorMax = new Vector2(1f + 60f / 670f, 1f + 46f / 395f);
                frt.offsetMin = frt.offsetMax = Vector2.zero;
                prt.anchoredPosition = new Vector2(24f + 30f, HeartHeight + 18f + 75f);
            }
            prt.sizeDelta = Vector2.Min(new Vector2(330f, 200f), grid + Vector2.one * (mapPad * 2f)); // runtime resizes it
            var viewportGo = new GameObject("Viewport", typeof(RectTransform));
            viewportGo.transform.SetParent(panel.transform, false);
            Stretch((RectTransform)viewportGo.transform, 6f);
            viewportGo.AddComponent<RectMask2D>(); // clips the scrolling grid, not the brass rim
            var containerGo = new GameObject("Cells", typeof(RectTransform));
            containerGo.transform.SetParent(viewportGo.transform, false);
            var crt = (RectTransform)containerGo.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = grid;
            var minimap = panel.gameObject.AddComponent<MinimapHUD>();
            Set(minimap, "map", map);
            Set(minimap, "mapEvents", a.MapEvents);
            Set(minimap, "container", crt);
            Set(minimap, "cellSprite", uiSprite);
            Set(minimap, "markerSprite", GetCircleSprite());
            Set(minimap, "cellSize", mapCell);
            Set(minimap, "spacing", mapGap);
            Set(minimap, "padding", mapPad);
            if (mapFrame != null) Set(minimap, "panelAspect", 670f / 395f);
            foreach (var (field, art) in new[] { ("startIcon", "Map_Start"), ("miniBossIcon", "Map_MiniBoss"), ("endBossIcon", "Map_EndBoss"),
                                                 ("upgradeIcon", "Map_Upgrade"), ("weaponIcon", "Map_Weapon"), ("challengeIcon", "Map_Challenge"),
                                                 ("hiddenIcon", "Map_Hidden"), ("puzzleIcon", "Map_Puzzle") })
            {
                Sprite icon = LoadArtSprite("UI/" + art, 1f, new Vector2(0.5f, 0.5f));
                if (icon != null) Set(minimap, field, icon);
            }

            // Escape timer (top-center, under the boss bar)
            var timerGo = new GameObject("EscapeTimer", typeof(RectTransform));
            timerGo.transform.SetParent(canvasGo.transform, false);
            var trt = (RectTransform)timerGo.transform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -100f);
            trt.sizeDelta = new Vector2(600f, 130f);
            var group = timerGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            TextMeshProUGUI title = CreateUiText(timerGo.transform, "Title", "GET TO THE ELEVATOR!", 30f, new Color(1f, 0.45f, 0.35f));
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(600f, 44f));
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI time = CreateUiText(timerGo.transform, "Time", "2:00", 64f, new Color(1f, 0.85f, 0.6f));
            Anchor(time.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(400f, 80f));
            time.fontStyle = FontStyles.Bold;
            time.outlineWidth = 0.2f;
            time.outlineColor = new Color32(40, 0, 0, 255);
            timer = timerGo.AddComponent<EscapeTimerHUD>();
            Set(timer, "timeLeft", a.EscapeTimeLeft);
            Set(timer, "group", group);
            Set(timer, "timerText", time);
            Set(timer, "titleText", title);
            Set(timer, "alarmOverlay", alarm);
            Set(timer, "minimap", minimap);
            return minimap;
        }

        // =============================================================== extra items

        private static void CreateExtraItems()
        {
            ItemData gear = DefineItemWithIcon("Item_RustyGear", "rusty_gear", "Rusty Gear", "Icon_Item_RustyGear", PaintGear,
                "Heavy and jagged. Hits harder, moves a little slower.",
                new StatModifier(StatType.AttackDamage, ModifierType.Percentage, 15f),
                new StatModifier(StatType.MoveSpeed, ModifierType.Percentage, -5f));
            ItemData boots = DefineItemWithIcon("Item_OiledBoots", "oiled_boots", "Oiled Boots", "Icon_Item_OiledBoots", PaintBoots,
                "Squeaky, but fast.",
                new StatModifier(StatType.MoveSpeed, ModifierType.Percentage, 15f));
            ItemData fuse = DefineItemWithIcon("Item_FuseBox", "fuse_box", "Fuse Box", "Icon_Item_FuseBox", PaintFuse,
                "Your arms twitch with stolen current. Faster attacks, shorter recovery after hits.",
                new StatModifier(StatType.AttackRate, ModifierType.Percentage, 20f),
                new StatModifier(StatType.DefenseInvulnerability, ModifierType.Percentage, -10f));
            ItemData coat = DefineItemWithIcon("Item_ThickCoat", "thick_coat", "Thick Coat", "Icon_Item_ThickCoat", PaintCoat,
                "Padded workwear. Longer protection after a hit, a bit heavier.",
                new StatModifier(StatType.DefenseInvulnerability, ModifierType.Percentage, 20f),
                new StatModifier(StatType.MoveSpeed, ModifierType.Percentage, -5f));

            var db = Load<ItemDatabaseSO>(DataItems + "/ItemDatabase.asset");
            foreach (ItemData item in new[] { gear, boots, fuse, coat })
            {
                if (!db.Items.Contains(item)) db.Items.Add(item);
            }
            EditorUtility.SetDirty(db);
        }

        private static ItemData DefineItemWithIcon(string asset, string id, string displayName, string iconName,
                                                   System.Action<IconCanvas> paint, string description, params StatModifier[] modifiers)
        {
            var item = GetOrCreate<ItemData>(DataItems, asset);
            item.Id = id;
            item.ItemName = displayName;
            item.Icon = PaintIcon(iconName, paint);
            item.Description = description;
            item.Modifiers = modifiers;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static readonly Color ItemInk = new Color(0.08f, 0.055f, 0.045f);

        private static void PaintGear(IconCanvas c)
        {
            var rust = new Color(0.62f, 0.33f, 0.16f);
            c.Inked((x, y) =>
            {
                float dx = x - 64f, dy = y - 64f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                float teeth = Mathf.Clamp(Mathf.Sin(a * 8f) * 3f, -1f, 1f) * 7f;
                return r - (40f + teeth);
            }, rust, 4f, ItemInk);
            c.Inked(IconCanvas.CircleSdf(64, 64, 14), new Color(0.2f, 0.12f, 0.08f), 3f, ItemInk);
            c.Fill(IconCanvas.CircleSdf(52, 76, 6), new Color(0.85f, 0.55f, 0.3f, 0.6f));
        }

        private static void PaintBoots(IconCanvas c)
        {
            var leather = new Color(0.45f, 0.27f, 0.13f);
            c.Inked(IconCanvas.BoxSdf(30, 40, 58, 104, 8), leather, 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(30, 24, 82, 46, 10), leather, 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(66, 46, 94, 110, 8), leather * 0.9f, 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(66, 30, 118, 52, 10), leather * 0.9f, 4f, ItemInk);
            c.Fill(IconCanvas.CircleSdf(100, 98, 9), new Color(0.3f, 0.8f, 1f, 0.7f)); // oil drop
        }

        private static void PaintFuse(IconCanvas c)
        {
            c.Inked(IconCanvas.BoxSdf(26, 18, 102, 110, 8), new Color(0.35f, 0.38f, 0.4f), 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(38, 32, 90, 96, 4), new Color(0.15f, 0.16f, 0.17f), 3f, ItemInk);
            for (int i = 0; i < 3; i++) c.Inked(IconCanvas.BoxSdf(44 + i * 16, 44, 54 + i * 16, 84, 3), new Color(0.95f, 0.8f, 0.2f), 2f, ItemInk);
            c.Fill(IconCanvas.LineSdf(70, 112, 82, 96, 4), new Color(0.4f, 0.85f, 1f));
            c.Fill(IconCanvas.LineSdf(82, 96, 74, 92, 4), new Color(0.4f, 0.85f, 1f));
            c.Fill(IconCanvas.LineSdf(74, 92, 86, 76, 4), new Color(0.4f, 0.85f, 1f));
        }

        private static void PaintCoat(IconCanvas c)
        {
            var cloth = new Color(0.38f, 0.42f, 0.28f);
            c.Inked(IconCanvas.BoxSdf(22, 40, 42, 98, 9), cloth, 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(86, 40, 106, 98, 9), cloth, 4f, ItemInk);
            c.Inked(IconCanvas.BoxSdf(36, 16, 92, 106, 12), cloth, 4f, ItemInk);
            c.Fill(IconCanvas.LineSdf(64, 22, 64, 100, 3), cloth * 0.6f);
            c.Inked(IconCanvas.BoxSdf(48, 94, 80, 112, 6), cloth * 0.8f, 3f, ItemInk);
            foreach (float y in new[] { 40f, 58f, 76f }) c.Inked(IconCanvas.CircleSdf(70, y, 3.5f), new Color(0.75f, 0.6f, 0.3f), 1.5f, ItemInk);
        }
    }
}
