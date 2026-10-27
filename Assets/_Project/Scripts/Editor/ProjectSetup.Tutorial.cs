using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Interaction;
using Elevator.Core.Map;
using Elevator.Enemies;
using Elevator.Input;
using Elevator.Items;
using Elevator.MiniGames;
using Elevator.Player;
using Elevator.Rooms;
using Elevator.Skills;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Floor -2: the tutorial. A straight line of rooms, each teaching one thing with a sign:
    /// moving + dash, attacking, cutting bullets, consoles + cracked walls (hidden room), skills,
    /// then the elevator back. Dying respawns you at the last room you entered.
    /// Also: weapon rack and signs shared with the practice range.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string TutorialScene = "Floor_M2_Tutorial";

        // (cell, room kind, sign key, English fallback)
        private static readonly (int x, int y, MapRoomKind kind, string sign, string fallback)[] TutorialRooms =
        {
            (0, 0, MapRoomKind.Start, "tut.start", "The elevator doors are open. Walk with WASD and leave through the door on the right."),
            (1, 0, MapRoomKind.Normal, "tut.move", "SPACE: Mirror Dash. The electric floor pulses: cross while it is off, or dash over it."),
            (2, 0, MapRoomKind.Normal, "tut.attack", "LEFT CLICK (or the arrow keys): attack. Keep pressing for a 3-hit combo; the last hit is the strongest. Break the dummies to open the door."),
            (3, 0, MapRoomKind.Normal, "tut.parry", "This turret shoots. Swing your sword to cut bullets out of the air, then close in and destroy it. If you die, you come back here."),
            (4, 0, MapRoomKind.Normal, "tut.console", "Click the console and solve the puzzle to open the room. Keep moving while enemies come. See the cracked wall? Hit it 3 times."),
            (4, 1, MapRoomKind.Hidden, "tut.hidden", "A secret room! Items make you permanently stronger."),
            (5, 0, MapRoomKind.Normal, "tut.skills", "Q: EMP stuns nearby enemies. E: Steel Cable yanks an enemy to you. Clear the last waves."),
            (6, 0, MapRoomKind.Normal, "tut.exit", "Training complete. Step into the elevator.   TAB: map   ESC: menu"),
        };

        // =============================================================== assets

        private static void CreateTutorialAssets()
        {
            var shot = Load<GameObject>(PrefabsDir + "/EnemyShot.prefab").GetComponent<Projectile>();
            var shotData = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            Define("Enemy_TutorialDummy", "tutorial_dummy", "Assets/Sprites/enemy_chaser.png", new Color(0.62f, 0.7f, 0.82f), 1.1f, 0.38f,
                   hp: 45f, speed: 0f, accel: 0f, resist: 1f, contact: 0f, knock: 0f,
                   Load<ChaserBehaviourSO>(DataEnemies + "/Behaviour_Chaser.asset"), null, null);
            // Dodging lesson: a Bigshot that never walks lobs telegraphed corks at you.
            var tutorialLob = GetOrCreate<LobberBehaviourSO>(DataEnemies, "Behaviour_TutorialLobber");
            EditorUtility.CopySerialized(Load<LobberBehaviourSO>(DataEnemies + "/Behaviour_Lobber.asset"), tutorialLob);
            tutorialLob.name = "Behaviour_TutorialLobber";
            tutorialLob.ImpactDamage = 8f;
            tutorialLob.FireInterval = 2.8f;
            EditorUtility.SetDirty(tutorialLob);
            Define("Enemy_TutorialTurret", "bigshot", "Assets/Sprites/enemy_chaser.png", Color.white, 1.4f, 0.36f,
                   hp: 90f, speed: 0f, accel: 0f, resist: 1f, contact: 0f, knock: 0f, tutorialLob, null, null);
            Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_TutorialTurret.asset").Id = "tutorial_turret";
            var blingo = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            DefineTable("SpawnTable_Tutorial", 2, new Vector2(2.5f, 4f), (blingo, 1f));
        }

        private static FloorMapSO CreateTutorialMap()
        {
            EnsureFolder(DataMap);
            var map = GetOrCreate<FloorMapSO>(DataMap, "FloorMap_Tutorial");
            map.Rooms = new List<MapRoom>();
            foreach (var r in TutorialRooms)
            {
                map.Rooms.Add(new MapRoom
                {
                    Id = $"Tutorial_{r.x}_{r.y}",
                    Cell = new Vector2Int(r.x, r.y),
                    Kind = r.kind,
                    Content = r.x == 4 && r.y == 0 ? MapRoomContent.Console : MapRoomContent.Arena
                });
            }
            map.Links = new List<MapLink>();
            for (int x = 0; x < 6; x++)
                map.Links.Add(new MapLink { A = new Vector2Int(x, 0), B = new Vector2Int(x + 1, 0), Type = MapLinkType.Door });
            map.Links.Add(new MapLink { A = new Vector2Int(4, 0), B = new Vector2Int(4, 1), Type = MapLinkType.CrackedWall });
            EditorUtility.SetDirty(map);
            return map;
        }

        // =============================================================== scene

        private static string BuildTutorialScene()
        {
            string path = ScenesDir + "/" + TutorialScene + ".unity";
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
            FloorMapSO map = CreateTutorialMap();
            var dummy = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_TutorialDummy.asset");
            var turret = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_TutorialTurret.asset");
            var chaser = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            var shooter = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");

            Transform systems = new GameObject("--- Systems").transform;
            Transform roomsRoot = new GameObject("--- Rooms").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;
            AddGlobalLight(systems);
            AudioSetup.AddSceneAmbience(systems, SoundId.AmbIndustrialDrone);

            // ---------------- doors / cracked wall
            Transform links = new GameObject("Doors").transform;
            links.SetParent(roomsRoot, false);
            var doorsByRoom = new Dictionary<Vector2Int, List<RoomDoor>>();
            var openSides = new Dictionary<Vector2Int, HashSet<Side>>();
            foreach (MapRoom r in map.Rooms)
            {
                doorsByRoom[r.Cell] = new List<RoomDoor>();
                openSides[r.Cell] = new HashSet<Side>();
            }
            foreach (MapLink link in map.Links)
            {
                Vector2 mid = (CellCenter(link.A) + CellCenter(link.B)) * 0.5f;
                bool vertical = link.A.x == link.B.x;
                openSides[link.A].Add(SideToward(link.A, link.B));
                openSides[link.B].Add(SideToward(link.B, link.A));
                if (link.Type == MapLinkType.CrackedWall)
                {
                    CreateCrackedWall(links, "Cracked_Tutorial", mid, vertical, link.B, f);
                    continue;
                }
                RoomDoor door = CreateDoor(links, $"Door_{link.A.x}_{link.B.x}", mid, horizontal: vertical);
                doorsByRoom[link.A].Add(door);
                doorsByRoom[link.B].Add(door);
            }

            // ---------------- rooms
            var checkpoints = new List<TutorialRespawner.Checkpoint>();
            Vector2 start = Vector2.zero;
            foreach (var t in TutorialRooms)
            {
                var cell = new Vector2Int(t.x, t.y);
                Vector2 c = CellCenter(cell);
                RoomType type = cell.x == 2 || cell.x == 3 || cell.x == 5 ? RoomType.Arena
                    : cell.x == 4 && cell.y == 0 ? RoomType.Combat
                    : cell.y == 1 ? RoomType.Treasure : RoomType.Hub;
                RoomController room = CreateRoom(roomsRoot, $"Tutorial_{t.x}_{t.y}", c, type, f, new List<Side>(openSides[cell]).ToArray());
                Set(room, "cell", cell);
                Set(room, "mapChannel", f.A.MapEvents);
                checkpoints.Add(new TutorialRespawner.Checkpoint
                {
                    Cell = cell,
                    Point = t.kind == MapRoomKind.Start ? c + new Vector2(-3f, 0f)
                        : cell.y == 1 ? c + new Vector2(0f, RoomH / 2f - 2f)
                        : c + new Vector2(-RoomW / 2f + 2.2f, 0f)
                });

                // Sign near the entrance (top-left of the room)
                Vector2 signPos = cell.y == 1 ? c + new Vector2(0f, 1.6f)
                    : t.kind == MapRoomKind.Start ? c + new Vector2(0.5f, -2.7f) : c + new Vector2(-2.5f, 3.4f);
                AddTutorialSign(room.transform, t.sign, t.fallback, signPos, cell.x == 0 || cell.x == 6 ? 9f : 11f);

                WaveSpawner waves = null;
                ContinuousSpawner streamer = null;
                ConsoleSlot console = null;
                switch (cell.x)
                {
                    case 0:
                        start = c;
                        BuildElevatorInterior(room.transform, c, Side.East, "-2");
                        break;
                    case 1:
                        CreateHazardStrip(room.transform, c + new Vector2(-1.5f, 0f), new Vector2(1.4f, RoomH - 2f));
                        CreateHazardStrip(room.transform, c + new Vector2(2.5f, 0f), new Vector2(1.4f, RoomH - 2f));
                        break;
                    case 2:
                        waves = CreateWaveSpawner(room.transform, c, new List<Wave> { MakeWave(0.4f, (dummy, 3)) }, f);
                        break;
                    case 3:
                        waves = CreateWaveSpawner(room.transform, c, new List<Wave> { MakeWave(0.6f, (turret, 1)) }, f);
                        break;
                    case 4:
                        if (cell.y == 0)
                        {
                            console = BuildConsoleSlot(room.transform, c + new Vector2(2f, -0.2f), f, "wire_match");
                            streamer = CreateRoomSpawner(room.transform, c, "SpawnTable_Tutorial", f);
                        }
                        else
                        {
                            var holder = new GameObject("SecretItem");
                            holder.transform.SetParent(room.transform, false);
                            GameObject plinth = Plinth(holder.transform, "Plinth", c + new Vector2(0f, -0.8f));
                            var spawner = holder.AddComponent<ItemChoiceSpawner>();
                            Set(spawner, "pool", f.A.ItemDatabase);
                            Set(spawner, "pickupPrefab", f.PickupPrefab);
                            Set(spawner, "runState", f.A.RunState);
                            SetArray(spawner, "points", new[] { plinth.transform });
                            CreatePickup<HealthPickup>(room.transform, "Secret_Heal", c + new Vector2(3f, -0.8f), Color.white);
                        }
                        break;
                    case 5:
                        waves = CreateWaveSpawner(room.transform, c, new List<Wave>
                        {
                            MakeWave(0.8f, (chaser, 3)),
                            MakeWave(1.2f, (chaser, 2), (shooter, 1))
                        }, f);
                        break;
                    case 6:
                        BuildElevatorInterior(room.transform, c, Side.West, "-2");
                        var exitGo = new GameObject("TutorialExit");
                        exitGo.transform.SetParent(room.transform, false);
                        exitGo.transform.position = c + new Vector2(1f, 0f);
                        var col = exitGo.AddComponent<BoxCollider2D>();
                        col.isTrigger = true;
                        col.size = new Vector2(RoomW - 7f, RoomH - 3f);
                        var exit = exitGo.AddComponent<TutorialExit>();
                        Set(exit, "reachedElevator", f.A.ReachedElevator);
                        break;
                }

                var so = new SerializedObject(room);
                SerializedProperty doorList = so.FindProperty("doors");
                List<RoomDoor> roomDoors = doorsByRoom[cell];
                doorList.arraySize = roomDoors.Count;
                for (int i = 0; i < roomDoors.Count; i++) doorList.GetArrayElementAtIndex(i).objectReferenceValue = roomDoors[i];
                so.FindProperty("waves").objectReferenceValue = waves;
                so.FindProperty("spawner").objectReferenceValue = streamer;
                so.FindProperty("consoleSlot").objectReferenceValue = console;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---------------- player: never ends the run here, respawns instead
            SkillData[] skills =
            {
                Load<SkillData>(DataSkills + "/Skill_MirrorDash.asset"),
                Load<SkillData>(DataSkills + "/Skill_EMP.asset"),
                Load<SkillData>(DataSkills + "/Skill_SteelCable.asset")
            };
            GameObject player = BuildPlayer(actors, f.A, skills);
            player.transform.position = start + new Vector2(-3f, 0f);
            Set(player.GetComponent<Health>(), "diedChannel", null);
            var respawn = player.AddComponent<TutorialRespawner>();
            Set(respawn, "mapEvents", f.A.MapEvents);
            Set(respawn, "visual", player.transform.Find("Visual"));
            var rso = new SerializedObject(respawn);
            SerializedProperty cps = rso.FindProperty("checkpoints");
            cps.arraySize = checkpoints.Count;
            for (int i = 0; i < checkpoints.Count; i++)
            {
                cps.GetArrayElementAtIndex(i).FindPropertyRelative("Cell").vector2IntValue = checkpoints[i].Cell;
                cps.GetArrayElementAtIndex(i).FindPropertyRelative("Point").vector2Value = checkpoints[i].Point;
            }
            rso.ApplyModifiedPropertiesWithoutUndo();

            // ---------------- camera, HUD
            BuildCamera(cameras, f.A, player.transform);
            Transform rig = cameras.GetChild(0);
            Object.DestroyImmediate(rig.GetComponent<CameraFollow2D>());
            rig.position = new Vector3(start.x, start.y, -10f);
            rig.GetComponentInChildren<Camera>().orthographicSize = 5.6f;
            var roomCam = rig.gameObject.AddComponent<CameraRoomController>();
            Set(roomCam, "roomEntered", f.RoomEntered);

            BuildHud(ui, f.A);
            MinimapHUD minimap = BuildMapHud(ui, map, f.A, out EscapeTimerHUD _);
            AddMinimapExpander(minimap, f.A);
            BuildPolishUi(ui, f.A, withSummary: false);
            BuildJuiceUi(ui, f.A, 0);
            BuildEventSystem(systems);

            var numbers = new GameObject("DamageNumberSpawner").AddComponent<DamageNumberSpawner>();
            numbers.transform.SetParent(systems, false);
            Set(numbers, "channel", f.A.DamageNumbers);

            var raycaster = new GameObject("WorldPointerRaycaster").AddComponent<WorldPointerRaycaster>();
            raycaster.transform.SetParent(systems, false);
            Set(raycaster, "input", f.A.InputReader);

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        // =============================================================== shared helpers

        /// <summary>World-space instruction plaque (localized, body font, dark backing).</summary>
        private static void AddTutorialSign(Transform parent, string key, string fallback, Vector2 position, float width)
        {
            var go = new GameObject("Sign_" + key);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var tmp = new GameObject("Text").AddComponent<TextMeshPro>();
            tmp.transform.SetParent(go.transform, false);
            tmp.text = fallback;
            tmp.fontSize = 2.6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.72f);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = new Vector2(width, 2.2f);
            tmp.sortingOrder = -20;
            FontSetup.UseBody(tmp);
            Localize(tmp, key);

            var back = new GameObject("Backing");
            back.transform.SetParent(go.transform, false);
            back.transform.localScale = new Vector3(width + 0.6f, 1.9f, 1f);
            var sr = back.AddComponent<SpriteRenderer>();
            sr.sprite = GetWhiteSprite();
            sr.color = new Color(0.05f, 0.04f, 0.035f, 0.72f);
            sr.sortingOrder = -21;
        }

        /// <summary>Practice range: every weapon on its own plinth, reusable.</summary>
        private static void BuildWeaponRack(Transform parent, Vector2 center)
        {
            var db = Load<WeaponDatabaseSO>(WeaponSetup.DatabasePath);
            var holder = new GameObject("WeaponRack");
            holder.transform.SetParent(parent, false);
            int n = db.Weapons.Count;
            const float spacing = 3.1f;
            for (int i = 0; i < n; i++)
            {
                GameObject plinth = Plinth(holder.transform, $"Rack_{db.Weapons[i].Id}",
                                           center + new Vector2((i - (n - 1) / 2f) * spacing, 0f));
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(plinth.transform, false);
                iconGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                var icon = iconGo.AddComponent<SpriteRenderer>();
                icon.sortingOrder = 8;
                var labelGo = new GameObject("Label");
                labelGo.transform.SetParent(plinth.transform, false);
                labelGo.transform.localPosition = new Vector3(0f, -0.8f, 0f);
                var label = labelGo.AddComponent<TextMeshPro>();
                label.fontSize = 2.6f;
                label.alignment = TextAlignmentOptions.Top;
                label.color = new Color(0.85f, 0.95f, 1f);
                label.rectTransform.pivot = new Vector2(0.5f, 1f);
                label.rectTransform.sizeDelta = new Vector2(3f, 2.2f);
                label.sortingOrder = 8;
                var col = plinth.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.6f;
                var pedestal = plinth.AddComponent<WeaponPedestal>();
                Set(pedestal, "weapon", db.Weapons[i]);
                Set(pedestal, "icon", icon);
                Set(pedestal, "label", label);
                Set(pedestal, "reusable", true);
                Set(pedestal, "compareRadius", 2.2f);
                AudioSetup.SetCue(pedestal, "equipSound", SoundId.SwordParry);
            }
        }
    }
}
