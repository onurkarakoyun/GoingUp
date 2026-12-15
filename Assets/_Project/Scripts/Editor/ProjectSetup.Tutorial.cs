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
    /// attacking and the combo, the six weapons on a rack with harmless dummies, then each enemy
    /// of the floor alone (Blingo's charge, Bigshot's corks, Screwball's grab), an item pick, a
    /// mixed final fight and the elevator back. Dying respawns you at the last room you entered.
    /// Also: weapon rack and signs shared with the practice range.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string TutorialScene = "Floor_M2_Tutorial";

        // (cell, room kind, sign key, English fallback)
        private static readonly (int x, int y, MapRoomKind kind, string sign, string fallback)[] TutorialRooms =
        {
            (0, 0, MapRoomKind.Start, "tut2.start", "The elevator doors are open. Walk with WASD. SPACE or SHIFT: dash, you take no damage while dashing. Leave through the door on the right."),
            (1, 0, MapRoomKind.Normal, "tut2.attack", "LEFT CLICK: attack. Keep clicking for a 3-hit combo; the last hit is the strongest and lunges you forward. Break the three dummies to open the door."),
            (2, 0, MapRoomKind.Normal, "tut2.weapons", "The weapon rack: walk onto a weapon to take it, swap as often as you like. The dummies never fight back. Try them all, then go right."),
            (3, 0, MapRoomKind.Normal, "tut2.blingo", "BLINGO, the toy car: when it shakes, it is about to charge in a straight line. Dash aside with SPACE! If it hits a wall it is dazed: strike then."),
            (4, 0, MapRoomKind.Normal, "tut2.bigshot", "BIGSHOT fires corks at the sky. The shadow on the floor shows where one will land: get out of it, then close in."),
            (5, 0, MapRoomKind.Normal, "tut2.screwball", "SCREWBALL throws spring gloves. If one grabs you, mash E to break free. While a glove is out, the box takes extra damage."),
            (6, 0, MapRoomKind.Normal, "tut2.items", "Items make you stronger for the whole run; the ones you carry show at the top left. Pick one. Candy hearts heal you, but enemies drop them only rarely."),
            (7, 0, MapRoomKind.Normal, "tut2.finalexit", "Final test: all of them at once. When it is over, the glowing door on the right takes you to the elevator.   ESC: pause and guide"),
        };

        // Weapon tips under the rack (one line each).
        private const bool WithSignBacking = false;
        private const string WeaponTipsKey = "tut2.weapontips";
        private const string WeaponTipsFallback =
            "Tool of Justice: quick combo, lunges forward  ·  Guardian's Blade: fires a beam while at full health";

        // =============================================================== assets

        private static void CreateTutorialAssets()
        {
            var shot = Load<GameObject>(PrefabsDir + "/EnemyShot.prefab").GetComponent<Projectile>();
            var shotData = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            Define("Enemy_TutorialDummy", "tutorial_dummy", "Assets/_Project/Art/Basic/enemy_chaser.png", new Color(0.62f, 0.7f, 0.82f), 1.1f, 0.38f,
                   hp: 45f, speed: 0f, accel: 0f, resist: 1f, contact: 0f, knock: 0f,
                   Load<ChaserBehaviourSO>(DataEnemies + "/Behaviour_Chaser.asset"), null, null);
            // Dodging lesson: a Bigshot that never walks lobs telegraphed corks at you.
            var tutorialLob = GetOrCreate<LobberBehaviourSO>(DataEnemies, "Behaviour_TutorialLobber");
            EditorUtility.CopySerialized(Load<LobberBehaviourSO>(DataEnemies + "/Behaviour_Lobber.asset"), tutorialLob);
            tutorialLob.name = "Behaviour_TutorialLobber";
            tutorialLob.ImpactDamage = 8f;
            // The standing teacher only lobs: no phases, no horse.
            tutorialLob.StandSprite = tutorialLob.ShootSprite = tutorialLob.HorseSprite = null;
            tutorialLob.FireInterval = 2.8f;
            EditorUtility.SetDirty(tutorialLob);
            Define("Enemy_TutorialTurret", "bigshot", "Assets/_Project/Art/Basic/enemy_chaser.png", Color.white, 2.8f, 0.36f,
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
                    Content = MapRoomContent.Arena
                });
            }
            map.Links = new List<MapLink>();
            for (int x = 0; x < TutorialRooms.Length - 1; x++)
                map.Links.Add(new MapLink { A = new Vector2Int(x, 0), B = new Vector2Int(x + 1, 0), Type = MapLinkType.Door });
            EditorUtility.SetDirty(map);
            return map;
        }

        // =============================================================== scene

        /// <summary>
        /// The tutorial in the floor's own painted rooms: the elevator room to start, then the red
        /// striped room for every lesson. The last room's east doorway is the way out.
        /// </summary>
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
            var blingo = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            var bigshot = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");
            var screwball = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset");
            var ghost = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_GhostSpawn.asset");
            int last = TutorialRooms.Length - 1;

            Transform systems = new GameObject("--- Systems").transform;
            Transform roomsRoot = new GameObject("--- Rooms").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;
            AddGlobalLight(systems);
            AudioSetup.AddSceneAmbience(systems, SoundId.MusicExplore); // the soundtrack, as on the floors

            // ---------------- room shells: the elevator, then the red room for every lesson
            var shells = new Dictionary<Vector2Int, PaintedRoom>();
            var checkpoints = new List<TutorialRespawner.Checkpoint>();
            foreach (var t in TutorialRooms)
            {
                var cell = new Vector2Int(t.x, t.y);
                var open = new HashSet<Side>();
                if (cell.x > 0) open.Add(Side.West);
                if (cell.x < last || cell.x == last) open.Add(Side.East); // the last east door is the exit
                // Fights lock the doors until cleared; the rack, the items and the elevator stay open.
                RoomType type = cell.x == 0 || cell.x == 2 ? RoomType.Hub : cell.x == 6 ? RoomType.Treasure : RoomType.Arena;
                // The start room uses the red striped room too (playtest: the cabin art stood out).
                PaintedRoomDef def = PaintedRooms["generic_a"];
                Vector2 center = new Vector2(cell.x * PaintedStride.x, 0f);
                PaintedRoom pr = CreatePaintedRoom(roomsRoot, $"Tutorial_{t.x}_{t.y}", center, type, f, def, open);
                Set(pr.Room, "cell", cell);
                Set(pr.Room, "mapChannel", f.A.MapEvents);
                foreach (Side side in open) AddDoorway(pr, side, $"Door_{side}", false);
                shells[cell] = pr;
                checkpoints.Add(new TutorialRespawner.Checkpoint
                {
                    Cell = cell,
                    Point = cell.x == 0 ? pr.Floor.center + new Vector2(-2f, 0f) : new Vector2(pr.Floor.xMin + 1.6f, pr.Floor.center.y)
                });
            }
            for (int x = 0; x < last; x++)
            {
                LinkPortal(shells[new Vector2Int(x, 0)], Side.East, shells[new Vector2Int(x + 1, 0)]);
                LinkPortal(shells[new Vector2Int(x + 1, 0)], Side.West, shells[new Vector2Int(x, 0)]);
            }

            // ---------------- lessons
            Vector2 start = Vector2.zero;
            foreach (var t in TutorialRooms)
            {
                var cell = new Vector2Int(t.x, t.y);
                PaintedRoom pr = shells[cell];
                Transform room = pr.Room.transform;
                Vector2 c = pr.Floor.center;
                Vector2 signPos = cell.x == 0 ? c + new Vector2(0f, -pr.Floor.height * 0.5f + 0.9f) : new Vector2(c.x, pr.Floor.yMax - 0.9f);
                AddTutorialSign(room, t.sign, t.fallback, signPos, cell.x == 0 ? 8f : pr.Floor.width - 1f);

                WaveSpawner waves = null;
                switch (cell.x)
                {
                    case 0:
                        start = c;
                        break;
                    case 1: // attack + combo
                        waves = CreateWaveSpawner(room, c, new List<Wave> { MakeWave(0.4f, (dummy, 3)) }, f);
                        break;
                    case 2: // weapon rack with standing dummies that come back
                    {
                        BuildWeaponRack(room, c + new Vector2(0f, 0.9f), 5f, new[] { "sword", "guardians_blade" });
                        AddTutorialSign(room, WeaponTipsKey, WeaponTipsFallback, new Vector2(c.x, pr.Floor.yMin + 0.75f), pr.Floor.width - 0.6f, 2.6f, 1.5f);
                        var respawnGo = new GameObject("Dummies");
                        respawnGo.transform.SetParent(room, false);
                        var points = new List<Transform>();
                        foreach (Vector2 off in new[] { new Vector2(-4.6f, -1.8f), new Vector2(-1.6f, -2f), new Vector2(1.6f, -2f), new Vector2(4.6f, -1.8f) })
                        {
                            var point = new GameObject("Point").transform;
                            point.SetParent(respawnGo.transform, false);
                            point.position = c + off;
                            points.Add(point);
                        }
                        var respawner = respawnGo.AddComponent<DummyRespawner>();
                        Set(respawner, "enemyPrefab", f.EnemyPrefab);
                        Set(respawner, "definition", dummy); // standing dummies: they never walk into you
                        Set(respawner, "targets", f.A.TargetRegistry);
                        SetArray(respawner, "points", points.ToArray());
                        break;
                    }
                    case 3: // Blingo: one alone, then two
                        waves = CreateWaveSpawner(room, c, new List<Wave> { MakeWave(0.6f, (blingo, 1)), MakeWave(0.8f, (blingo, 2)) }, f);
                        break;
                    case 4: // Bigshot: a standing one to learn the shadows, then the real marionette
                        waves = CreateWaveSpawner(room, c, new List<Wave> { MakeWave(0.6f, (turret, 1)), MakeWave(0.8f, (bigshot, 1)) }, f);
                        break;
                    case 5: // Screwball: grabbed at least once
                        waves = CreateWaveSpawner(room, c, new List<Wave> { MakeWave(0.6f, (screwball, 1)), MakeWave(0.8f, (screwball, 2)) }, f);
                        break;
                    case 6: // pick one of three items, plus a heal
                    {
                        var holder = new GameObject("ItemChoice");
                        holder.transform.SetParent(room, false);
                        var plinths = new List<Transform>();
                        for (int i = -1; i <= 1; i++)
                            plinths.Add(Plinth(holder.transform, $"Plinth_{i + 1}", c + new Vector2(i * 3.2f, 0.6f)).transform);
                        var spawner = holder.AddComponent<ItemChoiceSpawner>();
                        Set(spawner, "pool", f.A.ItemDatabase);
                        Set(spawner, "pickupPrefab", f.PickupPrefab);
                        Set(spawner, "runState", f.A.RunState);
                        SetArray(spawner, "points", plinths.ToArray());
                        holder.AddComponent<ChoiceGroup>();
                        CreatePickup<HealthPickup>(room, "Tutorial_Heal", c + new Vector2(0f, -2.4f), Color.white);
                        break;
                    }
                    default: // everything together, ghosts included; the east doorway is the exit
                    {
                        var wavesList = new List<Wave>
                        {
                            MakeWave(0.8f, (blingo, 2)),
                            ghost != null ? MakeWave(1f, (bigshot, 1), (screwball, 1), (ghost, 2)) : MakeWave(1f, (bigshot, 1), (screwball, 1)),
                            MakeWave(1.2f, (blingo, 1), (bigshot, 1), (screwball, 1))
                        };
                        waves = CreateWaveSpawner(room, c, wavesList, f);
                        Vector2 door = DoorPoint(pr.Floor, pr.Center, pr.Def, Side.East);
                        var exitGo = new GameObject("TutorialExit");
                        exitGo.transform.SetParent(room, false);
                        exitGo.transform.position = door + Vector2.right * 0.9f;
                        var col = exitGo.AddComponent<BoxCollider2D>();
                        col.isTrigger = true;
                        col.size = new Vector2(1.2f, DoorGap);
                        var exit = exitGo.AddComponent<TutorialExit>();
                        Set(exit, "reachedElevator", f.A.ReachedElevator);
                        break;
                    }
                }
                if (waves != null)
                {
                    FitSpawnPoints(waves, pr.Floor);
                    // Nothing spawns on top of the lesson text along the top wall.
                    float below = signPos.y - 2f;
                    foreach (Transform sp in waves.transform)
                        if (sp.position.y > below) sp.position = new Vector2(sp.position.x, below);
                }

                var so = new SerializedObject(pr.Room);
                SerializedProperty doorList = so.FindProperty("doors");
                var roomDoors = new List<RoomDoor>(pr.Doors.Values);
                doorList.arraySize = roomDoors.Count;
                for (int i = 0; i < roomDoors.Count; i++) doorList.GetArrayElementAtIndex(i).objectReferenceValue = roomDoors[i];
                so.FindProperty("waves").objectReferenceValue = waves;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ---------------- player: never ends the run here, respawns instead
            GameObject player = BuildPlayer(actors, f.A);
            player.transform.position = start + new Vector2(-2f, 0f);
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

            // ---------------- camera, HUD (camera cuts room to room like the floor)
            PaintedRoom first = shells[Vector2Int.zero];
            BuildCamera(cameras, f.A, player.transform);
            Transform rig = cameras.GetChild(0);
            Object.DestroyImmediate(rig.GetComponent<CameraFollow2D>());
            rig.position = new Vector3(first.Center.x, first.Center.y, -10f);
            Camera cam = rig.GetComponentInChildren<Camera>();
            cam.orthographicSize = first.Room.GetComponent<BoxCollider2D>().size.y * 0.5f * 1.03f;
            cam.backgroundColor = Color.black;
            var roomCam = rig.gameObject.AddComponent<CameraRoomController>();
            Set(roomCam, "roomEntered", f.RoomEntered);

            BuildHud(ui, f.A);
            MinimapHUD minimap = BuildMapHud(ui, map, f.A, out EscapeTimerHUD _);
            AddMinimapExpander(minimap, f.A);
            BuildPolishUi(ui, f.A, withSummary: false);
            BuildJuiceUi(ui, f.A, 0);
            BuildEventSystem(systems);
            BuildInteractPrompt(ui);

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
            => AddTutorialSign(parent, key, fallback, position, width, 3.9f, 2.2f);

        private static void AddTutorialSign(Transform parent, string key, string fallback, Vector2 position, float width, float fontSize, float height)
        {
            var go = new GameObject("Sign_" + key);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var tmp = new GameObject("Text").AddComponent<TextMeshPro>();
            tmp.transform.SetParent(go.transform, false);
            tmp.text = fallback;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.72f);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = new Vector2(width, height + 0.3f);
            tmp.sortingOrder = -20;
            FontSetup.UseBody(tmp);
            Localize(tmp, key);

            // Readable without a board: a dark edge round the letters.
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(20, 10, 25, 255);
            if (!WithSignBacking) return; // plain text on the wall
            var back = new GameObject("Backing");
            back.transform.SetParent(go.transform, false);
            var sr = back.AddComponent<SpriteRenderer>();
            sr.sortingOrder = -21;
            // The hand-drawn information board (UI2/Sign), sliced to the sign's size.
            Sprite board = LoadArtSprite("UI2/Sign", 1f, new Vector2(0.5f, 0.5f));
            if (board != null)
            {
                // Drawn whole (not sliced), stretched to the sign.
                sr.sprite = board;
                Vector2 bs = board.bounds.size;
                back.transform.localScale = new Vector3((width + 1.2f) / bs.x, (height + 0.6f) / bs.y, 1f);
                sr.color = Color.white;
            }
            else
            {
                back.transform.localScale = new Vector3(width + 0.6f, height, 1f);
                sr.sprite = GetWhiteSprite();
                sr.color = new Color(0.05f, 0.04f, 0.035f, 0.72f);
            }
        }

        /// <summary>Practice range: every weapon on its own plinth, reusable.</summary>
        private static void BuildWeaponRack(Transform parent, Vector2 center, float spacing = 3.1f, string[] only = null)
        {
            var db = Load<WeaponDatabaseSO>(WeaponSetup.DatabasePath);
            var holder = new GameObject("WeaponRack");
            holder.transform.SetParent(parent, false);
            var weapons = new List<WeaponDataSO>();
            foreach (WeaponDataSO w in db.Weapons)
                if (w != null && (only == null || System.Array.IndexOf(only, w.Id) >= 0)) weapons.Add(w);
            int n = weapons.Count;
            for (int i = 0; i < n; i++)
            {
                GameObject plinth = Plinth(holder.transform, $"Rack_{weapons[i].Id}",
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
                Set(pedestal, "weapon", weapons[i]);
                Set(pedestal, "icon", icon);
                Set(pedestal, "label", label);
                Set(pedestal, "reusable", true);
                Set(pedestal, "compareRadius", 2.2f);
                AudioSetup.SetCue(pedestal, "equipSound", SoundId.SwordParry);
            }
        }
    }
}
