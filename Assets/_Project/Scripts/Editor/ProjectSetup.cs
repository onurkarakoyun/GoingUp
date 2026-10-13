using System;
using System.Collections.Generic;
using System.IO;
using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Enemies;
using Elevator.Hub;
using Elevator.Input;
using Elevator.Items;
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
    public static class ProjectSetup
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
            CreateTearPrefab(a.TearData);
            CreateEnemyAssetsAndPrefabs();
            CreateHubAssets();
            CreateItemAssets();
            CreateSkillAssets();
            ConfigureFlow();
            AssetDatabase.SaveAssets();

            string bootstrap = BuildBootstrapScene();
            string sandbox = CreateSandboxScene();
            string hub = BuildHubScene();
            string floor01 = BuildFloor01Scene();
            string practice = BuildPracticeScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(bootstrap, true),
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
            so.FindProperty("homeState").enumValueIndex = (int)HomeState.Hub;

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
            Set(controller, "audioSource", controller.gameObject.AddComponent<AudioSource>());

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
            CreateFace(cabin, "Wall_Front", "Assets/Assets/ön.png", front, -95,
                (s, t) => new Vector3(Mathf.Lerp(-1f, 1f, s), Mathf.Lerp(-h, h, t), FarZ));
            CreateFace(cabin, "Wall_Left", "Assets/Assets/sol.png", left, -100,
                (s, t) => new Vector3(-1f, Mathf.Lerp(-h, h, t), Mathf.Lerp(NearZ, FarZ, s)));
            CreateFace(cabin, "Wall_Right", "Assets/Assets/sag.png", right, -100,
                (s, t) => new Vector3(1f, Mathf.Lerp(-h, h, t), Mathf.Lerp(FarZ, NearZ, s)));
            CreateFace(cabin, "Floor", "Assets/Assets/taban.png", floor, -100,
                (s, t) => new Vector3(Mathf.Lerp(-1f, 1f, s), -h, Mathf.Lerp(NearZ, FarZ, t)));
            CreateFace(cabin, "Ceiling", "Assets/Assets/tavan.png", ceiling, -100,
                (s, t) => new Vector3(Mathf.Lerp(-1f, 1f, s), h, Mathf.Lerp(FarZ, NearZ, t)));
        }

        private static void CreateFace(Transform parent, string name, string texturePath, RectInt px, int order,
                                       Func<float, float, Vector3> surface)
        {
            const int n = 14;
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
                    Vector3 p = surface(s, t);
                    verts.Add(new Vector3(Focal * p.x / p.z, Focal * p.y / p.z + ScreenOffsetY, 0f));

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
            // panel.png: plate bbox 390x1414 px, centered in its canvas.
            var panelCenter = new Vector2(-6.6f, -0.3f);
            const float panelHeight = 8.6f;
            float scale = panelHeight / 14.14f;
            float panelWidth = 3.9f * scale;

            var panelGo = new GameObject("ElevatorPanel");
            panelGo.transform.SetParent(cabin, false);
            panelGo.transform.position = panelCenter;

            var plate = new GameObject("Plate");
            plate.transform.SetParent(panelGo.transform, false);
            plate.transform.localScale = Vector3.one * scale;
            var plateSr = plate.AddComponent<SpriteRenderer>();
            plateSr.sprite = LoadSprite("Assets/Assets/panel.png");
            plateSr.sortingOrder = 0;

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
                    bellGo.transform.SetParent(panelGo.transform, false);
                    bellGo.transform.localPosition = local;
                    bellGo.transform.localScale = Vector3.one * 0.097f;
                    var bsr = bellGo.AddComponent<SpriteRenderer>();
                    bsr.sprite = bell;
                    bsr.sortingOrder = 5;
                    continue;
                }

                var floorSo = Load<ElevatorFloorSO>($"{DataHub}/Floors/{slotFloors[i]}.asset");
                buttons.Add(CreateFloorButton(panelGo.transform, floorSo, local, installed, missing));
            }

            // Floor display in the panel's top screen.
            var displayGo = new GameObject("FloorDisplay");
            displayGo.transform.SetParent(panelGo.transform, false);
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
            go.AddComponent<CircleCollider2D>().radius = 0.22f;

            var socketGo = new GameObject("Socket");
            socketGo.transform.SetParent(go.transform, false);
            socketGo.transform.localScale = Vector3.one * 0.097f;
            var socket = socketGo.AddComponent<SpriteRenderer>();
            socket.sprite = installed;
            socket.sortingOrder = 5;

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
            return button;
        }

        // =============================================================== floor 01

        private static string BuildFloor01Scene()
        {
            string path = ScenesDir + "/Floor_01.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Assets a = CreateAssets();
            var tearPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/Tear.prefab").GetComponent<Projectile>();
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsEnemies + "/Enemy.prefab").GetComponent<EnemyBase>();

            Transform systems = new GameObject("--- Systems").transform;
            Transform environment = new GameObject("--- Environment").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;

            const float halfW = 11f, halfH = 6.5f;
            BuildArena(environment, halfW, halfH);
            AddGlobalLight(environment);
            CreateRock(environment, new Vector2(-4.5f, 0.5f));
            CreateRock(environment, new Vector2(4f, 2f));
            CreateRock(environment, new Vector2(1f, -3f));
            CreateRock(environment, new Vector2(-1.5f, 3.5f));

            GameObject player = BuildPlayer(actors, a, tearPrefab);
            BuildCamera(cameras, a, player.transform);
            BuildHud(ui, a);

            var numbers = new GameObject("DamageNumberSpawner").AddComponent<DamageNumberSpawner>();
            numbers.transform.SetParent(systems, false);
            Set(numbers, "channel", a.DamageNumbers);

            // Pre-placed turret (definition applied in Awake).
            var turretGo = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab.gameObject, scene);
            turretGo.transform.SetParent(actors, false);
            turretGo.transform.position = new Vector2(7f, -4f);
            Set(turretGo.GetComponent<EnemyBase>(), "definition", Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Turret.asset"));

            // Continuous spawner with edge spawn points.
            var spawnerGo = new GameObject("ContinuousSpawner");
            spawnerGo.transform.SetParent(systems, false);
            var points = new List<Transform>();
            Vector2[] spots =
            {
                new Vector2(-halfW + 1f, halfH - 1f), new Vector2(halfW - 1f, halfH - 1f),
                new Vector2(-halfW + 1f, -halfH + 1f), new Vector2(halfW - 1f, -halfH + 1f),
                new Vector2(0f, halfH - 1f), new Vector2(0f, -halfH + 1f),
                new Vector2(-halfW + 1f, 0f), new Vector2(halfW - 1f, 0f)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var p = new GameObject($"SpawnPoint_{i}").transform;
                p.SetParent(spawnerGo.transform, false);
                p.position = spots[i];
                points.Add(p);
            }
            var spawner = spawnerGo.AddComponent<ContinuousSpawner>();
            Set(spawner, "table", Load<SpawnTableSO>(DataEnemies + "/SpawnTable_Floor01.asset"));
            Set(spawner, "enemyPrefab", enemyPrefab);
            Set(spawner, "targets", a.TargetRegistry);
            Set(spawner, "telegraphSprite", GetCircleSprite());
            Set(spawner, "autoStart", true);
            var sso = new SerializedObject(spawner);
            SerializedProperty arr = sso.FindProperty("spawnPoints");
            arr.arraySize = points.Count;
            for (int i = 0; i < points.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            sso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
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
