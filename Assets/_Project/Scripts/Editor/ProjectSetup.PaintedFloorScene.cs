using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Map;
using Elevator.Enemies;
using Elevator.Input;
using Elevator.Items;
using Elevator.Rooms;
using Elevator.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Scene builder for the painted floor and the contents of its puzzle rooms.</summary>
    public static partial class ProjectSetup
    {
        private static string BuildPaintedFloorScene(FloorSpec spec)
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

            Transform systems = new GameObject("--- Systems").transform;
            Transform roomsRoot = new GameObject("--- Rooms").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;
            AddGlobalLight(systems);
            AudioSetup.AddFloorMusic(systems);

            // ---------------- open sides per room (links decide; painted rooms were filtered by the map)
            var openSides = new Dictionary<Vector2Int, HashSet<Side>>();
            foreach (MapRoom r in map.Rooms) openSides[r.Cell] = new HashSet<Side>();
            foreach (MapLink link in map.Links)
            {
                openSides[link.A].Add(SideToward(link.A, link.B));
                openSides[link.B].Add(SideToward(link.B, link.A));
            }

            // ---------------- room shells
            var shells = new Dictionary<Vector2Int, PaintedRoom>();
            var rooms = new List<RoomController>();
            int generic = 0;
            foreach (MapRoom r in map.Rooms)
            {
                // The start room uses the red striped room too (playtest: the cabin art stood out).
                string key = r.Console != null && PaintedRooms.ContainsKey(r.Console) ? r.Console
                    : r.Kind == MapRoomKind.EndBoss ? "boss"
                    : (generic++ % 2 == 0 ? "generic_a" : "generic_b");
                if (!PaintedRooms.ContainsKey(key)) key = "generic_a";
                Vector2 center = new Vector2(r.Cell.x * PaintedStride.x, -r.Cell.y * PaintedStride.y);
                // Puzzle rooms run as Combat (the RoomController starts the puzzle); the unplanned abandoned room just clears.
                RoomType type = r.Content != MapRoomContent.Puzzle ? ToRoomType(r)
                    : r.Console == "abandoned" ? RoomType.Treasure : RoomType.Combat;
                PaintedRoom shell = CreatePaintedRoom(roomsRoot, r.Id, center, type, f, PaintedRooms[key], openSides[r.Cell]);
                Set(shell.Room, "cell", r.Cell);
                Set(shell.Room, "mapChannel", f.A.MapEvents);
                shells[r.Cell] = shell;
                rooms.Add(shell.Room);
            }

            // ---------------- doorways, then portals (both arrivals must exist first)
            var hiddenCells = new HashSet<Vector2Int>();
            foreach (MapRoom r in map.Rooms) if (r.Kind == MapRoomKind.Hidden) hiddenCells.Add(r.Cell);
            foreach (MapLink link in map.Links)
            {
                foreach ((Vector2Int self, Vector2Int other) in new[] { (link.A, link.B), (link.B, link.A) })
                {
                    PaintedRoom pr = shells[self];
                    Side side = SideToward(self, other);
                    bool crackHere = link.Type == MapLinkType.CrackedWall && !hiddenCells.Contains(self);
                    // The cup game's seal, and the boss's fur passage (opens with the other doors once she falls).
                    bool sealedHere = (pr.Def == PaintedRooms["cup"] && side == Side.South)
                                      || (pr.Def == PaintedRooms["boss"] && side == Side.North);
                    AddDoorway(pr, side, $"Door_{side}", sealedHere);
                    if (crackHere)
                    {
                        // The crack replaces the door: break it to get through.
                        Object.DestroyImmediate(pr.Doors[side].gameObject);
                        pr.Doors.Remove(side);
                        Vector2 at = DoorPoint(pr.Floor, pr.Center, pr.Def, side) + Outward(side) * 0.4f;
                        CreateCrackedWall(pr.Room.transform, $"Cracked_{side}", at, side == Side.North || side == Side.South,
                            self == link.A ? link.B : link.A, f);
                    }
                }
            }
            // The end boss only appears once every fight on the floor is won (the door itself is open)
            // (arenas, puzzle rooms and the mini-boss; the optional cup game and secrets don't count).
            var mustClear = new List<RoomController>();
            foreach (MapRoom r in map.Rooms)
            {
                RoomController rc = shells[r.Cell].Room;
                bool fight = rc.Type == RoomType.Arena || rc.Type == RoomType.MiniBoss || rc.Type == RoomType.Combat;
                if (fight && r.Kind != MapRoomKind.EndBoss && r.Console != "cup" && r.Kind != MapRoomKind.Hidden) mustClear.Add(rc);
            }
            foreach (MapRoom r in map.Rooms)
                if (r.Kind == MapRoomKind.EndBoss) SetArray(shells[r.Cell].Room, "requiredCleared", mustClear.ToArray());
            foreach (MapLink link in map.Links)
            {
                LinkPortal(shells[link.A], SideToward(link.A, link.B), shells[link.B]);
                LinkPortal(shells[link.B], SideToward(link.B, link.A), shells[link.A]);
            }

            // ---------------- contents
            PaintedRoom start = null;
            foreach (MapRoom r in map.Rooms)
            {
                var info = System.Array.Find(spec.Rooms, t => t.x == r.Cell.x && t.y == r.Cell.y);
                PaintedRoom pr = shells[r.Cell];
                Transform t = pr.Room.transform;
                Vector2 c = pr.Floor.center;
                WaveSpawner waves = null;
                EnemyBase boss = null;
                RoomPuzzle puzzle = null;
                var reveal = new List<GameObject>();

                switch (r.Kind)
                {
                    case MapRoomKind.Start:
                        start = pr;
                        break;
                    case MapRoomKind.Normal when r.Content == MapRoomContent.Puzzle:
                        puzzle = r.Console switch
                        {
                            "bedroom" => BuildBedroom(pr, f),
                            "chess" => BuildChess(pr, f),
                            "cup" => BuildCup(pr, f),
                            _ => null
                        };
                        if (r.Console == "abandoned") BuildAbandoned(pr);
                        break;
                    case MapRoomKind.Normal:
                        waves = CreateWaveSpawner(t, c, spec.Arena(Mathf.Clamp(info.tier, 1, 3)), f);
                        FitSpawnPoints(waves, pr.Floor);
                        break;
                    case MapRoomKind.Hidden when pr.Def == PaintedRooms["fur"]:
                        BuildFurNest(pr, spec, f);
                        break;
                    case MapRoomKind.Hidden:
                        BuildHiddenReward(t, c, System.Array.IndexOf(spec.ItemRooms, r.Cell) >= 0, f);
                        break;
                    case MapRoomKind.Upgrade:
                        // Item room: the planned abilities stand in for items for now.
                        // Plinths in the upper half, clear of the side doors' arrival spots.
                        BuildUpgradeRoom(t, c, f, spread: 3f, plinthY: 1.5f, labelY: 3.1f);
                        // Pool: every item that does something (the run database).
                        break;
                    case MapRoomKind.MiniBoss:
                        AddLocalizedLabel(t, "MINI-BOSS", "room.miniboss", c + new Vector2(0f, pr.Floor.height * 0.5f + 0.6f));
                        var (miniDef, miniPos) = spec.MiniBoss(r.Cell, c);
                        boss = SpawnBoss(scene, t, miniPos, miniDef, f);
                        {
                            var holder = new GameObject("MiniBossReward");
                            holder.transform.SetParent(t, false);
                            GameObject plinth = Plinth(holder.transform, "Plinth", c);
                            var reward = holder.AddComponent<ItemChoiceSpawner>();
                            Set(reward, "pool", f.A.ItemDatabase);
                            Set(reward, "pickupPrefab", f.PickupPrefab);
                            Set(reward, "runState", f.A.RunState);
                            SetArray(reward, "points", new[] { plinth.transform });
                            reveal.Add(holder); // shows up (and rolls its item) when the room is cleared
                        }
                        break;
                    case MapRoomKind.Weapon:
                        BuildWeaponRoom(t, c);
                        break;
                    case MapRoomKind.EndBoss:
                        AddLocalizedLabel(t, spec.EndBossLabel, spec.EndBossKey, c + new Vector2(0f, pr.Floor.height * 0.5f + 0.6f));
                        if (pr.Def == PaintedRooms["boss"])
                        {
                            boss = BuildVelourRoom(scene, pr, spec, f, reveal); // the button waits in the fur nest behind her
                            break;
                        }
                        boss = SpawnBoss(scene, t, c, spec.EndBossDef, f);
                        reveal.Add(BuildProgressionPickup(t, c + new Vector2(0f, 2f), spec.RepairItemId, f));
                        break;
                }

                ContinuousSpawner escape = r.Kind == MapRoomKind.Normal || r.Kind == MapRoomKind.Upgrade || r.Kind == MapRoomKind.Weapon
                    ? CreateRoomSpawner(t, c, spec.EscapeTable, f, "EscapeSpawner") : null;
                FitSpawnPoints(escape, pr.Floor);

                var so = new SerializedObject(pr.Room);
                SerializedProperty doorList = so.FindProperty("doors");
                var roomDoors = new List<RoomDoor>();
                foreach (KeyValuePair<Side, RoomDoor> d in pr.Doors)
                    if (!(pr.Def == PaintedRooms["cup"] && d.Key == Side.South)) roomDoors.Add(d.Value); // the seal belongs to the cup game
                doorList.arraySize = roomDoors.Count;
                for (int i = 0; i < roomDoors.Count; i++) doorList.GetArrayElementAtIndex(i).objectReferenceValue = roomDoors[i];
                so.FindProperty("waves").objectReferenceValue = waves;
                so.FindProperty("boss").objectReferenceValue = boss;
                so.FindProperty("puzzle").objectReferenceValue = puzzle;
                so.FindProperty("escapeSpawner").objectReferenceValue = escape;
                if (r.Kind == MapRoomKind.MiniBoss) so.FindProperty("miniBossDefeatedChannel").objectReferenceValue = f.A.MiniBossDefeated;
                SerializedProperty revealList = so.FindProperty("revealOnClear");
                revealList.arraySize = reveal.Count;
                for (int i = 0; i < reveal.Count; i++) revealList.GetArrayElementAtIndex(i).objectReferenceValue = reveal[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---------------- player, camera, HUD
            GameObject player = BuildPlayer(actors, f.A);
            player.transform.position = start.Floor.center + new Vector2(-2f, 0f);

            BuildCamera(cameras, f.A, player.transform);
            Transform rig = cameras.GetChild(0);
            Object.DestroyImmediate(rig.GetComponent<CameraFollow2D>());
            rig.position = new Vector3(start.Center.x, start.Center.y, -10f);
            Camera cam = rig.GetComponentInChildren<Camera>();
            cam.orthographicSize = start.Room.GetComponent<BoxCollider2D>().size.y * 0.5f * 1.03f;
            cam.backgroundColor = Color.black;
            var roomCam = rig.gameObject.AddComponent<CameraRoomController>();
            Set(roomCam, "roomEntered", f.RoomEntered);

            BuildHud(ui, f.A);
            BuildBossBar(ui, f.BossHealth);
            MinimapHUD minimap = BuildMapHud(ui, map, f.A, out EscapeTimerHUD _);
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
            WireEscapeAtmosphere(escapeCtrl, cam.transform, f.A);
            SetArray(escapeCtrl, "rooms", rooms.ToArray());

            var exitGo = new GameObject("ElevatorExit");
            exitGo.transform.SetParent(roomsRoot, false);
            exitGo.transform.position = start.Floor.center;
            var exitCol = exitGo.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = start.Floor.size - new Vector2(1.5f, 1.5f);
            var exit = exitGo.AddComponent<ElevatorExit>();
            Set(exit, "gameStateChanged", f.A.GameStateChanged);
            Set(exit, "reachedElevator", f.A.ReachedElevator);
            Set(exit, "escape", escapeCtrl);

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        // =============================================================== puzzle rooms

        private static Vector2 Px(PaintedRoom pr, float x, float y) => CanvasToWorld(pr.Center, pr.Def.Canvas, new Vector2(x, y));

        private static DepthSort AddDepthSort(GameObject go, float baseOffset, params SpriteRenderer[] renderers)
        {
            var d = go.AddComponent<DepthSort>();
            SetArray(d, "renderers", renderers);
            Set(d, "baseOffset", baseOffset);
            return d;
        }

        private static void SetRect(Object target, string field, Rect value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).rectValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetCells(Object target, string field, Vector2Int[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty arr = so.FindProperty(field);
            arr.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) arr.GetArrayElementAtIndex(i).vector2IntValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite[] PuzzleFrames(params string[] keys)
        {
            var frames = new Sprite[keys.Length];
            for (int i = 0; i < keys.Length; i++) frames[i] = PuzzleSprite(keys[i], canvasPivot: true);
            return frames;
        }

        private static BedroomPuzzle BuildBedroom(PaintedRoom pr, FloorAssets f)
        {
            Transform root = new GameObject("BedroomPuzzle").transform;
            root.SetParent(pr.Room.transform, false);
            var puzzle = root.gameObject.AddComponent<BedroomPuzzle>();
            SetRect(puzzle, "floor", pr.Floor);

            BedroomLamp Lamp(string name, string kind, Vector2 at, float scale)
            {
                SpriteRenderer sr = AlignedProp(root, name, $"Bedroom/{kind}", at, scale, 9);
                Sprite lit = PuzzleSprite($"Bedroom/{kind}_lit", canvasPivot: true);
                var col = sr.gameObject.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 1.6f / scale;
                var lamp = sr.gameObject.AddComponent<BedroomLamp>();
                Set(lamp, "body", sr);
                Set(lamp, "offSprite", sr.sprite);
                Set(lamp, "litSprite", lit);
                AddDepthSort(sr.gameObject, -1f, sr);
                return lamp;
            }

            // The sketch's three lamps: the tall one by the pillow pile, two short ones by the bottom wall.
            BedroomLamp[] lamps =
            {
                Lamp("Lamp_Tall", "Longlamp", Px(pr, 700, 1080), 0.36f),
                Lamp("Lamp_Short_L", "Shortlamp", Px(pr, 760, 1880), 0.26f),
                Lamp("Lamp_Short_R", "Shortlamp", Px(pr, 2180, 1880), 0.26f),
            };

            PillowChaser Pillow(string color, Vector2 at)
            {
                Sprite[] frames = PuzzleFrames($"Bedroom/Pillow/{color}pillow1", $"Bedroom/Pillow/{color}pillow2",
                    $"Bedroom/Pillow/{color}pillow3", $"Bedroom/Pillow/{color}pillow4", $"Bedroom/Pillow/{color}pillow5");
                var go = new GameObject("Pillow"); // the defeat screen names it (threat.Pillow.name)
                go.transform.SetParent(root, false);
                go.transform.position = at;
                SpriteRenderer body = AlignedProp(go.transform, "Body", $"Bedroom/Pillow/{color}pillow1", at, 0.23f, 9);
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.6f;
                var pillow = go.AddComponent<PillowChaser>();
                Set(pillow, "body", body);
                SetArray(pillow, "frames", frames);
                AddDepthSort(go, -0.5f, body);
                return pillow;
            }

            PillowChaser[] pillows =
            {
                Pillow("Blue", Px(pr, 1010, 1300)),
                Pillow("Red", Px(pr, 1810, 1280)),
                Pillow("Green", Px(pr, 1450, 1650)),
                Pillow("Blue", Px(pr, 2150, 1500)),
            };
            SetArray(puzzle, "lamps", lamps);
            SetArray(puzzle, "pillows", pillows);
            AudioSetup.SetCue(puzzle, "lampOnSound", SoundId.MiniGameClick);
            AudioSetup.SetCue(puzzle, "lampOutSound", SoundId.MiniGameSpark);
            AudioSetup.SetCue(puzzle, "failSound", SoundId.PlayerHurt);
            AudioSetup.SetCue(puzzle, "solvedSound", SoundId.MiniGameComplete);
            return puzzle;
        }

        private static ChessPuzzle BuildChess(PaintedRoom pr, FloorAssets f)
        {
            Transform root = new GameObject("ChessPuzzle").transform;
            root.SetParent(pr.Room.transform, false);
            var area = root.gameObject.AddComponent<BoxCollider2D>();
            root.position = pr.Floor.center;
            area.size = pr.Floor.size;
            var puzzle = root.gameObject.AddComponent<ChessPuzzle>();
            Rect board = pr.Floor;
            const int cols = 8, rows = 5;
            float cw = board.width / cols, ch = board.height / rows;
            Vector2 Cell(int x, int y) => new Vector2(board.xMin + (x + 0.5f) * cw, board.yMax - (y + 0.5f) * ch);

            Set(puzzle, "input", f.A.InputReader);
            SetRect(puzzle, "board", board);
            Set(puzzle, "columns", cols);
            Set(puzzle, "rows", rows);

            // The king sits back behind the board: every square is reachable.
            var blocked = new Vector2Int[0];

            Vector2Int[] buttonCells = { new Vector2Int(0, 0), new Vector2Int(7, 0) };
            var buttons = new SpriteRenderer[buttonCells.Length];
            for (int i = 0; i < buttonCells.Length; i++)
                buttons[i] = Prop(root, $"Button_{i}", "Chess/Button", Cell(buttonCells[i].x, buttonCells[i].y), cw * 0.85f, 3);

            Vector2Int[] cushionCells =
            {
                new Vector2Int(0, 2), new Vector2Int(7, 2), new Vector2Int(2, 3), new Vector2Int(5, 3),
                new Vector2Int(1, 2), new Vector2Int(6, 2), new Vector2Int(3, 4),
                // Three more: the routes to the buttons were too tight to cross.
                new Vector2Int(4, 4), new Vector2Int(1, 3), new Vector2Int(6, 3)
            };
            var cushions = new Transform[cushionCells.Length];
            for (int i = 0; i < cushionCells.Length; i++)
                cushions[i] = Prop(root, $"Cushion_{i}", "Chess/Chessroom_pillow", Cell(cushionCells[i].x, cushionCells[i].y), cw * 0.92f, 4).transform;

            Vector2Int[] pieceCells = { new Vector2Int(2, 3), new Vector2Int(5, 3) };
            var pieces = new Transform[pieceCells.Length];
            for (int i = 0; i < pieceCells.Length; i++)
            {
                var go = new GameObject($"Piece_{i}") { layer = LayerMask.NameToLayer(ObstaclesLayer) };
                go.transform.SetParent(root, false);
                go.transform.position = Cell(pieceCells[i].x, pieceCells[i].y);
                SpriteRenderer sr = Prop(go.transform, "Visual", "Chess/Chess_piece", Vector2.zero, cw * 0.8f, 9);
                sr.transform.localPosition = new Vector3(0f, sr.bounds.size.y * 0.42f, 0f);
                sr.flipX = i == 1; // the two pieces look at each other
                var body = go.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                go.AddComponent<BoxCollider2D>().size = new Vector2(cw * 0.6f, ch * 0.5f);
                AddDepthSort(go, 0f, sr);
                pieces[i] = go.transform;
            }

            SpriteRenderer king = PlaceLayer(root, pr.Center, pr.Def.Canvas, "Chess/King", 14);
            Sprite[] stars = PuzzleFrames("Chess/Star/CStar1", "Chess/Star/CStar2", "Chess/Star/CStar3", "Chess/Star/CStar4",
                "Chess/Star/CStar5", "Chess/Star/CStar6", "Chess/Star/CStar7");
            // The burst plays on the king's eye (the orb in his crown).
            SpriteRenderer star = AlignedProp(king.transform, "WakeStar", "Chess/Star/CStar1", Px(pr, 1500, 400), 0.45f, 16);
            // Smaller and a little lower so the whole king fits on screen (the star child follows).
            king.transform.position += new Vector3(-0.04f, -0.64f, 0f);
            king.transform.localScale = new Vector3(0.82f, 0.82f, 1f);

            Set(puzzle, "wakeAfter", 2f); // two seconds off the cushions before he wakes
            SetCells(puzzle, "blockedCells", blocked);
            SetCells(puzzle, "buttonCells", buttonCells);
            SetCells(puzzle, "entryCells", new[] { new Vector2Int(0, 2), new Vector2Int(7, 2) });
            SetArray(puzzle, "cushions", cushions);
            SetCells(puzzle, "cushionStart", cushionCells);
            SetArray(puzzle, "pieces", pieces);
            SetCells(puzzle, "pieceStart", pieceCells);
            SetArray(puzzle, "buttons", buttons);
            Set(puzzle, "king", king.transform);
            Set(puzzle, "star", star);
            SetArray(puzzle, "starFrames", stars);
            AudioSetup.SetCue(puzzle, "pickSound", SoundId.MiniGameClick);
            AudioSetup.SetCue(puzzle, "placeSound", SoundId.MiniGameClick);
            AudioSetup.SetCue(puzzle, "pushSound", SoundId.Stamp);
            AudioSetup.SetCue(puzzle, "buttonSound", SoundId.MiniGameComplete);
            AudioSetup.SetCue(puzzle, "wakeSound", SoundId.DoorSlam);
            AudioSetup.SetCue(puzzle, "solvedSound", SoundId.RoomClear);
            ContinuousSpawner haunt = CreateRoomSpawner(pr.Room.transform, pr.Floor.center, "SpawnTable_F1_ChessGhosts", f, "GhostSpawner");
            FitSpawnPoints(haunt, pr.Floor);
            Set(haunt, "minDistanceFromTarget", 4f);
            Set(puzzle, "haunt", haunt);
            return puzzle;
        }

        private static CupGamePuzzle BuildCup(PaintedRoom pr, FloorAssets f)
        {
            Transform root = new GameObject("CupGame").transform;
            root.SetParent(pr.Room.transform, false);
            var puzzle = root.gameObject.AddComponent<CupGamePuzzle>();
            Set(puzzle, "locksDoors", false);

            Vector2[] slots = { Px(pr, 950, 1480), Px(pr, 1457, 1480), Px(pr, 1965, 1480) };
            SpriteRenderer bunny = Prop(root, "Bunny", "Cup/Bunny", slots[1], 1.2f, 6);

            var cups = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer sr = Prop(root, $"Cup_{i}", "Cup/Cup", slots[i] + new Vector2(0f, 1.4f), 2.6f, 9);
                var col = sr.gameObject.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 1.8f / sr.transform.localScale.x;
                sr.gameObject.AddComponent<CupChoice>();
                AddDepthSort(sr.gameObject, -1.4f, sr);
                cups[i] = sr.transform;
            }

            SpriteRenderer tile = Prop(root, "StartTile", "Cup/Tile", Px(pr, 1457, 1960), 1.5f, 2);
            var tileCol = tile.gameObject.AddComponent<BoxCollider2D>();
            tileCol.size = tile.sprite.bounds.size * 0.8f;
            var start = tile.gameObject.AddComponent<PuzzleStartTile>();
            Set(start, "puzzle", puzzle);

            SpriteRenderer left = Prop(root, "Hand_L", "Cup/RightHand", Px(pr, 700, 640), 4f, 20);
            SpriteRenderer right = Prop(root, "Hand_R", "Cup/LeftHand", Px(pr, 2270, 640), 4f, 20);
            SpriteRenderer present = Prop(root, "Hand_Present", "Cup/RightHandver2", Px(pr, 600, 1900), 3.6f, 21);

            SetArray(puzzle, "cups", cups);
            var so = new SerializedObject(puzzle);
            SerializedProperty slotArr = so.FindProperty("slots");
            slotArr.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++) slotArr.GetArrayElementAtIndex(i).vector2Value = slots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(puzzle, "cupOffset", new Vector2(0f, 1.4f));
            Set(puzzle, "bunny", bunny);
            Set(puzzle, "startTile", tile.transform);
            Set(puzzle, "leftHand", left);
            Set(puzzle, "rightHand", right);
            Set(puzzle, "presentHand", present);
            Set(puzzle, "sealedDoor", pr.Doors[Side.South]);
            var others = new List<RoomDoor>();
            foreach (KeyValuePair<Side, RoomDoor> d in pr.Doors) if (d.Key != Side.South) others.Add(d.Value);
            SetArray(puzzle, "roomDoors", others.ToArray());
            AudioSetup.SetCue(puzzle, "startSound", SoundId.Stamp);
            AudioSetup.SetCue(puzzle, "swapSound", SoundId.MiniGameClick);
            AudioSetup.SetCue(puzzle, "rightSound", SoundId.MiniGameComplete);
            AudioSetup.SetCue(puzzle, "wrongSound", SoundId.MiniGameSpark);
            AudioSetup.SetCue(puzzle, "solvedSound", SoundId.RoomClear);
            return puzzle;
        }

        /// <summary>Not planned yet: the abandoned circus room is just dressed (props block like furniture).</summary>
        private static void BuildAbandoned(PaintedRoom pr)
        {
            Transform root = new GameObject("Dressing").transform;
            root.SetParent(pr.Room.transform, false);
            void Piece(string name, string key, float x, float y, float width, Vector2 collider)
            {
                SpriteRenderer sr = Prop(root, name, key, Px(pr, x, y), width, 9);
                if (collider == Vector2.zero) return;
                var block = new GameObject("Block") { layer = LayerMask.NameToLayer(ObstaclesLayer) };
                block.transform.SetParent(root, false);
                block.transform.position = (Vector2)sr.transform.position + new Vector2(0f, -sr.bounds.size.y * 0.25f);
                block.AddComponent<BoxCollider2D>().size = collider;
                AddDepthSort(sr.gameObject, -sr.bounds.size.y * 0.3f, sr);
            }
            // Balls top-left, crates top-right, the drum low in the middle (the layout drawing).
            Piece("Balls", "Abandoned/Abdnd_object3", 770, 1268, 3f, new Vector2(2.4f, 1.2f));
            Piece("Crates", "Abandoned/Abdnd_object1", 2358, 1210, 4.2f, new Vector2(3.4f, 1.6f));
            Piece("Drum", "Abandoned/Abdnd_object2", 1895, 1857, 3.4f, new Vector2(2.4f, 1.4f));
            Piece("TornFlap", "Abandoned/Abdnd_piece", 560, 2050, 0.8f, Vector2.zero);
            if (pr.Doors.ContainsKey(Side.South)) MoveDoorIntoTear(pr);
        }

        /// <summary>
        /// The way down is the tear in the lower-left wall, not the bottom wall: the doorway, its light,
        /// the portal and the arrival spot move into the tear and face down-left, and the west wall
        /// opens there instead of the south wall.
        /// </summary>
        private static void MoveDoorIntoTear(PaintedRoom pr)
        {
            Transform room = pr.Room.transform;
            Vector2 tear = Px(pr, 684, 2062);                       // middle of the hole in Abandoned_base
            Vector2 outward = new Vector2(-0.7f, -0.72f).normalized; // out through the diagonal wall
            Quaternion turn = Quaternion.Euler(0f, 0f, Mathf.Atan2(outward.x, -outward.y) * Mathf.Rad2Deg); // "down" onto outward

            int obstacles = LayerMask.NameToLayer(ObstaclesLayer);
            foreach (string wall in new[] { "Wall_South_A", "Wall_South_B", "Wall_West" })
            {
                Transform w = room.Find(wall);
                if (w != null) Object.DestroyImmediate(w.gameObject);
            }
            BuildFloorWall(room, pr.Floor, Side.South, null, obstacles);
            BuildFloorWall(room, pr.Floor, Side.West, tear, obstacles);

            Transform door = pr.Doors[Side.South].transform;
            door.SetPositionAndRotation(tear + outward * 0.4f, turn);
            Transform glow = door.Find("Glow");
            if (glow != null && glow.TryGetComponent(out SpriteRenderer glowSr) && glowSr.sprite != null)
            {
                glow.position = tear + outward * 0.15f;
                Vector2 size = glowSr.sprite.bounds.size;
                glow.localScale = new Vector3(2.6f / size.x, 2.2f / size.y, 1f); // fills the tear, not the whole wall
            }
            Transform portal = room.Find("Portal_South");
            if (portal != null) portal.SetPositionAndRotation(tear + outward * 1.3f, turn);
            Transform stop = room.Find("PortalBackstop_South");
            if (stop != null) stop.SetPositionAndRotation(tear + outward * 2.2f, turn);
            if (pr.Arrivals.TryGetValue(Side.South, out Transform arrival)) arrival.position = tear - outward * 1.5f;
        }

        // ------------------------------------------------------------------ end boss: Madam Velour

        /// <summary>Velour's face on the room canvas (she sits in the gap between the fur clumps).</summary>
        // Raised so her fur crowns the room instead of crowding its top edge (her room's camera opens up to match).
        private static readonly Vector2 VelourSeatPx = new Vector2(1440f, 505f);

        /// <summary>
        /// The boss room: the cages over the west and south doorways and Velour in the fur gap. Her
        /// head is there from the start (a still copy until the fight), and once she falls her hooded
        /// head slides up over a seam of light (<see cref="VelourArena"/>). The north door under her
        /// head starts shut and opens with the others when the room is cleared.
        /// </summary>
        private const float VelourCameraZoom = 1.1f;

        private static EnemyBase BuildVelourRoom(Scene scene, PaintedRoom pr, FloorSpec spec, FloorAssets f, List<GameObject> reveal)
        {
            Transform t = pr.Room.transform;
            if (pr.Doors.ContainsKey(Side.West))
                Cage(t, "Cage_West", "Boss/Cage_Side", DoorPoint(pr.Floor, pr.Center, pr.Def, Side.West) + new Vector2(-0.5f, 0.6f), 0.6f);
            if (pr.Doors.ContainsKey(Side.South))
                Cage(t, "Cage_South", "Boss/Cage_Bottom", DoorPoint(pr.Floor, pr.Center, pr.Def, Side.South) + new Vector2(0f, 0.9f), 0.55f);

            Vector2 seat = Px(pr, VelourSeatPx.x, VelourSeatPx.y);
            // A little wider view in her room: the fight reads as big, her crown and hands stay in frame.
            var roomSo = new SerializedObject(pr.Room);
            SerializedProperty camSize = roomSo.FindProperty("cameraSize");
            camSize.floatValue *= VelourCameraZoom;
            roomSo.ApplyModifiedPropertiesWithoutUndo();
            EnemyBase boss = SpawnBoss(scene, t, seat, spec.EndBossDef, f);

            var def = Load<EnemyDefinitionSO>($"{DataEnemies}/{spec.EndBossDef}.asset");
            float scale = def != null ? def.Scale : 1f;
            int order = boss.Body != null ? boss.Body.sortingOrder : 10;

            // Before the fight: her still head, eyes as they start (one red, one gold).
            var idle = new GameObject("Boss_Idle");
            idle.transform.SetParent(t, false);
            idle.transform.position = seat;
            idle.transform.localScale = Vector3.one * scale;
            BossLayer(idle.transform, "Body", "Boss/Boss_Body", order);
            BossLayer(idle.transform, "Eye_Left", "Boss/Eye_Left_Normal", order + 1);
            BossLayer(idle.transform, "Eye_Right", "Boss/Eye_Right_Red", order + 1);

            // After: the hooded head, and the light that seeps out from under it as it slides up.
            var hooded = new GameObject("Boss_Hooded");
            hooded.transform.SetParent(t, false);
            hooded.transform.position = seat;
            hooded.transform.localScale = Vector3.one * scale;
            SpriteRenderer hoodedSr = BossLayer(hooded.transform, null, "Boss/Boss_Hooded", order);

            Vector2 gap = DoorPoint(pr.Floor, pr.Center, pr.Def, Side.North);
            SpriteRenderer behind = LeakLight(t, "Leak_Behind", gap + new Vector2(0f, 0.9f), new Vector2(5.2f, 3.6f), order - 1, new Color(0.45f, 0.8f, 1f, 1f));
            SpriteRenderer front = LeakLight(t, "Leak_Front", gap + new Vector2(0f, 0.1f), new Vector2(6.5f, 2.2f), order + 2, new Color(0.35f, 0.7f, 1f, 1f));

            // After the fight the same glow turns violet and pulses: the north door leads to the secret room.
            var doorGlow = pr.Room.gameObject.AddComponent<DoorGlowOnClear>();
            Set(doorGlow, "room", pr.Room);
            SetArray(doorGlow, "glows", new Object[] { behind, front });

            var arena = pr.Room.gameObject.AddComponent<VelourArena>();
            Set(arena, "floor", pr.Floor);
            Set(arena, "idle", idle);
            Set(arena, "defeated", hoodedSr);
            Set(arena, "leakBehind", behind);
            Set(arena, "leakFront", front);
            return boss;
        }

        private static SpriteRenderer BossLayer(Transform parent, string name, string key, int order)
        {
            GameObject go = parent.gameObject;
            if (name != null)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PuzzleSprite(key, canvasPivot: true);
            sr.sortingOrder = order;
            return sr;
        }

        private static SpriteRenderer LeakLight(Transform room, string name, Vector2 at, Vector2 size, int order, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room, false);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PuzzleSprite("Generic/DoorGlow");
            sr.color = color;
            sr.sortingOrder = order;
            Vector2 s = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            go.transform.localScale = new Vector3(size.x / s.x, size.y / s.y, 1f);
            return sr;
        }

        private static void Cage(Transform room, string name, string key, Vector2 position, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(room, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PuzzleSprite(key);
            sr.sortingOrder = 20; // the player walks in under the bars
        }

        /// <summary>The secret fur nest behind the boss: the floor-2 button and a little health.</summary>
        private static void BuildFurNest(PaintedRoom pr, FloorSpec spec, FloorAssets f)
        {
            Transform t = pr.Room.transform;
            Vector2 c = pr.Floor.center;
            AddLocalizedLabel(t, "SECRET", "room.hidden", c + new Vector2(0f, pr.Floor.height * 0.5f + 0.4f));
            BuildProgressionPickup(t, c + new Vector2(0f, 0.6f), spec.RepairItemId, f);
            CreatePickup<HealthPickup>(t, "Secret_Heal_A", c + new Vector2(-2.6f, -1f), Color.white);
            CreatePickup<HealthPickup>(t, "Secret_Heal_B", c + new Vector2(2.6f, -1f), Color.white);
        }
    }
}
