using System;
using System.Collections.Generic;
using System.IO;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Enemies;
using Elevator.Hub;
using Elevator.Input;
using Elevator.MiniGames;
using Elevator.Rooms;
using Elevator.Items;
using Elevator.Menu;
using Elevator.Skills;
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
    /// One-click, idempotent project build for Milestones 1-2:
    /// data assets, prefabs, and the Bootstrap / ElevatorHub / Floor_01 / Sandbox scenes.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string DataEnemies = Root + "/Data/Enemies";
        private const string DataHub = Root + "/Data/Hub";
        private const string PrefabsEnemies = Root + "/Prefabs/Enemies";
        private const string PrefabsVfx = Root + "/Prefabs/VFX";
        private const string Generated = Root + "/Art/Generated";
        private const string EnemyLayer = "Enemy";

        private const string ButtonSheet = "Assets/Assets/dügme.png";
        private const string ButtonInstalled = "dügme_11";
        private const string ButtonMissing = "dügme_10";
        private const string ButtonBell = "dügme_7";

        [MenuItem("Elevator/Setup/Build All")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureLayer(ObstaclesLayer);
            EnsureLayer(InteractableLayer);
            EnsureLayer(EnemyLayer);
            EnsureFolders();
            EnsureFolder(DataEnemies);
            EnsureFolder(DataHub + "/Floors");
            EnsureFolder(PrefabsEnemies);
            EnsureFolder(PrefabsVfx);
            EnsureFolder(Generated);

            // Generated art + assets + prefabs first (all persisted before any scene work).
            GetWhiteSprite();
            GetCircleSprite();
            GetRingSprite();
            ImportIcons();
            Assets a = CreateAssets();
            AudioSetup.Ensure(); // sound channels must exist before prefabs/scenes wire their cues
            CreateTearPrefab(a.TearData);
            CreateEnemyAssetsAndPrefabs();
            CreateHubAssets();
            CreateItemAssets();
            CreateSkillAssets();
            CreateFloor01Assets();
            LocalizationSetup.Ensure();
            CreateCompendiumAssets();
            ConfigureFlow();
            AssetDatabase.SaveAssets();

            string bootstrap = BuildBootstrapScene();
            string sandbox = CreateSandboxScene();
            string hub = BuildHubScene();
            string floor01 = BuildFloor01Scene();
            string practice = BuildPracticeScene();
            string mainMenu = BuildMainMenuScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(bootstrap, true),
                new EditorBuildSettingsScene(mainMenu, true),
                new EditorBuildSettingsScene(hub, true),
                new EditorBuildSettingsScene(floor01, true),
                new EditorBuildSettingsScene(practice, true),
                new EditorBuildSettingsScene(sandbox, true)
            };

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(bootstrap, OpenSceneMode.Single);
            Debug.Log("[Elevator] Build All complete. Open Bootstrap and press Play.");
        }

        // =============================================================== flow config

        private static void ConfigureFlow()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameFlowConfigSO>(DataGameFlow + "/GameFlowConfig.asset");
            var so = new SerializedObject(config);
            so.FindProperty("homeState").enumValueIndex = (int)HomeState.MainMenu;
            so.FindProperty("mainMenuScene").stringValue = "MainMenu";

            var entries = new List<(int, string)>
            {
                // Tutorial has no scene yet: it uses the old player sandbox for now.
                (-2, "Sandbox_Player"), (-1, "Floor_M1_Practice"),
                (1, "Floor_01"), (2, "Floor_02"), (3, "Floor_03"), (4, "Floor_04"), (5, "Floor_05_Boss")
            };
            SerializedProperty floors = so.FindProperty("floors");
            floors.arraySize = entries.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                SerializedProperty e = floors.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("FloorNumber").intValue = entries[i].Item1;
                e.FindPropertyRelative("SceneName").stringValue = entries[i].Item2;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =============================================================== enemies

        private static void CreateEnemyAssetsAndPrefabs()
        {
            var shake = AssetDatabase.LoadAssetAtPath<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");
            int obstacles = LayerMask.GetMask(ObstaclesLayer);

            // Enemy projectile
            var shotData = GetOrCreate<ProjectileDataSO>(DataCombat, "EnemyShotData");
            shotData.Speed = 6f;
            shotData.Damage = 10f;
            shotData.Lifetime = 2.5f;
            shotData.KnockbackForce = 3f;
            shotData.ObstacleMask = LayerMask.GetMask("Default", ObstaclesLayer);
            EditorUtility.SetDirty(shotData);
            Projectile shotPrefab = CreateProjectilePrefab(PrefabsDir + "/EnemyShot.prefab", "EnemyShot",
                                                           new Color(0.75f, 0.3f, 1f), 0.7f);

            GameObject deathVfx = CreateDeathVfxPrefab();

            // Behaviours
            var chaser = GetOrCreate<ChaserBehaviourSO>(DataEnemies, "Behaviour_Chaser");
            var shooter = GetOrCreate<ShooterBehaviourSO>(DataEnemies, "Behaviour_Shooter");
            var charger = GetOrCreate<ChargerBehaviourSO>(DataEnemies, "Behaviour_Charger");
            charger.WallImpactShake = shake;
            EditorUtility.SetDirty(charger);
            var turret = GetOrCreate<TurretBehaviourSO>(DataEnemies, "Behaviour_Turret");

            // Definitions
            Define("Enemy_Chaser", "chaser", "Assets/Sprites/enemy_chaser.png", Color.white, 1f, 0.35f,
                   hp: 25f, speed: 3.2f, accel: 25f, resist: 0f, contact: 10f, knock: 7f, chaser, null, null);
            Define("Enemy_Shooter", "shooter", "Assets/Sprites/enemy_crying_mask.png", Color.white, 1f, 0.38f,
                   hp: 30f, speed: 2.2f, accel: 18f, resist: 0f, contact: 10f, knock: 6f, shooter, shotPrefab, shotData);
            Define("Enemy_Charger", "charger", "Assets/Sprites/enemy_floating_heart.png", new Color(1f, 0.65f, 0.4f), 1.25f, 0.4f,
                   hp: 45f, speed: 2.5f, accel: 20f, resist: 0.6f, contact: 20f, knock: 12f, charger, null, null);
            Define("Enemy_Turret", "turret", "Assets/Sprites/icon_skull.png", new Color(0.8f, 0.85f, 1f), 1.3f, 0.4f,
                   hp: 50f, speed: 0f, accel: 0f, resist: 1f, contact: 10f, knock: 6f, turret, shotPrefab, shotData);

            // Generic enemy prefab
            string path = PrefabsEnemies + "/Enemy.prefab";
            var go = new GameObject("Enemy") { layer = LayerMask.NameToLayer(EnemyLayer) };
            try
            {
                var visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 9;

                go.AddComponent<Rigidbody2D>();
                var col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.4f;

                var health = go.AddComponent<Health>();
                Set(health, "faction", Faction.Enemy);
                Set(health, "damageNumberChannel", AssetDatabase.LoadAssetAtPath<DamageNumberChannelSO>(DataEvents + "/DamageNumbers.asset"));

                var hit = go.AddComponent<HitFeedback>();
                Set(hit, "flashRenderer", sr);
                Set(hit, "flashColor", Color.white);
                Set(hit, "punchTarget", visual.transform);
                AudioSetup.SetCue(hit, "hitSound", SoundId.HitEnemy);

                var death = go.AddComponent<DestroyOnDeath>();
                Set(death, "visual", go.transform);
                Set(death, "deathVfxPrefab", deathVfx);

                var motor = go.AddComponent<EnemyMotor2D>();
                SetLayerMask(motor, "obstacleMask", obstacles);

                var launcher = go.AddComponent<ProjectileLauncher>();
                Set(launcher, "faction", Faction.Enemy);
                Set(launcher, "prewarm", 4);

                var contact = go.AddComponent<ContactDamageDealer>();
                Set(contact, "faction", Faction.Enemy);

                var enemy = go.AddComponent<EnemyBase>();
                Set(enemy, "targets", AssetDatabase.LoadAssetAtPath<Core.Targeting.TargetRegistrySO>(DataRun + "/TargetRegistry.asset"));
                Set(enemy, "body", sr);
                Set(enemy, "bodyCollider", col);
                Set(enemy, "launcher", launcher);
                Set(enemy, "contactDamage", contact);
                Set(enemy, "enemyDiedChannel", AssetDatabase.LoadAssetAtPath<VoidEventChannelSO>(DataEvents + "/EnemyDied.asset"));

                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }

            // Spawn table
            var table = GetOrCreate<SpawnTableSO>(DataEnemies, "SpawnTable_Floor01");
            table.Entries = new List<SpawnEntry>
            {
                new SpawnEntry { Enemy = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Chaser.asset"), Weight = 4f },
                new SpawnEntry { Enemy = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Shooter.asset"), Weight = 2f },
                new SpawnEntry { Enemy = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Charger.asset"), Weight = 1.5f }
            };
            table.MaxAlive = 6;
            EditorUtility.SetDirty(table);
        }

        private static void Define(string asset, string id, string sprite, Color tint, float scale, float radius,
                                   float hp, float speed, float accel, float resist, float contact, float knock,
                                   EnemyBehaviourSO behaviour, Projectile projectile, ProjectileDataSO projectileData)
        {
            var d = GetOrCreate<EnemyDefinitionSO>(DataEnemies, asset);
            d.Id = id;
            d.Sprite = LoadSprite(sprite);
            d.Tint = tint;
            d.Scale = scale;
            d.ColliderRadius = radius;
            d.MaxHealth = hp;
            d.MoveSpeed = speed;
            d.Acceleration = accel;
            d.KnockbackResistance = resist;
            d.ContactDamage = contact;
            d.ContactKnockback = knock;
            d.Behaviour = behaviour;
            d.ProjectilePrefab = projectile;
            d.ProjectileData = projectileData;
            EditorUtility.SetDirty(d);
        }

        private static Projectile CreateProjectilePrefab(string path, string name, Color tint, float scale)
        {
            var go = new GameObject(name);
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/Sprites/tear_projectile.png");
                sr.color = tint;
                sr.sortingOrder = 20;
                go.transform.localScale = Vector3.one * scale;

                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;

                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.15f;

                go.AddComponent<Projectile>();
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Projectile>();
        }

        private static GameObject CreateDeathVfxPrefab()
        {
            string path = PrefabsVfx + "/EnemyDeathBurst.prefab";
            var go = new GameObject("EnemyDeathBurst");
            try
            {
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.duration = 0.4f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.9f), new Color(0.8f, 0.1f, 0.15f));
                main.gravityModifier = 0f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.playOnAwake = true;
                main.stopAction = ParticleSystemStopAction.Destroy;

                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.15f;

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);
                renderer.sortingOrder = 30;

                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // =============================================================== hub data

        private static readonly (string asset, int floor, string label, string name, bool preRun, string repair, Color tint, Color fog, string door)[] FloorTable =
        {
            ("Floor_5", 5, "5", "The Elevator Chamber", false, "repair_button_floor5", new Color(1f, 0.2f, 0.15f), new Color(0.2f, 0.02f, 0.02f), "Assets/Sprites/door_demon_gate.png"),
            ("Floor_4", 4, "4", "Floor 4", false, "repair_button_floor4", new Color(0.9f, 0.55f, 0.2f), new Color(0.2f, 0.1f, 0.03f), "Assets/Sprites/door_frame.png"),
            ("Floor_3", 3, "3", "Floor 3", false, "repair_button_floor3", new Color(0.4f, 0.9f, 0.5f), new Color(0.03f, 0.15f, 0.06f), "Assets/Sprites/door_frame.png"),
            ("Floor_2", 2, "2", "Floor 2", false, "repair_button_floor2", new Color(0.7f, 0.4f, 0.95f), new Color(0.1f, 0.04f, 0.18f), "Assets/Sprites/door_frame.png"),
            ("Floor_1", 1, "1", "Floor 1", false, "", new Color(0.35f, 0.65f, 1f), new Color(0.04f, 0.08f, 0.2f), "Assets/Sprites/door_frame.png"),
            ("Floor_M1", -1, "-1", "Practice Range", true, "", new Color(0.85f, 0.85f, 0.7f), new Color(0.12f, 0.12f, 0.1f), "Assets/Sprites/door_frame.png"),
            ("Floor_M2", -2, "-2", "Tutorial", true, "", new Color(0.6f, 0.9f, 0.9f), new Color(0.05f, 0.12f, 0.12f), "Assets/Sprites/door_frame.png"),
        };

        private static void CreateHubAssets()
        {
            foreach (var f in FloorTable)
            {
                var so = GetOrCreate<ElevatorFloorSO>(DataHub + "/Floors", f.asset);
                so.FloorNumber = f.floor;
                so.Label = f.label;
                so.DisplayName = f.name;
                so.PreRunOnly = f.preRun;
                so.RequiredRepairItemId = f.repair;
                so.MirrorTint = f.tint;
                so.MirrorFog = f.fog;
                so.MirrorDoorFrame = LoadSprite(f.door);
                EditorUtility.SetDirty(so);
            }
        }

        // =============================================================== bootstrap

        private static string BuildBootstrapScene()
        {
            string path = ScenesDir + "/Bootstrap.unity";
            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, path);
            Assets a = CreateAssets();

            // Fader canvas
            var canvasGo = new GameObject("ScreenFader", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            canvasGo.AddComponent<CanvasGroup>();
            var overlayGo = new GameObject("Overlay", typeof(RectTransform));
            overlayGo.transform.SetParent(canvasGo.transform, false);
            var overlay = overlayGo.AddComponent<Image>();
            overlay.color = Color.black;
            overlay.raycastTarget = false;
            Stretch(overlay.rectTransform, 0f);
            var fader = canvasGo.AddComponent<ScreenFader>();
            Set(fader, "overlay", overlay);

            var flow = new GameObject("GameFlowController").AddComponent<GameFlowController>();
            Set(flow, "config", a.GameFlowConfig);
            Set(flow, "saveService", a.SaveService);
            Set(flow, "runState", a.RunState);
            Set(flow, "fader", fader);
            Set(flow, "hubRequested", GetOrCreate<VoidEventChannelSO>(DataEvents, "HubRequested"));
            Set(flow, "startRunRequested", a.StartRunRequested);
            Set(flow, "enterFloorRequested", a.EnterFloorRequested);
            Set(flow, "miniBossDefeated", a.MiniBossDefeated);
            Set(flow, "reachedElevator", a.ReachedElevator);
            Set(flow, "finalBossDefeated", a.FinalBossDefeated);
            Set(flow, "playerDied", a.PlayerDied);
            Set(flow, "gameStateChanged", a.GameStateChanged);

            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // =============================================================== hub scene

        // Perspective cabin: a 3D box projected with a pinhole camera onto the 2D plane.
        private const float Focal = 9.5f;          // outer (near) half-width on screen
        private const float NearZ = 1f;
        private const float FarZ = 9.5f / 3.6f;    // front wall half-width 3.6
        private const float BoxHalfHeight = 0.6917f;
        private const float ScreenOffsetY = 0.4f;

        // Side walls hinge outward from the front wall's edges. Interior angle between front
        // and side wall: 90 = a plain box, 180 = flat with the front wall.
        private const float SideWallAngle = 140f;
        // Floor and ceiling run toward the viewer until this depth (off-screen at the bottom/top).
        private const float FloorNearZ = 0.75f;

        private static float SideWallPhi => (SideWallAngle - 90f) * Mathf.Deg2Rad;
        // Physical wall length chosen so the side-wall art keeps its own aspect ratio.
        private static float SideWallLength => 488f / 336f * 2f * BoxHalfHeight;
        private static float FloorExtent => (FarZ - FloorNearZ) / Mathf.Cos(SideWallPhi);

        /// <summary>Point on a side wall, d = distance from the front-wall corner toward the viewer.</summary>
        private static Vector3 SideWallPoint(bool left, float d, float y)
        {
            float x = 1f + Mathf.Sin(SideWallPhi) * d;
            return new Vector3(left ? -x : x, y, FarZ - Mathf.Cos(SideWallPhi) * d);
        }

        /// <summary>Left wall point from the art's normalized coords (u: 0 = near edge, v: 0 = top).</summary>
        private static Vector3 LeftWallArtPoint(float u, float v) =>
            SideWallPoint(true, (1f - u) * SideWallLength, Mathf.Lerp(BoxHalfHeight, -BoxHalfHeight, v));

        private static Vector2 ProjectToScreen(Vector3 p) =>
            new Vector2(Focal * p.x / p.z, Focal * p.y / p.z + ScreenOffsetY);

        private static string BuildHubScene()
        {
            string path = ScenesDir + "/ElevatorHub.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Assets a = CreateAssets();

            Transform systems = new GameObject("--- Systems").transform;
            Transform cabin = new GameObject("--- Cabin").transform;
            new GameObject("--- Cameras");

            AddGlobalLight(systems);

            // Camera (outside the cabin so the cabin shake reads on screen)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            camGo.transform.SetParent(GameObject.Find("--- Cameras").transform, true);

            BuildCabinWalls(cabin);
            MirrorPortal mirror = BuildMirror(cabin);
            ElevatorPanel panel = BuildPanel(cabin, a);
            BuildHubCharacters(cabin);

            var shaker = cabin.gameObject.AddComponent<CabinShaker>();
            Set(shaker, "cabin", cabin);

            var raycaster = new GameObject("WorldPointerRaycaster").AddComponent<WorldPointerRaycaster>();
            raycaster.transform.SetParent(systems, false);
            Set(raycaster, "input", a.InputReader);
            Set(raycaster, "pointerCamera", cam);

            var controller = new GameObject("ElevatorHubController").AddComponent<ElevatorHubController>();
            controller.transform.SetParent(systems, false);
            Set(controller, "panel", panel);
            Set(controller, "mirror", mirror);
            Set(controller, "shaker", shaker);
            Set(controller, "hubCamera", cam);
            Set(controller, "enterFloorRequested", a.EnterFloorRequested);
            AudioSetup.SetCue(controller, "dingSound", SoundId.ElevatorDing);
            AudioSetup.SetCue(controller, "rumbleSound", SoundId.ElevatorRumble);
            AudioSetup.AddSceneAmbience(systems, SoundId.AmbIndustrialDrone);

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        private static void BuildCabinWalls(Transform cabin)
        {
            // Opaque pixel bounds of each face inside its 1920x1080 canvas (measured from the art).
            var wall = new RectInt(716, 372, 488, 336);
            var front = wall;
            var left = wall;
            var right = wall;
            var floor = wall;
            var ceiling = new RectInt(686, 372, 548, 336);

            float h = BoxHalfHeight;
            float wallLen = SideWallLength;
            float ext = FloorExtent;
            CreateFace(cabin, "Wall_Front", "Assets/Assets/ön.png", front, -95,
                (s, t) => new Vector3(Mathf.Lerp(-1f, 1f, s), Mathf.Lerp(-h, h, t), FarZ));
            // Art: left wall image runs near -> far, right wall image runs far -> near.
            CreateFace(cabin, "Wall_Left", "Assets/Assets/sol.png", left, -100,
                (s, t) => SideWallPoint(true, (1f - s) * wallLen, Mathf.Lerp(-h, h, t)));
            CreateFace(cabin, "Wall_Right", "Assets/Assets/sag.png", right, -100,
                (s, t) => SideWallPoint(false, s * wallLen, Mathf.Lerp(-h, h, t)));
            // Floor / ceiling: trapezoids between the opened walls, extended toward the viewer.
            CreateFace(cabin, "Floor", "Assets/Assets/taban.png", floor, -101,
                (s, t) =>
                {
                    float d = (1f - t) * ext;
                    return Vector3.Lerp(SideWallPoint(true, d, -h), SideWallPoint(false, d, -h), s);
                });
            CreateFace(cabin, "Ceiling", "Assets/Assets/tavan.png", ceiling, -101,
                (s, t) =>
                {
                    float d = t * ext;
                    return Vector3.Lerp(SideWallPoint(true, d, h), SideWallPoint(false, d, h), s);
                });
        }

        private static void CreateFace(Transform parent, string name, string texturePath, RectInt px, int order,
                                       Func<float, float, Vector3> surface)
        {
            const int n = 24;
            const float inset = 2f;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) Debug.LogWarning($"[Elevator] Missing face texture {texturePath}");

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var tris = new List<int>();
            for (int j = 0; j <= n; j++)
            {
                for (int i = 0; i <= n; i++)
                {
                    float s = i / (float)n, t = j / (float)n;
                    verts.Add(ProjectToScreen(surface(s, t)));

                    float x = Mathf.Lerp(px.xMin + inset, px.xMax - inset, s);
                    float y = Mathf.Lerp(px.yMax - inset, px.yMin + inset, t); // texture rows are top-down
                    uvs.Add(new Vector2(x / 1920f, 1f - y / 1080f));
                    colors.Add(Color.white);
                }
            }
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            string meshPath = $"{Generated}/Mesh_{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            mesh.Clear();
            mesh.name = "Mesh_" + name;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GetUnlitMaterial("Mat_" + name, tex);
            mr.sortingOrder = order;
        }

        private static MirrorPortal BuildMirror(Transform cabin)
        {
            // Glass area of the front wall, measured from the art (normalized inside the face).
            const float wallHalfW = 3.6f, wallHalfH = 2.49f;
            float wallTop = ScreenOffsetY + wallHalfH;
            float xMin = -wallHalfW + 0.13f * wallHalfW * 2f, xMax = -wallHalfW + 0.873f * wallHalfW * 2f;
            float yTop = wallTop - 0.11f * wallHalfH * 2f, yBottom = wallTop - 0.564f * wallHalfH * 2f;
            var center = new Vector2((xMin + xMax) * 0.5f, (yTop + yBottom) * 0.5f);
            var size = new Vector2(xMax - xMin, yTop - yBottom);

            Sprite white = GetWhiteSprite();
            var root = new GameObject("Mirror");
            root.transform.SetParent(cabin, false);
            root.transform.position = center;

            var maskGo = new GameObject("GlassMask");
            maskGo.transform.SetParent(root.transform, false);
            maskGo.transform.localScale = new Vector3(size.x, size.y, 1f);
            maskGo.AddComponent<SpriteMask>().sprite = white;

            var reflection = new GameObject("Reflection");
            reflection.transform.SetParent(root.transform, false);
            reflection.AddComponent<MirrorWobble>();

            SpriteRenderer fog = MaskedQuad(reflection.transform, "Fog", white, new Vector2(size.x * 1.1f, size.y * 1.2f), Vector2.zero, -90, Color.black);
            SpriteRenderer tint = MaskedQuad(reflection.transform, "Tint", white, new Vector2(size.x * 1.1f, size.y * 1.2f), Vector2.zero, -89, Color.white);

            const float doorH = 1.6f, doorW = 1.0f;
            var doorCenter = new Vector2(0f, -size.y * 0.5f + doorH * 0.5f + 0.12f);
            SpriteRenderer light = MaskedQuad(reflection.transform, "DoorwayLight", white, new Vector2(doorW, doorH), doorCenter, -88, Color.white);
            SpriteRenderer doorL = MaskedQuad(reflection.transform, "DoorLeft", white, new Vector2(doorW * 0.5f, doorH), doorCenter + new Vector2(-doorW * 0.25f, 0f), -87, new Color(0.07f, 0.05f, 0.05f));
            SpriteRenderer doorR = MaskedQuad(reflection.transform, "DoorRight", white, new Vector2(doorW * 0.5f, doorH), doorCenter + new Vector2(doorW * 0.25f, 0f), -87, new Color(0.09f, 0.06f, 0.06f));

            var frameGo = new GameObject("DoorFrame");
            frameGo.transform.SetParent(reflection.transform, false);
            frameGo.transform.localPosition = doorCenter;
            var frame = frameGo.AddComponent<SpriteRenderer>();
            frame.sprite = LoadSprite("Assets/Sprites/door_frame.png");
            frame.sortingOrder = -86;
            frame.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            FitSprite(frame, doorW * 1.45f, doorH * 1.2f);

            var focus = new GameObject("FocusPoint");
            focus.transform.SetParent(root.transform, false);
            focus.transform.localPosition = doorCenter;

            var portal = root.AddComponent<MirrorPortal>();
            Set(portal, "fog", fog);
            Set(portal, "tint", tint);
            Set(portal, "doorFrame", frame);
            Set(portal, "doorLeft", doorL.transform);
            Set(portal, "doorRight", doorR.transform);
            Set(portal, "doorwayLight", light);
            Set(portal, "focusPoint", focus.transform);
            Set(portal, "doorOpenDistance", doorW * 0.5f);
            return portal;
        }

        private static SpriteRenderer MaskedQuad(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 localPos, int order, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            return sr;
        }

        private static ElevatorPanel BuildPanel(Transform cabin, Assets a)
        {
            // Layout space: panel.png plate (bbox 390x1414 px, centered) at 8.6 units tall.
            // That space is then mapped onto the panel drawn on the left wall (sol.png px
            // 1003..1063 x 404..666) with an affine fit of the wall's perspective, so the
            // interactive panel sits exactly on the art at the same angle.
            const float panelHeight = 8.6f;
            float scale = panelHeight / 14.14f;
            float panelWidth = 3.9f * scale;

            var panelGo = new GameObject("ElevatorPanel");
            panelGo.transform.SetParent(cabin, false);
            Transform face = MapOntoLeftWall(panelGo.transform, panelWidth, panelHeight,
                (1003f - 716f) / 488f, (1063f - 716f) / 488f, (404f - 372f) / 336f, (666f - 372f) / 336f);

            Sprite plateSprite = LoadSprite("Assets/Assets/panel.png");
            var plate = new GameObject("Plate");
            plate.transform.SetParent(face, false);
            plate.transform.localScale = Vector3.one * scale;
            var plateSr = plate.AddComponent<SpriteRenderer>();
            plateSr.sprite = plateSprite;
            plateSr.sortingOrder = 0;

            // Hover: plate surface collider + silhouette outline behind the plate.
            var surfaceGo = new GameObject("Surface") { layer = LayerMask.NameToLayer(InteractableLayer) };
            surfaceGo.transform.SetParent(face, false);
            var surfaceCol = surfaceGo.AddComponent<PolygonCollider2D>();
            surfaceCol.points = new[]
            {
                new Vector2(-panelWidth * 0.5f, -panelHeight * 0.5f), new Vector2(panelWidth * 0.5f, -panelHeight * 0.5f),
                new Vector2(panelWidth * 0.5f, panelHeight * 0.5f), new Vector2(-panelWidth * 0.5f, panelHeight * 0.5f)
            };
            var surface = surfaceGo.AddComponent<ElevatorPanelSurface>();
            const float outlineWidth = 0.16f;
            SpriteRenderer plateOutline = CreateOutlineRenderer(face, "Plate_Outline", plateSprite, -1);
            plateOutline.transform.localScale = new Vector3(scale * (1f + 2f * outlineWidth / panelWidth),
                                                            scale * (1f + 2f * outlineWidth / panelHeight), 1f);
            var panelOutline = surfaceGo.AddComponent<WorldHoverOutline>();
            SetOutlines(panelOutline, plateOutline);

            Vector2 PanelPoint(float u, float vTop) =>
                new Vector2((u - 0.5f) * panelWidth, (0.5f - vTop) * panelHeight);

            Sprite installed = LoadSubSprite(ButtonSheet, ButtonInstalled);
            Sprite missing = LoadSubSprite(ButtonSheet, ButtonMissing);
            Sprite bell = LoadSubSprite(ButtonSheet, ButtonBell);

            float[] cols = { 0.323f, 0.672f };
            float[] rows = { 0.434f, 0.502f, 0.573f, 0.644f };
            string[] slotFloors = { "Floor_5", "Floor_4", "Floor_3", "Floor_2", "Floor_1", "Floor_M1", "Floor_M2", null };

            var buttons = new List<ElevatorButton>();
            for (int i = 0; i < slotFloors.Length; i++)
            {
                Vector2 local = PanelPoint(cols[i % 2], rows[i / 2]);
                if (slotFloors[i] == null)
                {
                    // Decorative alarm bell in the last hole.
                    var bellGo = new GameObject("Bell");
                    bellGo.transform.SetParent(face, false);
                    bellGo.transform.localPosition = local;
                    bellGo.transform.localScale = Vector3.one * 0.097f;
                    var bsr = bellGo.AddComponent<SpriteRenderer>();
                    bsr.sprite = bell;
                    bsr.sortingOrder = 5;
                    continue;
                }

                var floorSo = Load<ElevatorFloorSO>($"{DataHub}/Floors/{slotFloors[i]}.asset");
                buttons.Add(CreateFloorButton(face, floorSo, local, installed, missing));
            }

            // Floor display in the panel's top screen.
            var displayGo = new GameObject("FloorDisplay");
            displayGo.transform.SetParent(face, false);
            displayGo.transform.localPosition = PanelPoint(0.5f, 0.14f);
            var display = displayGo.AddComponent<TextMeshPro>();
            display.text = "--";
            display.fontSize = 6f;
            display.fontStyle = FontStyles.Bold;
            display.alignment = TextAlignmentOptions.Center;
            display.color = new Color(1f, 0.55f, 0.15f);
            display.rectTransform.sizeDelta = new Vector2(1.6f, 0.8f);
            display.sortingOrder = 6;

            var panel = panelGo.AddComponent<ElevatorPanel>();
            Set(panel, "runState", a.RunState);
            Set(panel, "display", display);
            Set(panel, "surface", surface);
            Set(panel, "outline", panelOutline);
            var so = new SerializedObject(panel);
            SerializedProperty list = so.FindProperty("buttons");
            list.arraySize = buttons.Count;
            for (int i = 0; i < buttons.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static ElevatorButton CreateFloorButton(Transform parent, ElevatorFloorSO floor, Vector2 local,
                                                        Sprite installed, Sprite missing)
        {
            var go = new GameObject($"Button_{floor.Label}") { layer = LayerMask.NameToLayer(InteractableLayer) };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            // Polygon (not circle) so the collider follows the wall's skew.
            var poly = go.AddComponent<PolygonCollider2D>();
            var ring = new Vector2[12];
            for (int i = 0; i < ring.Length; i++)
            {
                float a = i * Mathf.PI * 2f / ring.Length;
                ring[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.22f;
            }
            poly.points = ring;

            var socketGo = new GameObject("Socket");
            socketGo.transform.SetParent(go.transform, false);
            socketGo.transform.localScale = Vector3.one * 0.097f;
            var socket = socketGo.AddComponent<SpriteRenderer>();
            socket.sprite = installed;
            socket.sortingOrder = 5;

            SpriteRenderer socketOutline = CreateOutlineRenderer(socketGo.transform, "Outline", installed, 4);
            socketOutline.transform.localScale = Vector3.one * 1.22f;
            var outline = go.AddComponent<WorldHoverOutline>();
            SetOutlines(outline, socketOutline);

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = floor.Label;
            label.fontSize = 2.4f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(0.5f, 0.35f);
            label.sortingOrder = 6;

            var button = go.AddComponent<ElevatorButton>();
            Set(button, "floor", floor);
            Set(button, "socket", socket);
            Set(button, "installedSprite", installed);
            Set(button, "missingSprite", missing);
            Set(button, "label", label);
            Set(button, "outline", outline);
            AudioSetup.SetCue(button, "hoverSound", SoundId.UiHover);
            AudioSetup.SetCue(button, "pressSound", SoundId.UiClick);
            AudioSetup.SetCue(button, "deniedSound", SoundId.MiniGameSpark);
            return button;
        }

        // =============================================================== floor 01 (L layout)

        private const float RoomW = 18f;
        private const float RoomH = 10f;
        private const float WallT = 0.6f;
        private const float DoorGap = 2.4f;
        private const string PrefabsItems = Root + "/Prefabs/Items";

        private enum Side { North, South, East, West }

        private sealed class FloorAssets
        {
            public Assets A;
            public Projectile Tear;
            public EnemyBase EnemyPrefab;
            public ItemPickup2D PickupPrefab;
            public RoomEnteredChannelSO RoomEntered;
            public HealthChangedChannelSO BossHealth;
            public Material WireMaterial;
        }

        private static void CreateFloor01Assets()
        {
            EnsureFolder(PrefabsItems);
            GetOrCreate<RoomEnteredChannelSO>(DataEvents, "RoomEntered");
            GetOrCreate<HealthChangedChannelSO>(DataEvents, "BossHealthChanged");

            // Generic item pickup prefab (item assigned at runtime by loot droppers).
            string pickupPath = PrefabsItems + "/ItemPickup.prefab";
            var go = new GameObject("ItemPickup");
            try
            {
                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(go.transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, -0.38f, 0f);
                shadowGo.transform.localScale = new Vector3(0.7f, 0.22f, 1f);
                var shadow = shadowGo.AddComponent<SpriteRenderer>();
                shadow.sprite = GetCircleSprite();
                shadow.color = new Color(0f, 0f, 0f, 0.35f);
                shadow.sortingOrder = 6;

                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(go.transform, false);
                var icon = iconGo.AddComponent<SpriteRenderer>();
                icon.sortingOrder = 8;

                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.45f;

                var pickup = go.AddComponent<ItemPickup2D>();
                Set(pickup, "iconRenderer", icon);
                Set(pickup, "shadow", shadow);
                PrefabUtility.SaveAsPrefabAsset(go, pickupPath);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }

            // Skill reward pool
            var pool = GetOrCreate<SkillPoolSO>(DataSkills, "SkillPool");
            pool.Skills = new List<SkillData>
            {
                Load<SkillData>(DataSkills + "/Skill_MirrorDash.asset"),
                Load<SkillData>(DataSkills + "/Skill_EMP.asset"),
                Load<SkillData>(DataSkills + "/Skill_SteelCable.asset")
            };
            EditorUtility.SetDirty(pool);

            // Per-room spawn tables
            var chaser = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Chaser.asset");
            var shooter = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Shooter.asset");
            var charger = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Charger.asset");
            DefineTable("SpawnTable_F1_Room1", 4, new Vector2(1.6f, 2.6f), (chaser, 1f));
            DefineTable("SpawnTable_F1_Room2", 4, new Vector2(1.8f, 2.8f), (shooter, 2f), (chaser, 1f));
            DefineTable("SpawnTable_F1_Room3", 4, new Vector2(1.8f, 2.8f), (chaser, 2f), (charger, 1f));

            // Mini-boss
            var bossBehaviour = GetOrCreate<MiniBossBehaviourSO>(DataEnemies, "Behaviour_MiniBoss");
            bossBehaviour.CameraShake = Load<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");
            EditorUtility.SetDirty(bossBehaviour);
            Define("Enemy_MiniBoss_F1", "miniboss_f1", "Assets/Sprites/enemy_crying_mask.png", new Color(1f, 0.55f, 0.55f), 2.6f, 0.42f,
                   hp: 600f, speed: 2.2f, accel: 20f, resist: 0.9f, contact: 20f, knock: 12f, bossBehaviour,
                   Load<GameObject>(PrefabsDir + "/EnemyShot.prefab").GetComponent<Projectile>(),
                   Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset"));
        }

        private static void DefineTable(string name, int maxAlive, Vector2 interval, params (EnemyDefinitionSO def, float weight)[] entries)
        {
            var table = GetOrCreate<SpawnTableSO>(DataEnemies, name);
            table.Entries = new List<SpawnEntry>();
            foreach (var e in entries) table.Entries.Add(new SpawnEntry { Enemy = e.def, Weight = e.weight });
            table.MaxAlive = maxAlive;
            table.IntervalRange = interval;
            table.InitialDelay = 0.8f;
            EditorUtility.SetDirty(table);
        }

        private static string BuildFloor01Scene()
        {
            string path = ScenesDir + "/Floor_01.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            var f = new FloorAssets
            {
                A = CreateAssets(),
                Tear = Load<GameObject>(PrefabsDir + "/Tear.prefab").GetComponent<Projectile>(),
                EnemyPrefab = Load<GameObject>(PrefabsEnemies + "/Enemy.prefab").GetComponent<EnemyBase>(),
                PickupPrefab = Load<GameObject>(PrefabsItems + "/ItemPickup.prefab").GetComponent<ItemPickup2D>(),
                RoomEntered = Load<RoomEnteredChannelSO>(DataEvents + "/RoomEntered.asset"),
                BossHealth = Load<HealthChangedChannelSO>(DataEvents + "/BossHealthChanged.asset"),
                WireMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture)
            };

            Transform systems = new GameObject("--- Systems").transform;
            Transform rooms = new GameObject("--- Rooms").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;
            AddGlobalLight(systems);
            AudioSetup.AddSceneAmbience(systems, SoundId.None);

            // Room centers (L layout): Hub → R1 (N) → R2 (N, corner) → R3 (E) → R4 (E, boss)
            var hubC = new Vector2(0f, 0f);
            var r1C = new Vector2(0f, RoomH);
            var r2C = new Vector2(0f, RoomH * 2f);
            var r3C = new Vector2(RoomW, RoomH * 2f);
            var r4C = new Vector2(RoomW * 2f, RoomH * 2f);

            Transform doorsRoot = new GameObject("Doors").transform;
            doorsRoot.SetParent(rooms, false);
            RoomDoor dHub1 = CreateDoor(doorsRoot, "Door_Hub_R1", hubC + new Vector2(0f, RoomH / 2f), horizontal: true);
            RoomDoor d12 = CreateDoor(doorsRoot, "Door_R1_R2", r1C + new Vector2(0f, RoomH / 2f), horizontal: true);
            RoomDoor d23 = CreateDoor(doorsRoot, "Door_R2_R3", r2C + new Vector2(RoomW / 2f, 0f), horizontal: false);
            RoomDoor d34 = CreateDoor(doorsRoot, "Door_R3_R4", r3C + new Vector2(RoomW / 2f, 0f), horizontal: false);

            // --- Elevator hub (lobby)
            RoomController hub = CreateRoom(rooms, "ElevatorHub", hubC, RoomType.Hub, f, new[] { Side.North });
            BuildElevatorCabin(hub.transform, hubC + new Vector2(0f, -1.8f));
            AddRoomLabel(hub.transform, "ELEVATOR HUB", hubC + new Vector2(0f, 3.6f));

            // --- Room 1: wires
            RoomController r1 = CreateRoom(rooms, "Room1", r1C, RoomType.Combat, f, new[] { Side.South, Side.North });
            WorldMiniGameBase wires = BuildWireConsole(r1.transform, r1C + new Vector2(0f, 1.2f), f);
            ContinuousSpawner s1 = CreateRoomSpawner(r1.transform, r1C, "SpawnTable_F1_Room1", f);
            WireRoom(r1, RoomType.Combat, new[] { dHub1, d12 }, s1, wires, null, f);

            // --- Room 2: valve (corner)
            RoomController r2 = CreateRoom(rooms, "Room2_Corner", r2C, RoomType.Combat, f, new[] { Side.South, Side.East });
            WorldMiniGameBase valve = BuildValveConsole(r2.transform, r2C + new Vector2(-3f, 1.5f), f);
            ContinuousSpawner s2 = CreateRoomSpawner(r2.transform, r2C, "SpawnTable_F1_Room2", f);
            WireRoom(r2, RoomType.Combat, new[] { d12, d23 }, s2, valve, null, f);

            // --- Room 3: memory + sparking wires
            RoomController r3 = CreateRoom(rooms, "Room3_Industrial", r3C, RoomType.Combat, f, new[] { Side.West, Side.East });
            WorldMiniGameBase memory = BuildMemoryConsole(r3.transform, r3C + new Vector2(0f, 2.2f), f);
            ContinuousSpawner s3 = CreateRoomSpawner(r3.transform, r3C, "SpawnTable_F1_Room3", f);
            CreateHazardStrip(r3.transform, r3C + new Vector2(-4.5f, -1.5f), new Vector2(1.2f, 5f));
            CreateHazardStrip(r3.transform, r3C + new Vector2(4.5f, -1.5f), new Vector2(1.2f, 5f));
            CreateHazardStrip(r3.transform, r3C + new Vector2(0f, -3.2f), new Vector2(5f, 1.2f));
            WireRoom(r3, RoomType.Combat, new[] { d23, d34 }, s3, memory, null, f);

            // --- Room 4: mini-boss
            RoomController r4 = CreateRoom(rooms, "Room4_MiniBoss", r4C, RoomType.MiniBoss, f, new[] { Side.West });
            AddRoomLabel(r4.transform, "MINI-BOSS", r4C + new Vector2(0f, 4f));
            var bossGo = (GameObject)PrefabUtility.InstantiatePrefab(f.EnemyPrefab.gameObject, scene);
            bossGo.name = "MiniBoss_F1";
            bossGo.transform.SetParent(r4.transform, false);
            bossGo.transform.position = r4C + new Vector2(3f, 0f);
            var bossEnemy = bossGo.GetComponent<EnemyBase>();
            Set(bossEnemy, "definition", Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_MiniBoss_F1.asset"));
            Set(bossGo.GetComponent<Health>(), "healthChangedChannel", f.BossHealth);
            bossGo.SetActive(false);
            WireRoom(r4, RoomType.MiniBoss, new[] { d34 }, null, null, bossEnemy, f);

            // --- Player, camera, HUD
            GameObject player = BuildPlayer(actors, f.A, f.Tear);
            player.transform.position = hubC + new Vector2(0f, -2.4f);

            BuildCamera(cameras, f.A, player.transform);
            Transform rig = cameras.GetChild(0);
            Object.DestroyImmediate(rig.GetComponent<CameraFollow2D>());
            rig.position = new Vector3(hubC.x, hubC.y, -10f);
            rig.GetComponentInChildren<Camera>().orthographicSize = 5.6f;
            var roomCam = rig.gameObject.AddComponent<CameraRoomController>();
            Set(roomCam, "roomEntered", f.RoomEntered);

            BuildHud(ui, f.A);
            BuildBossBar(ui, f.BossHealth);
            BuildSkillRewardModal(ui, f.A);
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

        // ---------------- rooms

        private static RoomController CreateRoom(Transform parent, string id, Vector2 center, RoomType type, FloorAssets f, Side[] doorSides)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);
            root.transform.position = center;

            var floor = new GameObject("Floor");
            floor.transform.SetParent(root.transform, false);
            var floorSr = floor.AddComponent<SpriteRenderer>();
            floorSr.sprite = LoadSprite("Assets/Sprites/isaac_dungeon_floor.png");
            floorSr.sortingOrder = -100;
            if (type == RoomType.MiniBoss) floorSr.color = new Color(1f, 0.8f, 0.8f);
            FitSprite(floorSr, RoomW, RoomH);

            int obstacles = LayerMask.NameToLayer(ObstaclesLayer);
            Sprite wallSprite = LoadSprite("Assets/Sprites/dungeon_wall.png");
            var sides = new HashSet<Side>(doorSides);
            BuildWallSide(root.transform, center, Side.North, sides.Contains(Side.North), obstacles, wallSprite);
            BuildWallSide(root.transform, center, Side.South, sides.Contains(Side.South), obstacles, wallSprite);
            BuildWallSide(root.transform, center, Side.East, sides.Contains(Side.East), obstacles, wallSprite);
            BuildWallSide(root.transform, center, Side.West, sides.Contains(Side.West), obstacles, wallSprite);

            var area = root.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(RoomW, RoomH);

            var room = root.AddComponent<RoomController>();
            Set(room, "roomId", id);
            Set(room, "type", type);
            Set(room, "roomEnteredChannel", f.RoomEntered);
            return room;
        }

        private static void WireRoom(RoomController room, RoomType type, RoomDoor[] doors, ContinuousSpawner spawner,
                                     WorldMiniGameBase miniGame, EnemyBase boss, FloorAssets f)
        {
            var so = new SerializedObject(room);
            SerializedProperty list = so.FindProperty("doors");
            list.arraySize = doors.Length;
            for (int i = 0; i < doors.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = doors[i];
            so.FindProperty("spawner").objectReferenceValue = spawner;
            so.FindProperty("miniGame").objectReferenceValue = miniGame;
            so.FindProperty("boss").objectReferenceValue = boss;
            if (type == RoomType.MiniBoss) so.FindProperty("miniBossDefeatedChannel").objectReferenceValue = f.A.MiniBossDefeated;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildWallSide(Transform parent, Vector2 center, Side side, bool hasDoor, int layer, Sprite sprite)
        {
            bool horizontal = side == Side.North || side == Side.South;
            float length = horizontal ? RoomW : RoomH;
            Vector2 mid = center + side switch
            {
                Side.North => new Vector2(0f, RoomH / 2f - WallT / 2f),
                Side.South => new Vector2(0f, -RoomH / 2f + WallT / 2f),
                Side.East => new Vector2(RoomW / 2f - WallT / 2f, 0f),
                _ => new Vector2(-RoomW / 2f + WallT / 2f, 0f)
            };
            Vector2 axis = horizontal ? Vector2.right : Vector2.up;

            if (!hasDoor)
            {
                CreateWall(parent, $"Wall_{side}", mid, horizontal ? new Vector2(length, WallT) : new Vector2(WallT, length), layer, sprite);
                return;
            }

            float segment = (length - DoorGap) / 2f;
            Vector2 offset = axis * (DoorGap / 2f + segment / 2f);
            Vector2 size = horizontal ? new Vector2(segment, WallT) : new Vector2(WallT, segment);
            CreateWall(parent, $"Wall_{side}_A", mid - offset, size, layer, sprite);
            CreateWall(parent, $"Wall_{side}_B", mid + offset, size, layer, sprite);
        }

        private static RoomDoor CreateDoor(Transform parent, string name, Vector2 position, bool horizontal)
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(ObstaclesLayer) };
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            Vector2 size = horizontal ? new Vector2(DoorGap, WallT * 2f) : new Vector2(WallT * 2f, DoorGap);
            var blocker = go.AddComponent<BoxCollider2D>();
            blocker.size = size;

            var bars = new GameObject("Bars");
            bars.transform.SetParent(go.transform, false);
            bars.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = bars.AddComponent<SpriteRenderer>();
            sr.sprite = GetWhiteSprite();
            sr.color = new Color(0.55f, 0.12f, 0.1f, 0.95f);
            sr.sortingOrder = -40;

            var door = go.AddComponent<RoomDoor>();
            Set(door, "blocker", blocker);
            Set(door, "bars", bars.transform);
            Set(door, "barsRenderer", sr);
            AudioSetup.SetCue(door, "moveSound", SoundId.GrateDoor);
            return door;
        }

        private static void AddRoomLabel(Transform parent, string text, Vector2 position)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.8f, 0.45f, 0.6f);
            tmp.rectTransform.sizeDelta = new Vector2(10f, 1.2f);
            tmp.sortingOrder = -60;
        }

        private static void BuildElevatorCabin(Transform parent, Vector2 center)
        {
            const float w = 4f, h = 3f, t = 0.35f;
            var root = new GameObject("ElevatorCabin");
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            int obstacles = LayerMask.NameToLayer(ObstaclesLayer);
            Sprite white = GetWhiteSprite();

            var floorGo = new GameObject("CabinFloor");
            floorGo.transform.SetParent(root.transform, false);
            floorGo.transform.localScale = new Vector3(w, h, 1f);
            var floorSr = floorGo.AddComponent<SpriteRenderer>();
            floorSr.sprite = white;
            floorSr.color = new Color(0.25f, 0.2f, 0.16f);
            floorSr.sortingOrder = -90;

            void Wall(string name, Vector2 local, Vector2 size)
            {
                var wall = new GameObject(name) { layer = obstacles };
                wall.transform.SetParent(root.transform, false);
                wall.transform.localPosition = local;
                wall.transform.localScale = new Vector3(size.x, size.y, 1f);
                var sr = wall.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = new Color(0.45f, 0.38f, 0.3f);
                sr.sortingOrder = -50;
                wall.AddComponent<BoxCollider2D>();
            }
            Wall("CabinWall_L", new Vector2(-w / 2f, 0f), new Vector2(t, h));
            Wall("CabinWall_R", new Vector2(w / 2f, 0f), new Vector2(t, h));
            Wall("CabinWall_B", new Vector2(0f, -h / 2f), new Vector2(w + t, t));
            Wall("CabinWall_TL", new Vector2(-w / 2f + 0.3f, h / 2f), new Vector2(0.6f + t, t));
            Wall("CabinWall_TR", new Vector2(w / 2f - 0.3f, h / 2f), new Vector2(0.6f + t, t));

            Transform Leaf(string name, float x)
            {
                var leaf = new GameObject(name);
                leaf.transform.SetParent(root.transform, false);
                leaf.transform.localPosition = new Vector2(x, h / 2f);
                leaf.transform.localScale = new Vector3(1.4f, t * 0.8f, 1f);
                var sr = leaf.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = new Color(0.7f, 0.72f, 0.75f);
                sr.sortingOrder = -45;
                return leaf.transform;
            }
            Transform left = Leaf("DoorLeft", -0.7f);
            Transform right = Leaf("DoorRight", 0.7f);

            var blockerGo = new GameObject("DoorBlocker") { layer = obstacles };
            blockerGo.transform.SetParent(root.transform, false);
            blockerGo.transform.localPosition = new Vector2(0f, h / 2f);
            var blocker = blockerGo.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(2.8f, t);

            var doors = root.AddComponent<ElevatorCabinDoors>();
            Set(doors, "leftDoor", left);
            Set(doors, "rightDoor", right);
            Set(doors, "doorBlocker", blocker);
            Set(doors, "openDistance", 1.1f);
            AudioSetup.SetCue(doors, "dingSound", SoundId.ElevatorDing);
            AudioSetup.SetCue(doors, "doorSound", SoundId.GrateDoor);
        }

        private static ContinuousSpawner CreateRoomSpawner(Transform room, Vector2 center, string table, FloorAssets f)
        {
            var go = new GameObject("Spawner");
            go.transform.SetParent(room, false);
            Vector2[] spots =
            {
                new Vector2(-6.5f, 3f), new Vector2(6.5f, 3f), new Vector2(-6.5f, -3f), new Vector2(6.5f, -3f),
                new Vector2(-3.5f, -3.4f), new Vector2(3.5f, 3.4f)
            };
            var points = new List<Transform>();
            for (int i = 0; i < spots.Length; i++)
            {
                var p = new GameObject($"SpawnPoint_{i}").transform;
                p.SetParent(go.transform, false);
                p.position = center + spots[i];
                points.Add(p);
            }
            var spawner = go.AddComponent<ContinuousSpawner>();
            Set(spawner, "table", Load<SpawnTableSO>($"{DataEnemies}/{table}.asset"));
            Set(spawner, "enemyPrefab", f.EnemyPrefab);
            Set(spawner, "targets", f.A.TargetRegistry);
            Set(spawner, "telegraphSprite", GetCircleSprite());
            Set(spawner, "autoStart", false);
            Set(spawner, "minDistanceFromTarget", 3.5f);
            var so = new SerializedObject(spawner);
            SerializedProperty arr = so.FindProperty("spawnPoints");
            arr.arraySize = points.Count;
            for (int i = 0; i < points.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return spawner;
        }

        private static void CreateHazardStrip(Transform room, Vector2 position, Vector2 size)
        {
            var go = new GameObject("SparkingWires");
            go.transform.SetParent(room, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetWhiteSprite();
            sr.sortingOrder = -80;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            var hazard = go.AddComponent<PeriodicHazard>();
            Set(hazard, "visual", sr);
        }

        // ---------------- consoles

        private static GameObject BuildConsoleShell(Transform room, string name, Vector2 position, Vector2 size, string title,
                                                    out SpriteRenderer statusLight)
        {
            int interactable = LayerMask.NameToLayer(InteractableLayer);
            Sprite white = GetWhiteSprite();

            var root = new GameObject(name) { layer = interactable };
            root.transform.SetParent(room, false);
            root.transform.position = position;

            var border = new GameObject("Border");
            border.transform.SetParent(root.transform, false);
            border.transform.localScale = new Vector3(size.x + 0.2f, size.y + 0.2f, 1f);
            var borderSr = border.AddComponent<SpriteRenderer>();
            borderSr.sprite = white;
            borderSr.color = new Color(0.55f, 0.45f, 0.3f);
            borderSr.sortingOrder = 1;

            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(size.x, size.y, 1f);
            var bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = white;
            bodySr.color = new Color(0.12f, 0.12f, 0.14f);
            bodySr.sortingOrder = 2;

            // Solid (blocks walking) and on the Interactable layer (blocks mouse fire).
            var col = root.AddComponent<BoxCollider2D>();
            col.size = size + new Vector2(0.2f, 0.2f);

            var lightGo = new GameObject("StatusLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector2(size.x / 2f - 0.2f, size.y / 2f - 0.2f);
            lightGo.transform.localScale = Vector3.one * 0.22f;
            statusLight = lightGo.AddComponent<SpriteRenderer>();
            statusLight.sprite = GetCircleSprite();
            statusLight.sortingOrder = 4;

            var label = new GameObject("Title");
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector2(0f, size.y / 2f + 0.35f);
            var tmp = label.AddComponent<TextMeshPro>();
            tmp.text = title;
            tmp.fontSize = 3f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.8f, 0.45f);
            tmp.rectTransform.sizeDelta = new Vector2(4f, 0.6f);
            tmp.sortingOrder = 5;
            return root;
        }

        private static MiniGamePart CreatePart(Transform parent, int index, Vector2 local, Vector2 size, Sprite sprite, Color color, string name)
        {
            var go = new GameObject(name) { layer = LayerMask.NameToLayer(InteractableLayer) };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 6;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;
            var part = go.AddComponent<MiniGamePart>();
            Set(part, "index", index);
            Set(part, "visual", sr);
            return part;
        }

        private static void FinishConsole(GameObject root, WorldMiniGameBase game, string id, SpriteRenderer statusLight,
                                          MiniGamePart[] parts, FloorAssets f)
        {
            Set(game, "id", id);
            Set(game, "consoleRoot", root.transform);
            Set(game, "statusLight", statusLight);
            AudioSetup.SetCue(game, "clickSound", SoundId.MiniGameClick);
            AudioSetup.SetCue(game, "mistakeSound", SoundId.MiniGameSpark);
            AudioSetup.SetCue(game, "completeSound", SoundId.MiniGameComplete);
            var so = new SerializedObject(game);
            SerializedProperty arr = so.FindProperty("parts");
            arr.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var loot = root.AddComponent<ConsoleLootDropper>();
            Set(loot, "itemPool", f.A.ItemDatabase);
            Set(loot, "pickupPrefab", f.PickupPrefab);
        }

        private static WorldMiniGameBase BuildWireConsole(Transform room, Vector2 position, FloorAssets f)
        {
            GameObject root = BuildConsoleShell(room, "Console_Wires", position, new Vector2(3.2f, 2.2f), "WIRES", out SpriteRenderer light);
            var game = root.AddComponent<WireMatchMiniGame>();
            Sprite circle = GetCircleSprite();
            var parts = new MiniGamePart[6];
            float[] ys = { 0.6f, 0f, -0.6f };
            for (int i = 0; i < 3; i++)
            {
                parts[i] = CreatePart(root.transform, i, new Vector2(-1.1f, ys[i]), Vector2.one * 0.42f, circle, Color.white, $"Terminal_{i}");
                parts[3 + i] = CreatePart(root.transform, 3 + i, new Vector2(1.1f, ys[i]), Vector2.one * 0.42f, circle, Color.gray, $"Socket_{i}");
            }
            Set(game, "input", f.A.InputReader);
            Set(game, "wireMaterial", f.WireMaterial);
            FinishConsole(root, game, "wire_match", light, parts, f);
            return game;
        }

        private static WorldMiniGameBase BuildValveConsole(Transform room, Vector2 position, FloorAssets f)
        {
            GameObject root = BuildConsoleShell(room, "Console_Valve", position, new Vector2(3.2f, 2.4f), "PRESSURE VALVE", out SpriteRenderer light);
            var game = root.AddComponent<PressureValveMiniGame>();
            Sprite white = GetWhiteSprite();
            Sprite circle = GetCircleSprite();

            var gauge = new GameObject("Gauge");
            gauge.transform.SetParent(root.transform, false);
            gauge.transform.localPosition = new Vector2(0f, 0.45f);

            SpriteRenderer Quad(string name, Transform parent, Vector2 local, Vector2 size, Color c, int order)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = local;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = c;
                sr.sortingOrder = order;
                return sr;
            }
            Quad("Track", gauge.transform, Vector2.zero, new Vector2(2.5f, 0.3f), new Color(0.05f, 0.05f, 0.05f), 4);
            SpriteRenderer zone = Quad("Zone", gauge.transform, Vector2.zero, new Vector2(0.6f, 0.3f), new Color(0.3f, 1f, 0.4f, 0.85f), 5);
            SpriteRenderer needle = Quad("Needle", gauge.transform, Vector2.zero, new Vector2(0.07f, 0.5f), Color.white, 7);

            var pips = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                pips[i] = Quad($"Pip_{i}", root.transform, new Vector2(-0.4f + i * 0.4f, 0.95f), Vector2.one * 0.18f, Color.gray, 6);
                pips[i].sprite = circle;
            }

            MiniGamePart valve = CreatePart(root.transform, 0, new Vector2(0f, -0.5f), Vector2.one * 0.8f, circle, new Color(0.85f, 0.25f, 0.2f), "ValveWheel");

            Set(game, "needle", needle.transform);
            Set(game, "zone", zone);
            Set(game, "barHalfWidth", 1.2f);
            var so = new SerializedObject(game);
            SerializedProperty arr = so.FindProperty("progressPips");
            arr.arraySize = 3;
            for (int i = 0; i < 3; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = pips[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            FinishConsole(root, game, "pressure_valve", light, new[] { valve }, f);
            return game;
        }

        private static WorldMiniGameBase BuildMemoryConsole(Transform room, Vector2 position, FloorAssets f)
        {
            GameObject root = BuildConsoleShell(room, "Console_Memory", position, new Vector2(2.6f, 2.4f), "MEMORY RELAY", out SpriteRenderer light);
            var game = root.AddComponent<MemorySequenceMiniGame>();
            Sprite white = GetWhiteSprite();
            Vector2[] pos = { new Vector2(-0.55f, 0.5f), new Vector2(0.55f, 0.5f), new Vector2(-0.55f, -0.6f), new Vector2(0.55f, -0.6f) };
            var parts = new MiniGamePart[4];
            for (int i = 0; i < 4; i++) parts[i] = CreatePart(root.transform, i, pos[i], Vector2.one * 0.85f, white, Color.gray, $"Relay_{i}");
            FinishConsole(root, game, "memory_relay", light, parts, f);
            return game;
        }

        // ---------------- UI

        private static void BuildBossBar(Transform ui, HealthChangedChannelSO bossHealth)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var canvasGo = new GameObject("BossBar_Canvas");
            canvasGo.transform.SetParent(ui, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var bar = new GameObject("BossBar", typeof(RectTransform));
            bar.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)bar.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -56f);
            rt.sizeDelta = new Vector2(820f, 30f);
            bar.AddComponent<CanvasGroup>();

            Image bg = CreateImage(bar.transform, "Background", uiSprite, new Color(0.05f, 0.03f, 0.03f, 0.92f), false);
            Stretch(bg.rectTransform, 0f);
            Image chip = CreateImage(bar.transform, "Chip", uiSprite, new Color(1f, 0.9f, 0.75f), true);
            Stretch(chip.rectTransform, 4f);
            Image fill = CreateImage(bar.transform, "Fill", uiSprite, new Color(0.6f, 0.05f, 0.1f), true);
            Stretch(fill.rectTransform, 4f);

            var nameGo = new GameObject("Name", typeof(RectTransform));
            nameGo.transform.SetParent(bar.transform, false);
            var nameRt = (RectTransform)nameGo.transform;
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0.5f, 0f);
            nameRt.anchoredPosition = new Vector2(0f, 4f);
            nameRt.sizeDelta = new Vector2(0f, 34f);
            var name = nameGo.AddComponent<TextMeshProUGUI>();
            name.fontSize = 26f;
            name.fontStyle = FontStyles.Bold;
            name.alignment = TextAlignmentOptions.Center;
            name.color = new Color(1f, 0.8f, 0.45f);
            name.raycastTarget = false;

            var hud = bar.AddComponent<BossHealthBarHUD>();
            Set(hud, "channel", bossHealth);
            Set(hud, "fill", fill);
            Set(hud, "chip", chip);
            Set(hud, "nameLabel", name);
        }

        private static void BuildSkillRewardModal(Transform ui, Assets a)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var amber = new Color(1f, 0.8f, 0.45f);

            var canvasGo = new GameObject("SkillReward_Canvas");
            canvasGo.transform.SetParent(ui, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var modalGo = new GameObject("SkillRewardModal", typeof(RectTransform));
            modalGo.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)modalGo.transform, 0f);
            modalGo.AddComponent<CanvasGroup>();
            Image dim = modalGo.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.78f);

            TextMeshProUGUI title = CreateUiText(modalGo.transform, "Title", "THE ELEVATOR OFFERS A NEW SKILL", 44f, amber);
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1400f, 70f));
            TextMeshProUGUI subtitle = CreateUiText(modalGo.transform, "Subtitle", "Choose one. Each skill uses its own key slot.", 26f, new Color(0.85f, 0.82f, 0.78f));
            Anchor(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1400f, 40f));

            var cardsRoot = new GameObject("Cards", typeof(RectTransform));
            cardsRoot.transform.SetParent(modalGo.transform, false);
            Anchor((RectTransform)cardsRoot.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(3 * 360f + 2 * 40f, 470f));
            var row = cardsRoot.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 40f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var cards = new SkillCardView[3];
            for (int i = 0; i < 3; i++) cards[i] = CreateSkillCard(cardsRoot.transform, i, uiSprite, amber);

            Button skip = CreateUiButton(modalGo.transform, "SkipButton", "Keep current skills", uiSprite, new Color(0.25f, 0.22f, 0.2f));
            Anchor((RectTransform)skip.transform, new Vector2(0.5f, 0f), new Vector2(0f, 228f), new Vector2(380f, 64f));

            // Replace confirmation
            var confirm = new GameObject("ConfirmPanel", typeof(RectTransform));
            confirm.transform.SetParent(modalGo.transform, false);
            Stretch((RectTransform)confirm.transform, 0f);
            var confirmDim = confirm.AddComponent<Image>();
            confirmDim.color = new Color(0f, 0f, 0f, 0.6f);
            var box = new GameObject("Box", typeof(RectTransform));
            box.transform.SetParent(confirm.transform, false);
            Anchor((RectTransform)box.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 300f));
            var boxImg = box.AddComponent<Image>();
            boxImg.sprite = uiSprite;
            boxImg.type = Image.Type.Sliced;
            boxImg.color = new Color(0.1f, 0.08f, 0.07f, 0.98f);
            TextMeshProUGUI confirmText = CreateUiText(box.transform, "Text", "Replace X with Y?", 34f, Color.white);
            Anchor(confirmText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(820f, 140f));
            Button yes = CreateUiButton(box.transform, "ConfirmButton", "Replace", uiSprite, new Color(0.55f, 0.15f, 0.1f));
            Anchor((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(-150f, 50f), new Vector2(260f, 64f));
            Button back = CreateUiButton(box.transform, "BackButton", "Back", uiSprite, new Color(0.25f, 0.22f, 0.2f));
            Anchor((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(150f, 50f), new Vector2(260f, 64f));
            confirm.SetActive(false);

            var modal = modalGo.AddComponent<SkillRewardModal>();
            Set(modal, "openTrigger", a.MiniBossDefeated);
            Set(modal, "pool", Load<SkillPoolSO>(DataSkills + "/SkillPool.asset"));
            Set(modal, "loadout", a.SkillLoadout);
            Set(modal, "input", a.InputReader);
            Set(modal, "skipButton", skip);
            Set(modal, "confirmPanel", confirm);
            Set(modal, "confirmText", confirmText);
            Set(modal, "confirmButton", yes);
            Set(modal, "backButton", back);
            var so = new SerializedObject(modal);
            SerializedProperty arr = so.FindProperty("cards");
            arr.arraySize = 3;
            for (int i = 0; i < 3; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SkillCardView CreateSkillCard(Transform parent, int index, Sprite uiSprite, Color amber)
        {
            var go = new GameObject($"Card_{index}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(360f, 470f);

            var frame = go.AddComponent<Image>();
            frame.sprite = uiSprite;
            frame.type = Image.Type.Sliced;
            frame.color = amber;
            var button = go.AddComponent<Button>();
            button.targetGraphic = frame;

            var inner = new GameObject("Inner", typeof(RectTransform));
            inner.transform.SetParent(go.transform, false);
            Stretch((RectTransform)inner.transform, 5f);
            var innerImg = inner.AddComponent<Image>();
            innerImg.sprite = uiSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = new Color(0.1f, 0.08f, 0.07f, 0.98f);
            innerImg.raycastTarget = false;

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(go.transform, false);
            var icon = iconGo.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Anchor(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(150f, 150f));

            TextMeshProUGUI nameLabel = CreateUiText(go.transform, "Name", "Skill", 32f, Color.white);
            Anchor(nameLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(330f, 44f));
            TextMeshProUGUI slot = CreateUiText(go.transform, "Slot", "[Q]", 26f, amber);
            Anchor(slot.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(330f, 36f));
            TextMeshProUGUI desc = CreateUiText(go.transform, "Description", "", 21f, new Color(0.85f, 0.82f, 0.78f));
            Anchor(desc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -275f), new Vector2(310f, 120f));
            desc.alignment = TextAlignmentOptions.Top;
            TextMeshProUGUI replace = CreateUiText(go.transform, "Replace", "", 22f, Color.white);
            Anchor(replace.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(330f, 36f));

            var view = go.AddComponent<SkillCardView>();
            Set(view, "button", button);
            Set(view, "frame", frame);
            Set(view, "icon", icon);
            Set(view, "nameLabel", nameLabel);
            Set(view, "slotLabel", slot);
            Set(view, "description", desc);
            Set(view, "replaceLabel", replace);
            return view;
        }

        private static TextMeshProUGUI CreateUiText(Transform parent, string name, string text, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.richText = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateUiButton(Transform parent, string name, string label, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = img;
            TextMeshProUGUI text = CreateUiText(go.transform, "Label", label, 26f, Color.white);
            Stretch(text.rectTransform, 0f);
            return button;
        }

        private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void BuildEventSystem(Transform parent)
        {
            var go = new GameObject("EventSystem");
            go.transform.SetParent(parent, false);
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        private static void CreateRock(Transform parent, Vector2 position)
        {
            var rock = new GameObject("Rock") { layer = LayerMask.NameToLayer(ObstaclesLayer) };
            rock.transform.SetParent(parent, false);
            rock.transform.position = position;
            var sr = rock.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/Sprites/dungeon_rock.png");
            sr.sortingOrder = -10;
            FitSprite(sr, 1.1f, 1.1f);
            var col = rock.AddComponent<BoxCollider2D>();
            Vector3 s = rock.transform.localScale;
            col.size = new Vector2(1f / s.x, 1f / s.y);
        }

        // =============================================================== items & skills

        private const string IconsDir = Root + "/Art/Icons";

        private static void ImportIcons()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { IconsDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite && importer.spritePixelsPerUnit == 64f) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        private static void CreateItemAssets()
        {
            ItemData cloak = DefineItem("Item_MagicCloak", "magic_cloak", "Magic Cloak", "Item_MagicCloak",
                "Light as smoke. Faster and deadlier, but your recovery window after a hit is slightly shorter.",
                new StatModifier(StatType.MoveSpeed, ModifierType.Percentage, 20f),
                new StatModifier(StatType.AttackDamage, ModifierType.Percentage, 10f),
                new StatModifier(StatType.DefenseInvulnerability, ModifierType.Percentage, -5f));
            ItemData battery = DefineItem("Item_OverchargedBattery", "overcharged_battery", "Overcharged Battery", "Item_OverchargedBattery",
                "Your tears crackle. Fires much faster, hits slightly softer. (Room lightning on mini-game clear: coming with the mini-game milestone.)",
                new StatModifier(StatType.AttackRate, ModifierType.Percentage, 30f),
                new StatModifier(StatType.AttackDamage, ModifierType.Percentage, -10f));
            ItemData watch = DefineItem("Item_BrokenWatch", "broken_watch", "Broken Watch", "Item_BrokenWatch",
                "Time hesitates around you. Longer recovery after hits, heavier steps. (Low-health time slow: coming with the enemy time-scale milestone.)",
                new StatModifier(StatType.DefenseInvulnerability, ModifierType.Percentage, 25f),
                new StatModifier(StatType.MoveSpeed, ModifierType.Percentage, -10f));

            var db = Load<ItemDatabaseSO>(DataItems + "/ItemDatabase.asset");
            db.Items = new List<ItemData> { cloak, battery, watch };
            EditorUtility.SetDirty(db);
        }

        private static ItemData DefineItem(string asset, string id, string displayName, string icon, string description,
                                           params StatModifier[] modifiers)
        {
            var item = GetOrCreate<ItemData>(DataItems, asset);
            item.Id = id;
            item.ItemName = displayName;
            item.Icon = LoadSprite($"{IconsDir}/{icon}.png");
            item.Description = description;
            item.Modifiers = modifiers;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static void CreateSkillAssets()
        {
            int enemies = LayerMask.GetMask(EnemyLayer);
            int obstacles = LayerMask.GetMask(ObstaclesLayer);
            var shake = Load<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");

            var dash = GetOrCreate<MirrorDashSkill>(DataSkills, "Skill_MirrorDash");
            dash.SkillName = "Mirror Dash";
            dash.Icon = LoadSprite(IconsDir + "/Skill_MirrorDash.png");
            dash.Description = "Dash in your move direction. A mirror decoy stays behind and draws enemy aggro for 2s.";
            dash.Slot = SkillSlot.Mobility;
            dash.Cooldown = 2.5f;
            dash.TargetRegistry = Load<Core.Targeting.TargetRegistrySO>(DataRun + "/TargetRegistry.asset");
            EditorUtility.SetDirty(dash);

            var emp = GetOrCreate<EmpStunSkill>(DataSkills, "Skill_EMP");
            emp.SkillName = "EMP Blast";
            emp.Icon = LoadSprite(IconsDir + "/Skill_EMP.png");
            emp.Description = "Stuns every enemy within 3m for 2.5s.";
            emp.Slot = SkillSlot.Control;
            emp.Cooldown = 6f;
            emp.TargetMask = enemies;
            emp.RingSprite = GetRingSprite();
            emp.CameraShake = shake;
            EditorUtility.SetDirty(emp);

            var cable = GetOrCreate<SteelCableSkill>(DataSkills, "Skill_SteelCable");
            cable.SkillName = "Steel Cable";
            cable.Icon = LoadSprite(IconsDir + "/Skill_SteelCable.png");
            cable.Description = "Hooks the first enemy in your facing direction and yanks it. Slamming it into a wall deals bonus damage.";
            cable.Slot = SkillSlot.Utility;
            cable.Cooldown = 4f;
            cable.HitMask = enemies | obstacles;
            cable.WallMask = obstacles;
            cable.LineMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);
            EditorUtility.SetDirty(cable);

            Define("Enemy_PracticeDummy", "practice_dummy", "Assets/Sprites/enemy_chaser.png", new Color(0.6f, 0.75f, 0.9f), 1.1f, 0.38f,
                   hp: 300f, speed: 1f, accel: 10f, resist: 0f, contact: 10f, knock: 6f,
                   Load<ChaserBehaviourSO>(DataEnemies + "/Behaviour_Chaser.asset"), null, null);
        }

        // =============================================================== practice room (-1)

        private static string BuildPracticeScene()
        {
            string path = ScenesDir + "/Floor_M1_Practice.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Assets a = CreateAssets();
            var tearPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Tear.prefab").GetComponent<Projectile>();
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsEnemies + "/Enemy.prefab");

            Transform systems = new GameObject("--- Systems").transform;
            Transform environment = new GameObject("--- Environment").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform pickups = new GameObject("--- Pickups").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;
            AudioSetup.AddSceneAmbience(systems, SoundId.None);

            BuildArena(environment, 10f, 6f);
            AddGlobalLight(environment);
            CreateRock(environment, new Vector2(-6f, 3.5f));
            CreateRock(environment, new Vector2(6.5f, 3f));
            CreateRock(environment, new Vector2(5.5f, -3.5f));

            var sign = new GameObject("Sign");
            sign.transform.SetParent(environment, false);
            sign.transform.position = new Vector2(0f, 5.2f);
            var signText = sign.AddComponent<TextMeshPro>();
            signText.text = "PRACTICE RANGE  -1";
            signText.fontSize = 6f;
            signText.alignment = TextAlignmentOptions.Center;
            signText.color = new Color(1f, 0.8f, 0.45f, 0.8f);
            signText.rectTransform.sizeDelta = new Vector2(10f, 1.2f);
            signText.sortingOrder = -5;

            SkillData[] skills =
            {
                Load<SkillData>(DataSkills + "/Skill_MirrorDash.asset"),
                Load<SkillData>(DataSkills + "/Skill_EMP.asset"),
                Load<SkillData>(DataSkills + "/Skill_SteelCable.asset")
            };
            GameObject player = BuildPlayer(actors, a, tearPrefab, skills);
            player.transform.position = new Vector2(0f, -0.5f);
            BuildCamera(cameras, a, player.transform);
            BuildHud(ui, a);

            var numbers = new GameObject("DamageNumberSpawner").AddComponent<DamageNumberSpawner>();
            numbers.transform.SetParent(systems, false);
            Set(numbers, "channel", a.DamageNumbers);

            // Items on the floor
            CreateItemPickup(pickups, Load<ItemData>(DataItems + "/Item_MagicCloak.asset"), new Vector2(-3f, -3.5f));
            CreateItemPickup(pickups, Load<ItemData>(DataItems + "/Item_OverchargedBattery.asset"), new Vector2(0f, -3.5f));
            CreateItemPickup(pickups, Load<ItemData>(DataItems + "/Item_BrokenWatch.asset"), new Vector2(3f, -3.5f));
            CreatePickup<HealthPickup>(pickups, "Pickup_Heal", new Vector2(7.5f, -1.5f), new Color(0.5f, 1f, 0.5f));

            // Slow practice dummies to test EMP / cable / decoy aggro.
            var dummy = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_PracticeDummy.asset");
            foreach (Vector2 pos in new[] { new Vector2(-7f, 1f), new Vector2(7f, 0.5f), new Vector2(0f, 4f) })
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, scene);
                go.transform.SetParent(actors, false);
                go.transform.position = pos;
                Set(go.GetComponent<EnemyBase>(), "definition", dummy);
            }

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        private static void CreateItemPickup(Transform parent, ItemData item, Vector2 position)
        {
            var go = new GameObject($"ItemPickup_{item.Id}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(go.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            shadowGo.transform.localScale = new Vector3(0.7f, 0.22f, 1f);
            var shadow = shadowGo.AddComponent<SpriteRenderer>();
            shadow.sprite = GetCircleSprite();
            shadow.color = new Color(0f, 0f, 0f, 0.35f);
            shadow.sortingOrder = 6;

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var icon = iconGo.AddComponent<SpriteRenderer>();
            icon.sprite = item.Icon;
            icon.sortingOrder = 8;
            if (item.Icon != null) FitSprite(icon, 0.8f, 0.8f);

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            var pickup = go.AddComponent<ItemPickup2D>();
            Set(pickup, "item", item);
            Set(pickup, "iconRenderer", icon);
            Set(pickup, "shadow", shadow);
        }

        private static Sprite GetRingSprite() => GetGeneratedSprite("Ring", 128, (x, y) =>
        {
            float dx = x - 63.5f, dy = y - 63.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return d <= 63f && d >= 55f;
        });

        // =============================================================== main menu

        private static readonly Color Rust = HexColor("#1A1412");
        private static readonly Color Amber = HexColor("#D97724");
        private static readonly Color Turquoise = HexColor("#40E0D0");
        private static readonly Color WarningRed = HexColor("#E63946");

        private static Color HexColor(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        private static string BuildMainMenuScene()
        {
            string path = ScenesDir + "/MainMenu.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Assets a = CreateAssets();
            Sprite white = GetWhiteSprite();
            Sprite circle = GetCircleSprite();

            Transform systems = new GameObject("--- Systems").transform;
            Transform world = new GameObject("--- World").transform;
            Transform ui = new GameObject("--- UI").transform;

            // Camera + dim global light (so the cage lamp and mirror read as light sources)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();

            var globalGo = new GameObject("Global Light 2D");
            globalGo.transform.SetParent(systems, false);
            var global = globalGo.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            global.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
            global.intensity = 0.55f;
            global.color = new Color(0.9f, 0.85f, 0.8f);

            SpriteRenderer Quad(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int order, Sprite sprite = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite != null ? sprite : white;
                sr.color = color;
                sr.sortingOrder = order;
                return sr;
            }

            // ---------------- background wall (static)
            var shaft = new Vector2(3.7f, -0.35f);
            var opening = new Vector2(4.4f, 7.4f);

            Transform wall = new GameObject("Background_Wall").transform;
            wall.SetParent(world, false);
            Quad("Wall", wall, Vector2.zero, new Vector2(20f, 12f), Rust, -100);
            var rng = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                float x = (float)(rng.NextDouble() * 9.5 - 0.5);
                float y = (float)(rng.NextDouble() * 10 - 5);
                if (Mathf.Abs(x - shaft.x) < 2.7f && Mathf.Abs(y - shaft.y) < 4.3f) continue;
                float shade = 0.06f + (float)rng.NextDouble() * 0.05f;
                Quad($"Brick_{i}", wall, new Vector2(x, y), new Vector2(0.9f, 0.4f), new Color(shade * 1.5f, shade, shade * 0.8f), -99);
            }
            for (int i = 0; i < 4; i++)
            {
                var cable = Quad($"Cable_{i}", wall, new Vector2(2f + i * 0.9f, 4.6f - i * 0.12f), new Vector2(6f, 0.05f), new Color(0.05f, 0.04f, 0.04f), -98);
                cable.transform.localRotation = Quaternion.Euler(0f, 0f, -4f + i * 3f);
            }

            // ---------------- shaft back (static, behind the cabin)
            Quad("Shaft_Back", world, shaft, opening, new Color(0.03f, 0.025f, 0.02f), -95);
            for (int i = 0; i < 2; i++) Quad($"Shaft_Cable_{i}", world, shaft + new Vector2(-0.6f + i * 1.2f, 0f), new Vector2(0.05f, opening.y), new Color(0.12f, 0.1f, 0.08f), -94);

            // Mask: cabin and doors are only visible inside the opening.
            var maskGo = new GameObject("Shaft_Mask");
            maskGo.transform.SetParent(world, false);
            maskGo.transform.localPosition = shaft;
            maskGo.transform.localScale = new Vector3(opening.x, opening.y, 1f);
            maskGo.AddComponent<SpriteMask>().sprite = white;

            // ---------------- cabin group (moves on CONTINUE)
            var cabin = new GameObject("Elevator_Cabin_Root").transform;
            cabin.SetParent(world, false);
            cabin.localPosition = shaft;
            var cabinParts = new List<SpriteRenderer>();
            SpriteRenderer CabinQuad(string name, Transform parent, Vector2 pos, Vector2 size, Color c, int order, Sprite sprite = null)
            {
                SpriteRenderer sr = Quad(name, parent, pos, size, c, order, sprite);
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                cabinParts.Add(sr);
                return sr;
            }
            CabinQuad("Back_Wall", cabin, Vector2.zero, new Vector2(4.3f, 7.3f), new Color(0.17f, 0.12f, 0.09f), -90);
            CabinQuad("Side_Shade_L", cabin, new Vector2(-1.9f, 0f), new Vector2(0.5f, 7.3f), new Color(0.1f, 0.07f, 0.05f), -89);
            CabinQuad("Side_Shade_R", cabin, new Vector2(1.9f, 0f), new Vector2(0.5f, 7.3f), new Color(0.1f, 0.07f, 0.05f), -89);
            CabinQuad("Floor", cabin, new Vector2(0f, -3.35f), new Vector2(4.3f, 0.6f), new Color(0.23f, 0.16f, 0.11f), -88);
            CabinQuad("Handrail", cabin, new Vector2(0f, -0.4f), new Vector2(3.6f, 0.08f), new Color(0.35f, 0.3f, 0.26f), -87);

            // Mirror (turquoise, cracked) + its light
            var mirror = new GameObject("Mirror_Glow");
            mirror.transform.SetParent(cabin, false);
            mirror.transform.localPosition = new Vector2(-0.95f, 1.0f);
            CabinQuad("Mirror_Frame", mirror.transform, Vector2.zero, new Vector2(1.3f, 1.7f), new Color(0.42f, 0.34f, 0.22f), -86);
            SpriteRenderer mirrorGlass = CabinQuad("Mirror_Glass", mirror.transform, Vector2.zero, new Vector2(1.1f, 1.5f), Turquoise, -85);
            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer crack = CabinQuad($"Crack_{i}", mirror.transform, new Vector2(-0.1f + i * 0.12f, 0.1f - i * 0.15f), new Vector2(0.03f, 0.7f - i * 0.15f), new Color(0.05f, 0.2f, 0.2f), -84);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, 25f - i * 30f);
            }
            var mirrorLightGo = new GameObject("Mirror_Light");
            mirrorLightGo.transform.SetParent(mirror.transform, false);
            var mirrorLight = mirrorLightGo.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            mirrorLight.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            mirrorLight.color = Turquoise;
            mirrorLight.intensity = 1.6f;
            mirrorLight.pointLightOuterRadius = 2.4f;
            mirrorLight.pointLightInnerRadius = 0.2f;
            var mirrorMl = mirror.AddComponent<MenuLight>();
            Set(mirrorMl, "glowSprite", mirrorGlass);
            Set(mirrorMl, "light2D", mirrorLight);
            Set(mirrorMl, "idleFlickerAmount", 0.12f);

            // Cage light (amber) + its light
            var cage = new GameObject("Cage_Light");
            cage.transform.SetParent(cabin, false);
            cage.transform.localPosition = new Vector2(0.2f, 2.9f);
            CabinQuad("Cord", cage.transform, new Vector2(0f, 0.45f), new Vector2(0.04f, 0.6f), new Color(0.1f, 0.08f, 0.06f), -84);
            SpriteRenderer bulb = CabinQuad("Bulb", cage.transform, Vector2.zero, new Vector2(0.38f, 0.48f), Amber * 1.3f, -83, circle);
            for (int i = 0; i < 3; i++) CabinQuad($"Cage_Bar_{i}", cage.transform, new Vector2(-0.14f + i * 0.14f, 0f), new Vector2(0.03f, 0.5f), new Color(0.2f, 0.15f, 0.1f), -82);
            var cageLightGo = new GameObject("Cage_Light_2D");
            cageLightGo.transform.SetParent(cage.transform, false);
            var cageLight = cageLightGo.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            cageLight.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            cageLight.color = Amber;
            cageLight.intensity = 1.8f;
            cageLight.pointLightOuterRadius = 5f;
            cageLight.pointLightInnerRadius = 0.3f;
            var cageMl = cage.AddComponent<MenuLight>();
            Set(cageMl, "glowSprite", bulb);
            Set(cageMl, "light2D", cageLight);

            // Small floor panel next to the operator (camera zoom target with the mirror)
            CabinQuad("Floor_Panel", cabin, new Vector2(-1.75f, 0.35f), new Vector2(0.3f, 0.7f), new Color(0.3f, 0.25f, 0.2f), -86);
            var zoom = new GameObject("Zoom_Target");
            zoom.transform.SetParent(cabin, false);
            zoom.transform.localPosition = new Vector2(-1.2f, 0.75f);

            // Operator silhouette + lever
            var op = new GameObject("Operator_Root");
            op.transform.SetParent(cabin, false);
            op.transform.localPosition = new Vector2(0.95f, -0.6f);
            var opColor = new Color(0.07f, 0.055f, 0.05f);
            CabinQuad("Legs", op.transform, new Vector2(0f, -1.8f), new Vector2(0.75f, 1.6f), opColor, -80);
            CabinQuad("Torso", op.transform, new Vector2(0f, -0.2f), new Vector2(1.05f, 1.9f), opColor * 1.3f, -80);
            CabinQuad("Head", op.transform, new Vector2(0f, 1.05f), new Vector2(0.55f, 0.65f), opColor * 1.6f, -79, circle);
            CabinQuad("Cap", op.transform, new Vector2(0f, 1.35f), new Vector2(0.75f, 0.22f), opColor, -78);
            CabinQuad("Cap_Brim", op.transform, new Vector2(-0.12f, 1.24f), new Vector2(0.55f, 0.07f), opColor * 0.7f, -78);
            SpriteRenderer arm = CabinQuad("Arm", op.transform, new Vector2(-0.55f, -0.35f), new Vector2(0.22f, 1.1f), opColor * 1.2f, -79);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);

            var leverPivot = new GameObject("Operator_Arm_Lever");
            leverPivot.transform.SetParent(op.transform, false);
            leverPivot.transform.localPosition = new Vector2(-0.95f, -2.45f);
            CabinQuad("Lever_Base", op.transform, new Vector2(-0.95f, -2.55f), new Vector2(0.35f, 0.2f), new Color(0.3f, 0.25f, 0.2f), -79);
            CabinQuad("Lever_Stick", leverPivot.transform, new Vector2(0f, 0.75f), new Vector2(0.08f, 1.5f), new Color(0.45f, 0.42f, 0.4f), -78);
            CabinQuad("Lever_Knob", leverPivot.transform, new Vector2(0f, 1.5f), new Vector2(0.2f, 0.2f), new Color(0.6f, 0.15f, 0.12f), -77, circle);

            // ---------------- grate doors (in front of the cabin, masked to the opening)
            Transform Door(string name, float x)
            {
                var root = new GameObject(name).transform;
                root.SetParent(world, false);
                root.localPosition = new Vector2(x, shaft.y);
                var metal = new Color(0.27f, 0.2f, 0.15f);
                for (int i = 0; i < 6; i++)
                {
                    SpriteRenderer bar = Quad($"Bar_{i}", root, new Vector2(-0.95f + i * 0.38f, 0f), new Vector2(0.07f, opening.y), metal, -60);
                    bar.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                }
                foreach (float y in new[] { -3.5f, 0f, 3.5f })
                {
                    SpriteRenderer rail = Quad($"Rail_{y}", root, new Vector2(0f, y), new Vector2(2.2f, 0.12f), metal * 1.2f, -59);
                    rail.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                }
                for (int i = 0; i < 5; i++)
                {
                    SpriteRenderer diag = Quad($"Diag_{i}", root, new Vector2(-0.76f + i * 0.38f, 1.75f), new Vector2(0.04f, 3.5f), metal * 0.8f, -61);
                    diag.transform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 12f : -12f);
                    diag.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                }
                return root;
            }
            Transform leftDoor = Door("Left_Grate_Door", shaft.x - opening.x / 4f);
            Transform rightDoor = Door("Right_Grate_Door", shaft.x + opening.x / 4f);

            // ---------------- outer frame (static, in front of everything in the shaft)
            Transform frame = new GameObject("Outer_Wall_Frame").transform;
            frame.SetParent(world, false);
            var frameColor = new Color(0.36f, 0.24f, 0.15f);
            const float ft = 0.4f;
            Quad("Frame_Top", frame, shaft + new Vector2(0f, opening.y / 2f + ft / 2f), new Vector2(opening.x + ft * 2f, ft), frameColor, -50);
            Quad("Frame_Bottom", frame, shaft + new Vector2(0f, -opening.y / 2f - ft / 2f), new Vector2(opening.x + ft * 2f, ft), frameColor, -50);
            Quad("Frame_Left", frame, shaft + new Vector2(-opening.x / 2f - ft / 2f, 0f), new Vector2(ft, opening.y), frameColor, -50);
            Quad("Frame_Right", frame, shaft + new Vector2(opening.x / 2f + ft / 2f, 0f), new Vector2(ft, opening.y), frameColor, -50);
            // floor indicator (half dial + needle)
            var dialCenter = shaft + new Vector2(0f, opening.y / 2f + 0.85f);
            Quad("Indicator_Dial", frame, dialCenter, new Vector2(1.3f, 1.3f), new Color(0.3f, 0.22f, 0.14f), -51, circle);
            Quad("Indicator_Face", frame, dialCenter, new Vector2(1.05f, 1.05f), new Color(0.75f, 0.66f, 0.48f), -50, circle);
            SpriteRenderer needle = Quad("Indicator_Needle", frame, dialCenter + new Vector2(0.12f, 0.18f), new Vector2(0.05f, 0.45f), new Color(0.15f, 0.08f, 0.05f), -49);
            needle.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            // call button box on the left wall
            var callBox = shaft + new Vector2(-opening.x / 2f - 1.1f, 0.1f);
            Quad("Call_Box", frame, callBox, new Vector2(0.5f, 0.85f), new Color(0.32f, 0.25f, 0.17f), -50);
            Quad("Call_Up", frame, callBox + new Vector2(0f, 0.17f), new Vector2(0.2f, 0.2f), new Color(0.8f, 0.6f, 0.3f), -49, circle);
            Quad("Call_Down", frame, callBox + new Vector2(0f, -0.17f), new Vector2(0.2f, 0.2f), new Color(0.8f, 0.6f, 0.3f), -49, circle);

            // ---------------- UI
            var canvasGo = new GameObject("Menu_Canvas");
            canvasGo.transform.SetParent(ui, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            Sprite bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

            // Control panel
            var panelGo = new GameObject("Menu_Control_Panel", typeof(RectTransform));
            panelGo.transform.SetParent(canvasGo.transform, false);
            var panel = (RectTransform)panelGo.transform;
            Anchor(panel, new Vector2(0f, 0.5f), new Vector2(180f, 0f), new Vector2(560f, 900f));
            var panelGroup = panelGo.AddComponent<CanvasGroup>();
            var panelOuter = panelGo.AddComponent<Image>();
            panelOuter.sprite = uiSprite; panelOuter.type = Image.Type.Sliced; panelOuter.color = new Color(0.42f, 0.29f, 0.18f);
            Image panelInner = CreateImage(panel, "Inner", uiSprite, new Color(0.16f, 0.13f, 0.11f), false);
            Stretch(panelInner.rectTransform, 14f);
            panelInner.raycastTarget = false;
            AddRivets(panel, knob, 22f, new Color(0.55f, 0.42f, 0.3f));
            // decorative wires out of the panel edges
            Color[] wireColors = { new Color(0.6f, 0.2f, 0.15f), new Color(0.2f, 0.4f, 0.6f), new Color(0.6f, 0.55f, 0.2f), new Color(0.3f, 0.5f, 0.3f) };
            for (int i = 0; i < 6; i++)
            {
                Image w = CreateImage(panel, $"Wire_{i}", uiSprite, wireColors[i % wireColors.Length] * 0.8f, false);
                w.raycastTarget = false;
                bool leftSide = i % 2 == 0;
                Anchor(w.rectTransform, new Vector2(leftSide ? 0f : 1f, 0.5f), new Vector2(leftSide ? -40f : 40f, 260f - i * 95f), new Vector2(110f, 6f));
                w.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (leftSide ? 1 : -1) * (10f + i * 4f));
                w.transform.SetAsFirstSibling();
            }

            // Title plate
            Image titlePlate = CreateImage(panel, "Title_Plate", uiSprite, new Color(0.3f, 0.2f, 0.13f), false);
            Anchor(titlePlate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(480f, 130f));
            titlePlate.rectTransform.pivot = new Vector2(0.5f, 1f);
            titlePlate.rectTransform.anchoredPosition = new Vector2(0f, -40f);
            TextMeshProUGUI title = CreateUiText(titlePlate.transform, "Title", "THE ELEVATOR", 56f, Amber * 1.15f);
            Stretch(title.rectTransform, 6f);
            title.fontStyle = FontStyles.Bold;
            title.outlineWidth = 0.18f;
            title.outlineColor = new Color32(60, 20, 5, 255);

            MenuButtonView MakeButton(string name, string text, string key, float y)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(panel, false);
                Anchor((RectTransform)go.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(420f, 100f));
                var plate = go.AddComponent<Image>();
                plate.sprite = uiSprite; plate.type = Image.Type.Sliced; plate.color = new Color(0.4f, 0.28f, 0.18f);
                var button = go.AddComponent<Button>();
                button.targetGraphic = plate;
                var colors = button.colors;
                colors.normalColor = Color.white; colors.highlightedColor = new Color(1.1f, 1.05f, 1f);
                colors.pressedColor = new Color(0.8f, 0.75f, 0.7f); colors.disabledColor = new Color(0.55f, 0.55f, 0.55f);
                button.colors = colors;
                Image inner = CreateImage(go.transform, "Inner", uiSprite, new Color(0.2f, 0.16f, 0.13f), false);
                Stretch(inner.rectTransform, 8f);
                inner.raycastTarget = false;
                AddRivets((RectTransform)go.transform, knob, 12f, new Color(0.55f, 0.42f, 0.3f));

                Image glow = CreateImage(go.transform, "Lamp_Glow", knob, new Color(WarningRed.r, WarningRed.g, WarningRed.b, 0.25f), false);
                Anchor(glow.rectTransform, new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(64f, 64f));
                glow.raycastTarget = false;
                Image lamp = CreateImage(go.transform, "Lamp", knob, WarningRed, false);
                Anchor(lamp.rectTransform, new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(30f, 30f));
                lamp.raycastTarget = false;

                TextMeshProUGUI label = CreateUiText(go.transform, "Label", text, 44f, new Color(0.86f, 0.78f, 0.66f));
                Stretch(label.rectTransform, 0f);
                label.rectTransform.offsetMin = new Vector2(70f, 0f);
                label.fontStyle = FontStyles.Bold;
                Localize(label, key);

                var view = go.AddComponent<MenuButtonView>();
                Set(view, "lamp", lamp);
                Set(view, "lampGlow", glow);
                Set(view, "label", label);
                AudioSetup.SetCue(view, "hoverSound", SoundId.UiHover);
                AudioSetup.SetCue(view, "pressSound", SoundId.UiClick);
                return view;
            }
            MenuButtonView play = MakeButton("Button_Play", "PLAY", "ui.menu.play", -228f);
            MenuButtonView cont = MakeButton("Button_Continue", "CONTINUE", "ui.menu.continue", -358f);
            MenuButtonView archive = MakeButton("Button_Archive", "ARCHIVE", "ui.menu.archive", -488f);
            MenuButtonView settings = MakeButton("Button_Settings", "SETTINGS", "ui.menu.settings", -618f);
            MenuButtonView quit = MakeButton("Button_Quit", "QUIT", "ui.menu.quit", -748f);

            // Settings plate (drops in on chains)
            var plateGo = new GameObject("Settings_Plate", typeof(RectTransform));
            plateGo.transform.SetParent(canvasGo.transform, false);
            var plate = (RectTransform)plateGo.transform;
            plate.anchorMin = plate.anchorMax = new Vector2(0f, 1f);
            plate.pivot = new Vector2(0.5f, 1f);
            plate.sizeDelta = new Vector2(640f, 640f);
            var plateImg = plateGo.AddComponent<Image>();
            plateImg.sprite = uiSprite; plateImg.type = Image.Type.Sliced; plateImg.color = new Color(0.42f, 0.29f, 0.18f);
            Image plateInner = CreateImage(plate, "Inner", uiSprite, new Color(0.15f, 0.12f, 0.1f), false);
            Stretch(plateInner.rectTransform, 14f);
            AddRivets(plate, knob, 22f, new Color(0.55f, 0.42f, 0.3f));
            for (int i = 0; i < 2; i++)
            {
                Image chain = CreateImage(plate, $"Chain_{i}", uiSprite, new Color(0.35f, 0.33f, 0.3f), false);
                Anchor(chain.rectTransform, new Vector2(i == 0 ? 0.15f : 0.85f, 1f), Vector2.zero, new Vector2(12f, 900f));
                chain.rectTransform.pivot = new Vector2(0.5f, 0f);
                chain.rectTransform.anchoredPosition = Vector2.zero;
                chain.transform.SetAsFirstSibling();
            }
            TextMeshProUGUI settingsTitle = CreateUiText(plate, "Title", "MAINTENANCE PANEL", 40f, Amber);
            Anchor(settingsTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(560f, 60f));
            settingsTitle.fontStyle = FontStyles.Bold;
            Localize(settingsTitle, "ui.settings.title");

            var res = new DefaultControls.Resources { standard = uiSprite, background = bgSprite, knob = knob };
            Slider MakeSlider(string label, string key, float y)
            {
                TextMeshProUGUI l = CreateUiText(plate, label + "_Label", label, 28f, new Color(0.86f, 0.78f, 0.66f));
                Localize(l, key);
                Anchor(l.rectTransform, new Vector2(0.5f, 1f), new Vector2(-170f, y), new Vector2(220f, 40f));
                l.alignment = TextAlignmentOptions.MidlineLeft;
                GameObject sliderGo = DefaultControls.CreateSlider(res);
                sliderGo.name = label + "_Slider";
                sliderGo.transform.SetParent(plate, false);
                Anchor((RectTransform)sliderGo.transform, new Vector2(0.5f, 1f), new Vector2(100f, y), new Vector2(320f, 26f));
                var slider = sliderGo.GetComponent<Slider>();
                sliderGo.transform.Find("Background").GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f);
                sliderGo.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Amber;
                sliderGo.transform.Find("Handle Slide Area/Handle").GetComponent<Image>().color = new Color(0.7f, 0.68f, 0.65f);
                return slider;
            }
            Slider master = MakeSlider("MASTER", "ui.settings.master", -140f);
            Slider music = MakeSlider("MUSIC", "ui.settings.music", -210f);
            Slider sfx = MakeSlider("SFX", "ui.settings.sfx", -280f);

            TextMeshProUGUI langLabel = CreateUiText(plate, "Language_Label", "LANGUAGE", 28f, new Color(0.86f, 0.78f, 0.66f));
            Anchor(langLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-170f, -370f), new Vector2(220f, 40f));
            langLabel.alignment = TextAlignmentOptions.MidlineLeft;
            Localize(langLabel, "ui.settings.language");
            Button tr = CreateUiButton(plate, "Language_TR", "TR", uiSprite, new Color(0.25f, 0.2f, 0.17f));
            Anchor((RectTransform)tr.transform, new Vector2(0.5f, 1f), new Vector2(30f, -370f), new Vector2(120f, 56f));
            Button en = CreateUiButton(plate, "Language_EN", "EN", uiSprite, new Color(0.25f, 0.2f, 0.17f));
            Anchor((RectTransform)en.transform, new Vector2(0.5f, 1f), new Vector2(170f, -370f), new Vector2(120f, 56f));
            Button back = CreateUiButton(plate, "Back_Button", "BACK", uiSprite, new Color(0.45f, 0.14f, 0.12f));
            Anchor((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(260f, 70f));
            Localize(back.GetComponentInChildren<TMP_Text>(), "ui.common.back");

            // Archive / Compendium (field manual)
            var archivePanel = BuildArchivePanel(canvasGo.transform,
                Load<Elevator.Menu.Compendium.CompendiumDatabaseSO>(DataCompendium + "/CompendiumDatabase.asset"), uiSprite, knob);

            // Blackout overlay (quit / continue)
            var blackGo = new GameObject("Blackout", typeof(RectTransform));
            blackGo.transform.SetParent(canvasGo.transform, false);
            Stretch((RectTransform)blackGo.transform, 0f);
            var black = blackGo.AddComponent<Image>();
            black.color = new Color(0f, 0f, 0f, 0f);
            black.raycastTarget = false;

            BuildEventSystem(systems);
            AudioSetup.AddSceneAmbience(systems, SoundId.AmbIndustrialDrone);

            // ---------------- controller
            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            controller.transform.SetParent(systems, false);
            Set(controller, "playButton", play);
            Set(controller, "continueButton", cont);
            Set(controller, "archiveButton", archive);
            Set(controller, "compendium", archivePanel);
            Set(controller, "settingsButton", settings);
            Set(controller, "quitButton", quit);
            Set(controller, "controlPanel", panel);
            Set(controller, "controlPanelGroup", panelGroup);
            Set(controller, "blackout", black);
            Set(controller, "settingsPlate", plate);
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("settingsHiddenPos").vector2Value = new Vector2(500f, 760f);
            ctrlSo.FindProperty("settingsShownPos").vector2Value = new Vector2(500f, -150f);
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();
            Set(controller, "masterSlider", master);
            Set(controller, "musicSlider", music);
            Set(controller, "sfxSlider", sfx);
            Set(controller, "languageTr", tr);
            Set(controller, "languageEn", en);
            Set(controller, "backButton", back);
            Set(controller, "menuCamera", cam);
            Set(controller, "leftGrateDoor", leftDoor);
            Set(controller, "rightGrateDoor", rightDoor);
            Set(controller, "elevatorCabinRoot", cabin);
            Set(controller, "operatorLever", leverPivot.transform);
            Set(controller, "cageLight", cageMl);
            Set(controller, "mirrorGlow", mirrorMl);
            Set(controller, "zoomTarget", zoom.transform);
            Set(controller, "saveService", a.SaveService);
            Set(controller, "playRequested", Load<VoidEventChannelSO>(DataEvents + "/HubRequested.asset"));
            Set(controller, "continueRequested", a.StartRunRequested);
            AudioSetup.SetCue(controller, "uiClickSound", SoundId.UiClick);
            AudioSetup.SetCue(controller, "dingSound", SoundId.ElevatorDing);
            AudioSetup.SetCue(controller, "grateDoorSound", SoundId.GrateDoor);
            AudioSetup.SetCue(controller, "rumbleSound", SoundId.ElevatorRumble);
            AudioSetup.SetCue(controller, "powerDownSound", SoundId.PowerDown);

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        private static void AddRivets(RectTransform parent, Sprite knob, float size, Color color)
        {
            float inset = size * 0.9f;
            Vector2[] anchors = { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            for (int i = 0; i < anchors.Length; i++)
            {
                var go = new GameObject($"Rivet_{i}", typeof(RectTransform));
                go.transform.SetParent(parent, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = anchors[i];
                rt.anchoredPosition = new Vector2(anchors[i].x == 0f ? inset : -inset, anchors[i].y == 0f ? inset : -inset);
                rt.sizeDelta = new Vector2(size, size);
                var img = go.AddComponent<Image>();
                img.sprite = knob;
                img.color = color;
                img.raycastTarget = false;
            }
        }

        // =============================================================== helpers

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogError($"[Elevator] Missing asset {path}");
            return asset;
        }

        private static Sprite LoadSubSprite(string path, string spriteName)
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (o is Sprite s && s.name == spriteName) return s;
            }
            Debug.LogWarning($"[Elevator] Sprite '{spriteName}' not found in {path}");
            return null;
        }

        private static void EnsureFolder(string folder)
        {
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Sprite GetWhiteSprite() => GetGeneratedSprite("WhiteSquare", 8, (x, y) => true);

        private static Sprite GetCircleSprite() => GetGeneratedSprite("Circle", 64, (x, y) =>
        {
            float dx = x - 31.5f, dy = y - 31.5f;
            return dx * dx + dy * dy <= 31f * 31f;
        });

        private static Sprite GetGeneratedSprite(string name, int size, Func<int, int, bool> filled)
        {
            string path = $"{Generated}/{name}.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, filled(x, y) ? Color.white : Color.clear);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = size;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material GetUnlitMaterial(string name, Texture texture)
        {
            string path = $"{Generated}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = texture;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
