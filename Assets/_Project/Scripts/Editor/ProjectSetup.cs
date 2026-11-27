using System;
using System.Collections.Generic;
using System.IO;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Core.Puppets;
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
        public static void BuildAll() => Build(rebuildScenes: true);

        /// <summary>
        /// Same as Build All for assets/prefabs, but scenes that already exist are kept as they
        /// are (your manual scene edits survive). Only missing scenes are generated.
        /// </summary>
        [MenuItem("Elevator/Setup/Build Missing (keep existing scenes)")]
        public static void BuildMissing() => Build(rebuildScenes: false);

        private static void Build(bool rebuildScenes)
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
            FontSetup.Ensure();  // TMP default font = The Inquisition TR before any text is created
            WeaponSetup.Ensure();
            CreateTearPrefab(a.TearData);
            CreatePolishAssets();
            CreateDepthAssets();
            CreateEnemyAssetsAndPrefabs();
            CreateHubAssets();
            CreateOperatorRigPrefab();
            CreateItemAssets();
            CreateSkillAssets();
            CreateFloor01Assets();
            CreateFloor01MapAssets();
            CreateCircusEnemies();
            CreateFloor02Assets();
            CreateAbilityAssets();
            UpgradeVfxPrefabs();
            CreateJuiceAssets();
            CreateTutorialAssets();
            ApplyItemTags();
            ConfigureEnemyRewards();
            ApplyBalance();
            CreateFloor01Map();
            LocalizationSetup.Ensure();
            CreateCompendiumAssets();
            ConfigureFlow();
            AssetDatabase.SaveAssets();

            string Scene(string name, System.Func<string> build)
            {
                string existing = ScenesDir + "/" + name + ".unity";
                // A partial build only remakes the scenes asked for (much shorter editor freeze).
                bool skip = OnlyScenes != null && !OnlyScenes.Contains(name);
                if ((!rebuildScenes || skip) && File.Exists(existing))
                {
                    Debug.Log($"[Elevator] Kept existing scene {name}.");
                    return existing;
                }
                return build();
            }
            string bootstrap = Scene("Bootstrap", BuildBootstrapScene);
            // Partial build without Bootstrap: work from the saved Bootstrap, not the untitled scene.
            if (OnlyScenes != null && !OnlyScenes.Contains("Bootstrap")) EditorSceneManager.OpenScene(bootstrap, OpenSceneMode.Single);
            string sandbox = Scene("Sandbox_Player", CreateSandboxScene);
            // The hub is hand-tuned in the editor too: kept unless a rebuild is asked for.
            string hubPath = ScenesDir + "/ElevatorHub.unity";
            bool keepHub = !RebuildHub && File.Exists(hubPath);
            string hub = keepHub ? hubPath : Scene("ElevatorHub", BuildHubScene);
            RebuildHub = false;
            string floor01 = Scene("Floor_01", BuildFloor01Scene);
            string floor02 = Scene("Floor_02", BuildFloor02Scene);
            string practice = Scene("Floor_M1_Practice", BuildPracticeScene);
            // The main menu is hand-tuned in the editor: kept as it is unless a rebuild is asked for.
            string menuPath = ScenesDir + "/MainMenu.unity";
            bool keepMenu = !RebuildMainMenu && File.Exists(menuPath);
            string mainMenu = keepMenu ? menuPath : BuildMainMenuScene();
            RebuildMainMenu = false;
            string tutorial = Scene(TutorialScene, BuildTutorialScene);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(bootstrap, true),
                new EditorBuildSettingsScene(mainMenu, true),
                new EditorBuildSettingsScene(hub, true),
                new EditorBuildSettingsScene(floor01, true),
                new EditorBuildSettingsScene(floor02, true),
                new EditorBuildSettingsScene(practice, true),
                new EditorBuildSettingsScene(tutorial, true),
                new EditorBuildSettingsScene(sandbox, true)
            };

            var skinned = new List<string> { floor01, floor02, practice, tutorial, sandbox };
            if (!keepHub) skinned.Insert(0, hub);
            if (!keepMenu) skinned.Insert(0, mainMenu);
            if (OnlyScenes != null) skinned.RemoveAll(scenePath => !OnlyScenes.Contains(Path.GetFileNameWithoutExtension(scenePath)));
            OnlyScenes = null;
            ApplyUiSkin(skinned);
            ApplyPostFx(skinned);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(bootstrap, OpenSceneMode.Single);
            Debug.Log(rebuildScenes ? "[Elevator] Build All complete. Open Bootstrap and press Play."
                                    : "[Elevator] Build Missing complete (existing scenes kept).");
        }

        // =============================================================== flow config

        private static void ConfigureFlow()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameFlowConfigSO>(DataGameFlow + "/GameFlowConfig.asset");
            var so = new SerializedObject(config);
            so.FindProperty("homeState").enumValueIndex = (int)HomeState.MainMenu;
            so.FindProperty("mainMenuScene").stringValue = "MainMenu";
            so.FindProperty("gameOverDelaySeconds").floatValue = 30f; // summary screen; CONTINUE skips

            var entries = new List<(int, string)>
            {
                // Tutorial has no scene yet: it uses the old player sandbox for now.
                (-2, TutorialScene), (-1, "Floor_M1_Practice"),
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
            ConfigureElites(shotPrefab, shotData);

            GameObject deathVfx = CreateDeathVfxPrefab();

            // Behaviours
            var chaser = GetOrCreate<ChaserBehaviourSO>(DataEnemies, "Behaviour_Chaser");
            var shooter = GetOrCreate<ShooterBehaviourSO>(DataEnemies, "Behaviour_Shooter");
            var charger = GetOrCreate<ChargerBehaviourSO>(DataEnemies, "Behaviour_Charger");
            charger.WallImpactShake = shake;
            EditorUtility.SetDirty(charger);
            var turret = GetOrCreate<TurretBehaviourSO>(DataEnemies, "Behaviour_Turret");

            // Enemy definitions: the circus roster (ProjectSetup.Circus). The old chaser / shooter /
            // charger / turret are gone; their behaviour assets stay for the training dummies.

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
                Set(death, "deathHitStop", 0f); // regular kills never freeze the game
                AudioSetup.SetCue(death, "deathSound", SoundId.EnemyDeath);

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
                DecorateEnemyPrefab(go, sr);

                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }

        }

        /// <summary>Every enemy is drawn this much larger than its base scale.</summary>
        private const float EnemySizeBoost = 1.2f;

        private static void Define(string asset, string id, string sprite, Color tint, float scale, float radius,
                                   float hp, float speed, float accel, float resist, float contact, float knock,
                                   EnemyBehaviourSO behaviour, Projectile projectile, ProjectileDataSO projectileData)
        {
            var d = GetOrCreate<EnemyDefinitionSO>(DataEnemies, asset);
            d.Id = id;
            d.Sprite = LoadSprite(sprite);
            // Hand-made animation (Art/AI/Enemy_<id>_0.png ...) at the same on-screen height.
            float height = d.Sprite != null ? d.Sprite.bounds.size.y : 1f;
            d.Frames = LoadAiFrames($"Enemy_{id}_", height, new Vector2(0.5f, 0.5f));
            if (d.Frames.Length > 0)
            {
                d.Sprite = d.Frames[0];
                tint = Color.Lerp(tint, Color.white, 0.75f); // the art carries its own colours
            }
            d.Tint = tint;
            d.Scale = scale * EnemySizeBoost;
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
                so.UnderConstruction = f.floor >= 2; // floor 2 on: the button appears, but "coming soon"
                so.MirrorTint = f.tint;
                so.MirrorFog = f.fog;
                so.MirrorDoorFrame = LoadSprite(f.door);
                so.Preview = f.floor == 1 ? PuzzleSprite("Preview_Floor1") : null; // a room of the floor, seen in the mirror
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
            AddFaderIris(canvasGo, fader);

            var flow = new GameObject("GameFlowController").AddComponent<GameFlowController>();
            Set(flow, "config", a.GameFlowConfig);
            Set(flow, "saveService", a.SaveService);
            Set(flow, "runState", a.RunState);
            Set(flow, "fader", fader);
            Set(flow, "hubRequested", GetOrCreate<VoidEventChannelSO>(DataEvents, "HubRequested"));
            Set(flow, "startRunRequested", a.StartRunRequested);
            Set(flow, "enterFloorRequested", a.EnterFloorRequested);
            Set(flow, "escapeTriggered", a.EscapeTriggered);
            Set(flow, "reachedElevator", a.ReachedElevator);
            Set(flow, "finalBossDefeated", a.FinalBossDefeated);
            Set(flow, "playerDied", a.PlayerDied);
            Set(flow, "homeRequested", a.HomeRequested);
            Set(flow, "elevatorRequested", a.ElevatorRequested);
            var storyRoot = new GameObject("Story").transform;
            Set(flow, "cutscenePlayer", BuildCutscenePlayer(storyRoot));
            CreateCutscenes();
            Set(flow, "escapeCutscene", null); // the end cutscene is off for now
            Set(flow, "runEndContinue", a.RunEndContinue);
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

        // Hub framing: close on the cabin, people cut at the waist, the floor panel at the left edge.
        private static readonly Vector2 HubCamCenter = new Vector2(0f, 1.55f);
        private const float HubPeopleScale = 1.2f, HubPeopleDrop = -0.9f;
        private const float HubCamOrtho = 2.7f;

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
            camGo.transform.position = new Vector3(HubCamCenter.x, HubCamCenter.y, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = HubCamOrtho;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            camGo.transform.SetParent(GameObject.Find("--- Cameras").transform, true);

            // The hand-drawn temporary elevator (Art/AI/Hub2) replaces the cabin, mirror and operator.
            MirrorPortal mirror = null;
            ElevatorPanel panel;
            GameObject operatorGo;
            if (HasHub2)
            {
                // Same hub as before, new art: painted interior, the mirror in its window, the panel
                // on the left wall, the Conductor in the operator's place and the player beside him.
                BuildHub2Interior(cabin);
                // No mirror for now: nothing in the old style fits the new art.
                panel = BuildHub2Panel(cabin, a);
                operatorGo = BuildHub2Conductor(cabin);
                BuildHub2Player(cabin);
            }
            else
            {
                BuildCabinWalls(cabin);
                mirror = BuildMirror(cabin);
                panel = BuildPanel(cabin, a);
                operatorGo = BuildHubCharacters(cabin);
            }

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
            AudioSetup.AddSceneAmbience(systems, SoundId.MusicMenu); // the soundtrack plays in the elevator too

            // Esc pause menu (settings / main menu) in the hub too.
            Transform hubUi = new GameObject("--- UI").transform;
            BuildPauseMenu(hubUi, a, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"), new Color(1f, 0.8f, 0.45f), elevatorButton: false);
            BuildOperatorDialogue(hubUi, operatorGo, panel, a);
            BuildEventSystem(systems);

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

            // AI art (Art/AI/Hub_Face_*.png) replaces a face when present; it is a flat texture
            // that fills its whole image, so the whole image is used.
            string Face(string aiName, string fallback, ref RectInt rect)
            {
                string ai = $"{ArtOverrides}/{aiName}.png";
                if (!System.IO.File.Exists(ai)) return fallback;
                AssetDatabase.ImportAsset(ai);
                var imp = (TextureImporter)AssetImporter.GetAtPath(ai);
                if (imp.textureType != TextureImporterType.Default || imp.mipmapEnabled || imp.npotScale != TextureImporterNPOTScale.None)
                {
                    imp.textureType = TextureImporterType.Default;
                    imp.npotScale = TextureImporterNPOTScale.None;
                    imp.mipmapEnabled = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                }
                imp.GetSourceTextureWidthAndHeight(out int w, out int hh);
                rect = new RectInt(0, 0, w, hh);
                return ai;
            }
            string frontTex = Face("Hub_Face_Front", "Assets/Assets/ön.png", ref front);
            string leftTex = Face("Hub_Face_Left", "Assets/Assets/sol.png", ref left);
            string rightTex = Face("Hub_Face_Right", "Assets/Assets/sag.png", ref right);
            string floorTex = Face("Hub_Face_Floor", "Assets/Assets/taban.png", ref floor);
            string ceilingTex = Face("Hub_Face_Ceiling", "Assets/Assets/tavan.png", ref ceiling);

            CreateFace(cabin, "Wall_Front", frontTex, front, -95,
                (s, t) => new Vector3(Mathf.Lerp(-1f, 1f, s), Mathf.Lerp(-h, h, t), FarZ));
            // Art: left wall image runs near -> far, right wall image runs far -> near.
            CreateFace(cabin, "Wall_Left", leftTex, left, -100,
                (s, t) => SideWallPoint(true, (1f - s) * wallLen, Mathf.Lerp(-h, h, t)));
            CreateFace(cabin, "Wall_Right", rightTex, right, -100,
                (s, t) => SideWallPoint(false, s * wallLen, Mathf.Lerp(-h, h, t)));
            // Floor / ceiling: trapezoids between the opened walls, extended toward the viewer.
            CreateFace(cabin, "Floor", floorTex, floor, -101,
                (s, t) =>
                {
                    float d = (1f - t) * ext;
                    return Vector3.Lerp(SideWallPoint(true, d, -h), SideWallPoint(false, d, -h), s);
                });
            CreateFace(cabin, "Ceiling", ceilingTex, ceiling, -101,
                (s, t) =>
                {
                    float d = t * ext;
                    return Vector3.Lerp(SideWallPoint(true, d, h), SideWallPoint(false, d, h), s);
                });
        }

        private static MeshRenderer CreateFace(Transform parent, string name, string texturePath, RectInt px, int order,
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
                    float tw = tex != null ? tex.width : 1920f, th = tex != null ? tex.height : 1080f;
                    uvs.Add(new Vector2(x / tw, 1f - y / th));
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
            return mr;
        }

        [Serializable] private sealed class MirrorLayout { public int size; public int[] hole; public int seam; public int[] dial; public int needleLen; public int[] focus; }

        /// <summary>
        /// The cabin mirror reflects the elevator's own doors (Art/AI/Mirror, see Mirror_Layout.json).
        /// Layers, back to front: open doorway, floor glow, door panels, frame + wall, dial needle, shaft streaks, haze.
        /// </summary>
        private static MirrorPortal BuildMirror(Transform cabin)
        {
            // Glass of the front-wall art (Hub_Face_Front, 1536x1024), mapped onto the front face.
            const float texW = 1536f, texH = 1024f;
            var glassPx = new Rect(512f, 184f, 511f, 494f);
            Vector2 faceMin = ProjectToScreen(new Vector3(-1f, -BoxHalfHeight, FarZ));
            Vector2 faceMax = ProjectToScreen(new Vector3(1f, BoxHalfHeight, FarZ));
            Vector2 Face(float px, float py) => new Vector2(Mathf.Lerp(faceMin.x, faceMax.x, px / texW), Mathf.Lerp(faceMax.y, faceMin.y, py / texH));
            Vector2 gMin = Face(glassPx.xMin, glassPx.yMax), gMax = Face(glassPx.xMax, glassPx.yMin);
            Vector2 center = (gMin + gMax) * 0.5f, size = gMax - gMin;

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
            var portal = root.AddComponent<MirrorPortal>();

            string layoutPath = ArtOverrides + "/Mirror/Mirror_Layout.json";
            if (!File.Exists(layoutPath))
            {
                Debug.LogWarning("[Elevator] Mirror art missing; the mirror stays plain glass.");
                return portal;
            }
            var lay = JsonUtility.FromJson<MirrorLayout>(File.ReadAllText(layoutPath));
            float world = Mathf.Max(size.x, size.y) * 1.04f; // the reflection overfills the glass a little
            float ppu = lay.size / world;
            Vector2 Local(float px, float py) => new Vector2((px - lay.size * 0.5f) / ppu, (lay.size * 0.5f - py) / ppu);

            SpriteRenderer Layer(string name, string file, Rect px, Vector2 pivot, int order, Transform parent = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent != null ? parent : reflection.transform, false);
                go.transform.localPosition = Local(px.x + px.width * pivot.x, px.y + px.height * (1f - pivot.y));
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadAiSprite("Mirror/" + file, px.height / ppu, pivot);
                sr.sortingOrder = order;
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                return sr;
            }
            var full = new Rect(0f, 0f, lay.size, lay.size);
            var hole = new Rect(lay.hole[0], lay.hole[1], lay.hole[2] - lay.hole[0], lay.hole[3] - lay.hole[1]);
            var c = new Vector2(0.5f, 0.5f);
            Layer("Backdrop", "Mirror_Backdrop", full, c, -93);

            // The floor's room, seen through the doorway (picture set per floor at runtime).
            var viewGo = new GameObject("FloorView");
            viewGo.transform.SetParent(reflection.transform, false);
            viewGo.transform.localPosition = Local(hole.center.x, hole.center.y);
            var view = viewGo.AddComponent<SpriteRenderer>();
            view.sortingOrder = -92;
            view.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            view.sharedMaterial = GetUnlitMaterial("Mat_Backdrop", white.texture);
            view.enabled = false;

            Sprite disc = GetSoftDiscSprite();
            Vector2 discSize = disc.bounds.size;
            SpriteRenderer glow = MaskedQuad(reflection.transform, "DoorwayGlow", disc,
                new Vector2(hole.width / ppu * 1.3f / discSize.x, hole.height / ppu * 1.1f / discSize.y), Local(hole.center.x, hole.center.y), -91, Color.white);
            glow.sharedMaterial = GetUnlitMaterial("Mat_Backdrop", white.texture);

            var leftPx = new Rect(hole.x, hole.y, lay.seam - hole.x, hole.height);
            var rightPx = new Rect(lay.seam, hole.y, hole.xMax - lay.seam, hole.height);
            SpriteRenderer doorL = Layer("DoorLeft", "Mirror_DoorL", leftPx, c, -90);
            SpriteRenderer doorR = Layer("DoorRight", "Mirror_DoorR", rightPx, c, -90);
            Layer("Frame", "Mirror_Frame", full, c, -89);

            var needlePivot = new Vector2(0.5f, 0.1f);
            var needlePx = new Rect(lay.dial[0] - 12f, lay.dial[1] - lay.needleLen * 0.9f, 24f, lay.needleLen);
            SpriteRenderer needle = Layer("DialNeedle", "Mirror_Needle", needlePx, needlePivot, -88);

            // Shaft lights sweeping down the reflection during the ride.
            var streaks = new List<SpriteRenderer>();
            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer st = MaskedQuad(reflection.transform, "Streak_" + i, disc,
                    new Vector2(world * 1.6f / discSize.x, world * 0.06f / discSize.y), Vector2.zero, -87, new Color(1f, 0.92f, 0.75f, 0f));
                st.sharedMaterial = GetUnlitMaterial("Mat_Backdrop", white.texture);
                streaks.Add(st);
            }
            SpriteRenderer haze = MaskedQuad(reflection.transform, "Haze", white, new Vector2(world, world), Vector2.zero, -86, new Color(0.62f, 0.68f, 0.68f, 0.1f));

            var focus = new GameObject("FocusPoint");
            focus.transform.SetParent(root.transform, false);
            focus.transform.localPosition = Local(lay.focus[0], lay.focus[1]);

            Set(portal, "doorLeft", doorL.transform);
            Set(portal, "doorRight", doorR.transform);
            Set(portal, "doorwayGlow", glow);
            Set(portal, "floorView", view);
            Set(portal, "floorViewSize", new Vector2(hole.width / ppu, hole.height / ppu));
            Set(portal, "needle", needle.transform);
            var so = new SerializedObject(portal);
            SerializedProperty arr = so.FindProperty("streaks");
            arr.arraySize = streaks.Count;
            for (int i = 0; i < streaks.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = streaks[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(portal, "haze", haze);
            Set(portal, "focusPoint", focus.transform);
            Set(portal, "doorOpenDistance", leftPx.width / ppu * 1.05f);
            Set(portal, "streakSpan", world * 0.55f);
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
            Sprite plateSprite = LoadSprite("Assets/Assets/panel.png");

            // ---- On the wall: the plate drawn in the left wall's perspective (same mapping as the
            // wall art), clickable; the outline is a slightly larger silhouette of the same plate.
            // Near the front corner of the left wall and raised, so it sits at the edge of the close hub framing.
            float u0 = 0.86f, u1 = 0.96f, v0 = 0.12f, v1 = 0.68f;
            Texture2D plateTex = plateSprite.texture;
            var platePx = new RectInt((plateTex.width - 390) / 2, (plateTex.height - 1414) / 2, 390, 1414);
            Func<float, float, Vector3> WallRect(float pad) => (s, t) =>
                LeftWallArtPoint(Mathf.Lerp(u0 - pad, u1 + pad, s), Mathf.Lerp(v1 + pad * 0.5f, v0 - pad * 0.5f, t));
            MeshRenderer wallPlate = CreateFace(panelGo.transform, "Panel_Wall", AssetDatabase.GetAssetPath(plateTex), platePx, -98, WallRect(0f));
            MeshRenderer wallGlow = CreateFace(panelGo.transform, "Panel_Wall_Outline", AssetDatabase.GetAssetPath(plateTex), platePx, -99, WallRect(0.025f));
            var glowMat = new Material(GetSilhouetteMaterial()) { mainTexture = plateTex, name = "Mat_PanelWallOutline" };
            string glowPath = $"{Generated}/Mat_PanelWallOutline.mat";
            AssetDatabase.DeleteAsset(glowPath);
            AssetDatabase.CreateAsset(glowMat, glowPath);
            wallGlow.sharedMaterial = glowMat;
            wallGlow.enabled = false;

            var wallHit = new GameObject("Wall_Surface") { layer = LayerMask.NameToLayer(InteractableLayer) };
            wallHit.transform.SetParent(panelGo.transform, false);
            wallHit.AddComponent<PolygonCollider2D>().points = new[]
            {
                ProjectToScreen(LeftWallArtPoint(u0, v1)), ProjectToScreen(LeftWallArtPoint(u1, v1)),
                ProjectToScreen(LeftWallArtPoint(u1, v0)), ProjectToScreen(LeftWallArtPoint(u0, v0))
            };
            var wallSurface = wallHit.AddComponent<ElevatorPanelSurface>();
            var wallOutline = wallHit.AddComponent<WorldHoverOutline>();
            SetOutlines(wallOutline, wallGlow);

            // ---- Close-up: the flat panel with the real buttons, over a dark backdrop. Clicking the
            // backdrop (anywhere off the plate) closes it. A sorting group lifts it above the cabin.
            var closeUp = new GameObject("CloseUp");
            closeUp.transform.SetParent(panelGo.transform, false);
            closeUp.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 500;
            // Laid out for an ortho-5 camera at the origin; follow the hub framing instead.
            closeUp.transform.position = new Vector3(HubCamCenter.x, HubCamCenter.y, 0f);
            closeUp.transform.localScale = Vector3.one * (HubCamOrtho / 5f);
            var backdropGo = new GameObject("Backdrop") { layer = LayerMask.NameToLayer(InteractableLayer) };
            backdropGo.transform.SetParent(closeUp.transform, false);
            Vector2 px1 = GetWhiteSprite().bounds.size;
            backdropGo.transform.localScale = new Vector3(60f / px1.x, 30f / px1.y, 1f);
            var backdropSr = backdropGo.AddComponent<SpriteRenderer>();
            backdropSr.sprite = GetWhiteSprite();
            backdropSr.sharedMaterial = GetUnlitMaterial("Mat_Backdrop", GetWhiteSprite().texture); // plain alpha blend (Mat_Particle is additive)
            backdropSr.color = new Color(0f, 0f, 0f, 0.85f);
            backdropSr.sortingOrder = -10;
            backdropGo.AddComponent<BoxCollider2D>(); // sized from the sprite
            var backdrop = backdropGo.AddComponent<ElevatorPanelSurface>();
            // Plate sits on the left of the screen (camera half-width ~8.9); ElevatorPanel tweens it in from the wall.
            var content = new GameObject("Content").transform;
            content.SetParent(closeUp.transform, false);
            content.localPosition = new Vector3(-5.6f, 0f, 0f);
            Transform face = content;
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
            Set(panel, "wallSurface", wallSurface);
            Set(panel, "wallOutline", wallOutline);
            Set(panel, "closeUp", closeUp);
            Set(panel, "backdrop", backdrop);
            Set(panel, "content", content);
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

            // Per-room spawn tables: CreateCircusEnemies (they need the circus definitions).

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

        // ---------------- rooms

        private static RoomController CreateRoom(Transform parent, string id, Vector2 center, RoomType type, FloorAssets f, Side[] doorSides)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);
            root.transform.position = center;

            var floor = new GameObject("Floor");
            floor.transform.SetParent(root.transform, false);
            var floorSr = floor.AddComponent<SpriteRenderer>();
            floorSr.sortingOrder = -100;
            Sprite tile = LoadFloorTile(4f);
            if (tile != null)
            {
                floorSr.sprite = tile;
                floorSr.drawMode = SpriteDrawMode.Tiled;
                floorSr.size = new Vector2(RoomW, RoomH);
            }
            else
            {
                floorSr.sprite = LoadSprite("Assets/Sprites/isaac_dungeon_floor.png");
                FitSprite(floorSr, RoomW, RoomH);
            }
            if (type == RoomType.MiniBoss) floorSr.color = new Color(1f, 0.8f, 0.8f);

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
            Set(room, "bossIntroChannel", f.A.BossIntro);
            AddRoomClearFeedback(room);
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
                // 3/4 view: the north wall shows its front face (between the side walls).
                if (side == Side.North) AddWallFace(parent, $"Wall_{side}_Face", mid, length - WallT * 2f, layer);
                return;
            }

            float segment = (length - DoorGap) / 2f;
            Vector2 offset = axis * (DoorGap / 2f + segment / 2f);
            Vector2 size = horizontal ? new Vector2(segment, WallT) : new Vector2(WallT, segment);
            CreateWall(parent, $"Wall_{side}_A", mid - offset, size, layer, sprite);
            CreateWall(parent, $"Wall_{side}_B", mid + offset, size, layer, sprite);
            if (side == Side.North)
            {
                float faceW = segment - WallT;
                Vector2 inward = axis * (WallT / 2f);
                AddWallFace(parent, $"Wall_{side}_FaceA", mid - offset + inward, faceW, layer);
                AddWallFace(parent, $"Wall_{side}_FaceB", mid + offset - inward, faceW, layer);
            }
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
            var sr = bars.AddComponent<SpriteRenderer>();
            // Iron gate with a red lock lamp; bars run across the doorway.
            sr.sprite = horizontal
                ? PaintSprite("Door_Gate_H", new IconCanvas(192, 96), c => PaintGate(c, false), new Vector2(0.5f, 0.5f), 192f)
                : PaintSprite("Door_Gate_V", new IconCanvas(96, 192), c => PaintGate(c, true), new Vector2(0.5f, 0.5f), 192f);
            Vector2 spriteSize = sr.sprite.bounds.size;
            bars.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
            sr.sortingOrder = -40;

            var door = go.AddComponent<RoomDoor>();
            Set(door, "blocker", blocker);
            Set(door, "bars", bars.transform);
            Set(door, "barsRenderer", sr);
            AudioSetup.SetCue(door, "moveSound", SoundId.GrateDoor);
            return door;
        }

        /// <summary>Locked-door gate: dark backing, iron frame and bars, red lock lamp in the middle.</summary>
        private static void PaintGate(IconCanvas c, bool barsHorizontal)
        {
            var ink = new Color(0.06f, 0.045f, 0.04f);
            var iron = new Color(0.27f, 0.24f, 0.22f);
            var ironLight = new Color(0.46f, 0.42f, 0.38f);
            float w = c.W, h = c.H;
            c.Fill(IconCanvas.BoxSdf(2, 2, w - 2, h - 2, 4), new Color(0.05f, 0.035f, 0.03f, 0.6f));
            if (!barsHorizontal)
            {
                for (float x = 16; x <= w - 16; x += 20)
                {
                    c.Inked(IconCanvas.BoxSdf(x - 4, 8, x + 4, h - 8, 3), iron, 2.5f, ink);
                    c.Fill(IconCanvas.LineSdf(x - 1.5f, 12, x - 1.5f, h - 12, 2), ironLight);
                }
                c.Inked(IconCanvas.BoxSdf(4, 4, w - 4, 16, 4), iron, 3f, ink);
                c.Inked(IconCanvas.BoxSdf(4, h - 16, w - 4, h - 4, 4), iron, 3f, ink);
            }
            else
            {
                for (float y = 16; y <= h - 16; y += 20)
                {
                    c.Inked(IconCanvas.BoxSdf(8, y - 4, w - 8, y + 4, 3), iron, 2.5f, ink);
                    c.Fill(IconCanvas.LineSdf(12, y + 1.5f, w - 12, y + 1.5f, 2), ironLight);
                }
                c.Inked(IconCanvas.BoxSdf(4, 4, 16, h - 4, 4), iron, 3f, ink);
                c.Inked(IconCanvas.BoxSdf(w - 16, 4, w - 4, h - 4, 4), iron, 3f, ink);
            }
            float cx = w / 2f, cy = h / 2f;
            c.Inked(IconCanvas.BoxSdf(cx - 15, cy - 13, cx + 15, cy + 13, 4), new Color(0.16f, 0.13f, 0.12f), 3f, ink);
            c.Fill(IconCanvas.CircleSdf(cx, cy, 12), new Color(1f, 0.25f, 0.15f, 0.35f));
            c.Inked(IconCanvas.CircleSdf(cx, cy, 6.5f), new Color(1f, 0.28f, 0.16f), 2f, ink);
            c.Fill(IconCanvas.CircleSdf(cx - 2, cy + 2, 2.2f), new Color(1f, 0.85f, 0.7f));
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
            var borderSr = border.AddComponent<SpriteRenderer>();
            Sprite frame = LoadUiSprite("UI_Frame", new Vector4(120, 120, 120, 120));
            if (frame != null)
            {
                // Painted iron frame, 9-sliced; drawn at 0.3 scale so its 1.2-unit borders read as ~0.36.
                const float k = 0.3f;
                border.transform.localScale = new Vector3(k, k, 1f);
                borderSr.sprite = frame;
                borderSr.drawMode = SpriteDrawMode.Sliced;
                borderSr.size = (size + new Vector2(0.6f, 0.6f)) / k;
                borderSr.sortingOrder = 1; // behind the body: only the rim shows
            }
            else
            {
                border.transform.localScale = new Vector3(size.x + 0.2f, size.y + 0.2f, 1f);
                borderSr.sprite = white;
                borderSr.color = new Color(0.55f, 0.45f, 0.3f);
                borderSr.sortingOrder = 1;
            }

            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(size.x, size.y, 1f);
            var bodySr = body.AddComponent<SpriteRenderer>();
            bodySr.sprite = white;
            bodySr.color = new Color(0.11f, 0.095f, 0.085f);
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
            tmp.rectTransform.sizeDelta = new Vector2(Mathf.Max(4f, size.x + 1f), 0.6f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = 3f;
            tmp.fontSizeMin = 1.6f;
            tmp.sortingOrder = 5;
            string key = name switch
            {
                "Console_Wires" => "minigame.wire_match.name",
                "Console_Valve" => "minigame.pressure_valve.name",
                "Console_Memory" => "minigame.memory_relay.name",
                "Console_Fuses" => "minigame.fuse_panel.name",
                "Console_Pipes" => "minigame.pipe_flow.name",
                "Console_Lamps" => "minigame.lamp_grid.name",
                _ => null
            };
            if (key != null)
            {
                Localize(tmp, key);
                Set(label.GetComponent<LocalizedText>(), "upperCase", true);
            }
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
            GameObject root = BuildConsoleShell(room, "Console_Wires", position, new Vector2(3.2f, 2.6f), "WIRES", out SpriteRenderer light);
            var game = root.AddComponent<WireMatchMiniGame>();
            Sprite circle = GetCircleSprite();
            const int pairs = 4;
            var parts = new MiniGamePart[pairs * 2];
            float[] ys = { 0.84f, 0.28f, -0.28f, -0.84f };
            for (int i = 0; i < pairs; i++)
            {
                parts[i] = CreatePart(root.transform, i, new Vector2(-1.1f, ys[i]), Vector2.one * 0.38f, circle, Color.white, $"Terminal_{i}");
                parts[pairs + i] = CreatePart(root.transform, pairs + i, new Vector2(1.1f, ys[i]), Vector2.one * 0.38f, circle, Color.gray, $"Socket_{i}");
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

            var pips = new SpriteRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                pips[i] = Quad($"Pip_{i}", root.transform, new Vector2(-0.6f + i * 0.4f, 0.95f), Vector2.one * 0.18f, Color.gray, 6);
                pips[i].sprite = circle;
            }

            MiniGamePart valve = CreatePart(root.transform, 0, new Vector2(0f, -0.5f), Vector2.one * 0.8f, circle, new Color(0.85f, 0.25f, 0.2f), "ValveWheel");

            Set(game, "needle", needle.transform);
            Set(game, "zone", zone);
            Set(game, "barHalfWidth", 1.2f);
            var so = new SerializedObject(game);
            SerializedProperty arr = so.FindProperty("progressPips");
            arr.arraySize = 4;
            for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = pips[i];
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

            // Curse-of-the-Dead-Gods style: one long, thin blood-red line across the top with an emblem
            // on the left end, the name small above it.
            var bar = new GameObject("BossBar", typeof(RectTransform));
            bar.transform.SetParent(canvasGo.transform, false);
            var rt = (RectTransform)bar.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(30f, -46f);
            rt.sizeDelta = new Vector2(1180f, 14f);
            bar.AddComponent<CanvasGroup>();
            Sprite white = GetWhiteSprite();

            Image shadow = CreateImage(bar.transform, "Shadow", white, new Color(0f, 0f, 0f, 0.55f), false);
            Stretch(shadow.rectTransform, -4f);
            Image bg = CreateImage(bar.transform, "Background", white, new Color(0.12f, 0.02f, 0.02f, 0.95f), false);
            Stretch(bg.rectTransform, 0f);
            Image chip = CreateImage(bar.transform, "Chip", white, new Color(1f, 0.85f, 0.7f), true);
            chip.type = Image.Type.Filled;
            chip.fillMethod = Image.FillMethod.Horizontal;
            Stretch(chip.rectTransform, 2f);
            Image fill = CreateImage(bar.transform, "Fill", white, new Color(0.72f, 0.06f, 0.07f), true);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(fill.rectTransform, 2f);
            Image shine = CreateImage(fill.transform, "Shine", white, new Color(1f, 0.45f, 0.4f, 0.55f), false);
            shine.rectTransform.anchorMin = new Vector2(0f, 1f);
            shine.rectTransform.anchorMax = new Vector2(1f, 1f);
            shine.rectTransform.pivot = new Vector2(0.5f, 1f);
            shine.rectTransform.sizeDelta = new Vector2(0f, 2f);
            shine.rectTransform.anchoredPosition = Vector2.zero;
            for (int i = 1; i < 4; i++)
            {
                Image notch = CreateImage(bar.transform, $"Notch_{i}", white, new Color(0f, 0f, 0f, 0.6f), false);
                notch.rectTransform.anchorMin = notch.rectTransform.anchorMax = new Vector2(i / 4f, 0.5f);
                notch.rectTransform.sizeDelta = new Vector2(2f, 14f);
            }
            Image rule = CreateImage(bar.transform, "GoldRule", white, new Color(0.75f, 0.5f, 0.2f, 0.7f), false);
            rule.rectTransform.anchorMin = new Vector2(0f, 0f);
            rule.rectTransform.anchorMax = new Vector2(1f, 0f);
            rule.rectTransform.pivot = new Vector2(0.5f, 1f);
            rule.rectTransform.sizeDelta = new Vector2(0f, 1f);
            rule.rectTransform.anchoredPosition = new Vector2(0f, -4f);

            // Gold bar frame (Art/AI/UI_BarFrame, 9-sliced) with its heart gem on top, outside the fill.
            Sprite barFrame = LoadUiSprite("UI_BarFrame", new Vector4(60, 34, 60, 40));
            if (barFrame != null)
            {
                rule.gameObject.SetActive(false);
                shadow.gameObject.SetActive(false);
                const float m = 2.4f; // pixels per canvas unit
                Image fr = CreateImage(bar.transform, "Frame", barFrame, Color.white, false);
                fr.type = Image.Type.Sliced;
                fr.pixelsPerUnitMultiplier = m;
                fr.raycastTarget = false;
                fr.rectTransform.anchorMin = Vector2.zero;
                fr.rectTransform.anchorMax = Vector2.one;
                fr.rectTransform.offsetMin = new Vector2(-53f / m, -32f / m);
                fr.rectTransform.offsetMax = new Vector2(54f / m, 37f / m);
                Sprite gem = LoadAiSprite("UI/Bar_Heart", 1f, new Vector2(0.5f, 1f));
                if (gem != null)
                {
                    Image g = CreateImage(bar.transform, "Gem", gem, Color.white, false);
                    g.raycastTarget = false;
                    g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                    g.rectTransform.pivot = new Vector2(0.5f, 1f);
                    g.rectTransform.sizeDelta = gem.rect.size / m;
                    g.rectTransform.anchoredPosition = new Vector2(0f, 37f / m);
                }
            }

            Sprite emblemSprite = LoadAiSprite("UI/Boss_Emblem", 1f, new Vector2(0.5f, 0.5f));
            Image emblem = CreateImage(bar.transform, "Emblem", emblemSprite != null ? emblemSprite : GetCircleSprite(),
                                       emblemSprite != null ? Color.white : new Color(0.7f, 0.08f, 0.06f), false);
            emblem.preserveAspect = true;
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            emblem.rectTransform.sizeDelta = new Vector2(64f, 64f);
            emblem.rectTransform.anchoredPosition = new Vector2(-30f, 0f);

            var nameGo = new GameObject("Name", typeof(RectTransform));
            nameGo.transform.SetParent(bar.transform, false);
            var nameRt = (RectTransform)nameGo.transform;
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0f, 0f);
            nameRt.anchoredPosition = new Vector2(14f, 4f);
            nameRt.sizeDelta = new Vector2(0f, 30f);
            var name = nameGo.AddComponent<TextMeshProUGUI>();
            name.fontSize = 22f;
            name.fontStyle = FontStyles.Bold;
            name.characterSpacing = 6f;
            name.alignment = TextAlignmentOptions.BottomLeft;
            name.color = new Color(1f, 0.82f, 0.7f);
            name.raycastTarget = false;

            var hud = bar.AddComponent<BossHealthBarHUD>();
            Set(hud, "channel", bossHealth);
            Set(hud, "fill", fill);
            Set(hud, "chip", chip);
            Set(hud, "nameLabel", name);
            Set(hud, "bossIntroChannel", AssetDatabase.LoadAssetAtPath<StringEventChannelSO>(DataEvents + "/BossIntro.asset"));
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
            Localize(title, "ui.reward.title");
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1400f, 70f));
            TextMeshProUGUI subtitle = CreateUiText(modalGo.transform, "Subtitle", "Choose one. Each skill uses its own key slot.", 26f, new Color(0.85f, 0.82f, 0.78f));
            Localize(subtitle, "ui.reward.subtitle");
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
            Localize(skip.GetComponentInChildren<TextMeshProUGUI>(), "ui.reward.skip");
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
            Localize(yes.GetComponentInChildren<TextMeshProUGUI>(), "ui.reward.replace");
            Anchor((RectTransform)yes.transform, new Vector2(0.5f, 0f), new Vector2(-150f, 50f), new Vector2(260f, 64f));
            Button back = CreateUiButton(box.transform, "BackButton", "Back", uiSprite, new Color(0.25f, 0.22f, 0.2f));
            Localize(back.GetComponentInChildren<TextMeshProUGUI>(), "ui.reward.back");
            Anchor((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(150f, 50f), new Vector2(260f, 64f));
            confirm.SetActive(false);

            var modal = modalGo.AddComponent<SkillRewardModal>();
            Set(modal, "openTrigger", a.SkillRewardRequested);
            Set(modal, "pool", Load<SkillPoolSO>(DataSkills + "/SkillPool.asset"));
            Set(modal, "runState", a.RunState);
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
            FontSetup.UseBody(desc); // readable body font for the rules text
            FontSetup.UseBody(desc);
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
                "Your blade hums with current. Swings much faster, hits slightly softer. (Room lightning on mini-game clear: coming soon.)",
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
            item.Icon = IconOrAi(icon, $"{IconsDir}/{icon}.png");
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
            dash.Icon = IconOrAi("Skill_MirrorDash", IconsDir + "/Skill_MirrorDash.png");
            dash.Description = "Dash in your move direction. A mirror decoy stays behind and draws enemy aggro for 2s.";
            dash.Slot = SkillSlot.Mobility;
            dash.Cooldown = 2.5f;
            dash.TargetRegistry = Load<Core.Targeting.TargetRegistrySO>(DataRun + "/TargetRegistry.asset");
            EditorUtility.SetDirty(dash);

            var emp = GetOrCreate<EmpStunSkill>(DataSkills, "Skill_EMP");
            emp.SkillName = "EMP Blast";
            emp.Icon = IconOrAi("Skill_EMP", IconsDir + "/Skill_EMP.png");
            emp.Description = "Stuns every enemy within 3m for 2.5s.";
            emp.Slot = SkillSlot.Control;
            emp.Cooldown = 6f;
            emp.TargetMask = enemies;
            emp.RingSprite = GetRingSprite();
            emp.CameraShake = shake;
            EditorUtility.SetDirty(emp);

            var cable = GetOrCreate<SteelCableSkill>(DataSkills, "Skill_SteelCable");
            cable.SkillName = "Steel Cable";
            cable.Icon = IconOrAi("Skill_SteelCable", IconsDir + "/Skill_SteelCable.png");
            cable.Description = "Hooks the first enemy in your facing direction and yanks it. Slamming it into a wall deals bonus damage.";
            cable.Slot = SkillSlot.Utility;
            cable.Cooldown = 4f;
            cable.HitMask = enemies | obstacles;
            cable.WallMask = obstacles;
            cable.LineMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);
            EditorUtility.SetDirty(cable);

            // Practice / tutorial targets never hurt the player.
            Define("Enemy_PracticeDummy", "practice_dummy", "Assets/Sprites/enemy_chaser.png", new Color(0.6f, 0.75f, 0.9f), 1.1f, 0.38f,
                   hp: 300f, speed: 1f, accel: 10f, resist: 0f, contact: 0f, knock: 0f,
                   Load<ChaserBehaviourSO>(DataEnemies + "/Behaviour_Chaser.asset"), null, null);
        }

        // =============================================================== practice room (-1)

        private static string BuildPracticeScene()
        {
            string path = ScenesDir + "/Floor_M1_Practice.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Assets a = CreateAssets();
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsEnemies + "/Enemy.prefab");

            Transform systems = new GameObject("--- Systems").transform;
            Transform environment = new GameObject("--- Environment").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform pickups = new GameObject("--- Pickups").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;
            AudioSetup.AddSceneAmbience(systems, SoundId.MusicExplore);

            BuildArena(environment, 10f, 6f);
            AddGlobalLight(environment);
            CreateRock(environment, new Vector2(8f, -4f));
            CreateRock(environment, new Vector2(-8f, -4.2f));
            BuildReturnDoor(environment, new Vector2(-7f, 4.9f), a);

            var sign = new GameObject("Sign");
            sign.transform.SetParent(environment, false);
            sign.transform.position = new Vector2(0f, 5.2f);
            var signText = sign.AddComponent<TextMeshPro>();
            signText.text = "PRACTICE RANGE  -1";
            Localize(signText, "room.practice");
            signText.fontSize = 6f;
            signText.alignment = TextAlignmentOptions.Center;
            signText.color = new Color(1f, 0.8f, 0.45f, 0.8f);
            signText.rectTransform.sizeDelta = new Vector2(10f, 1.2f);
            signText.sortingOrder = -5;

            GameObject player = BuildPlayer(actors, a);
            player.transform.position = new Vector2(0f, -2.6f);
            BuildCamera(cameras, a, player.transform);
            BuildHud(ui, a);
            BuildPolishUi(ui, a, withSummary: true);
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null) BuildEventSystem(systems);

            var numbers = new GameObject("DamageNumberSpawner").AddComponent<DamageNumberSpawner>();
            numbers.transform.SetParent(systems, false);
            Set(numbers, "channel", a.DamageNumbers);

            // Items on the floor
            CreateItemPickup(pickups, Load<ItemData>(DataItems + "/Item_MagicCloak.asset"), new Vector2(-3f, -3.5f));
            CreateItemPickup(pickups, Load<ItemData>(DataItems + "/Item_OverchargedBattery.asset"), new Vector2(0f, -3.5f));
            CreateItemPickup(pickups, Load<ItemData>(DataItems + "/Item_BrokenWatch.asset"), new Vector2(3f, -3.5f));
            CreatePickup<HealthPickup>(pickups, "Pickup_Heal", new Vector2(7.5f, -1.5f), new Color(0.5f, 1f, 0.5f));

            // Harmless dummies (no contact damage, no shots) that come back after dying.
            var dummy = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_PracticeDummy.asset");
            var respawnGo = new GameObject("Dummies");
            respawnGo.transform.SetParent(actors, false);
            var dummyPoints = new List<Transform>();
            foreach (Vector2 pos in new[] { new Vector2(-7f, -1f), new Vector2(7f, -1f), new Vector2(-4f, -0.6f), new Vector2(4f, -0.6f) })
            {
                var point = new GameObject("Point").transform;
                point.SetParent(respawnGo.transform, false);
                point.position = pos;
                dummyPoints.Add(point);
            }
            var respawner = respawnGo.AddComponent<DummyRespawner>();
            Set(respawner, "enemyPrefab", enemyPrefab.GetComponent<EnemyBase>());
            Set(respawner, "definition", dummy);
            Set(respawner, "targets", a.TargetRegistry);
            SetArray(respawner, "points", dummyPoints.ToArray());

            // Weapon rack: every weapon, take any of them as often as you like.
            BuildWeaponRack(environment, new Vector2(0f, 2.9f));
            AddTutorialSign(environment, "tut.practice", "Touch a weapon to take it; swap any time. The dummies never fight back.",
                            new Vector2(0f, 4.3f), 12f);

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

        /// <summary>When set, the next build remakes only these scenes (names without .unity); assets are always refreshed.</summary>
        internal static HashSet<string> OnlyScenes;

        /// <summary>Rebuild just some scenes: <c>ProjectSetup.BuildScenes("ElevatorHub", "Floor_01")</c>.</summary>
        internal static void BuildScenes(params string[] names)
        {
            OnlyScenes = new HashSet<string>(names);
            BuildAll();
        }

        /// <summary>Set to rebuild MainMenu on the next Build All (otherwise the tuned scene is kept).</summary>
        internal static bool RebuildMainMenu;

        /// <summary>Set to rebuild ElevatorHub on the next Build All (otherwise the tuned scene is kept).</summary>
        internal static bool RebuildHub;

        [MenuItem("Elevator/Setup/Rebuild Main Menu Scene")]
        private static void RebuildMainMenuMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild main menu", "Replace MainMenu.unity with a freshly built one? Hand-made changes in it are lost.", "Rebuild", "Cancel")) return;
            RebuildMainMenu = true;
            BuildAll();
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
            global.intensity = 0.8f;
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

            // ---------------- the elevator (painted entrance + operator + gate, all sprite sheets)
            // Behind the menu: a few of the floor's painted rooms side by side, blurred (Art/AI/UI/Menu_Rooms).
            Sprite roomsBg = LoadAiSprite("UI/Menu_Rooms", cam.orthographicSize * 2.06f, new Vector2(0.5f, 0.5f));
            if (roomsBg != null)
            {
                var bd = new GameObject("Menu_Rooms");
                bd.transform.SetParent(world, false);
                var bdr = bd.AddComponent<SpriteRenderer>();
                bdr.sprite = roomsBg;
                bdr.sortingOrder = -500;
                global.intensity = 1f;
                global.color = Color.white;
            }
            Sprite board = LoadAiSprite("UI/Menu_Backdrop", 1f, new Vector2(0.5f, 0.5f));
            bool painted = board != null;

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
            if (painted)
            {
                // The striped board, centred and not covering the screen; the buttons sit on its paper.
                Anchor(panel, new Vector2(0.5f, 0.5f), new Vector2(-58f, -13f), new Vector2(1140f, 1140f * board.rect.height / board.rect.width));
            }
            else Anchor(panel, new Vector2(0f, 0.5f), new Vector2(180f, 0f), new Vector2(560f, 900f));
            var panelGroup = panelGo.AddComponent<CanvasGroup>();
            var panelOuter = panelGo.AddComponent<Image>();
            panelOuter.sprite = uiSprite; panelOuter.type = Image.Type.Sliced; panelOuter.color = new Color(0.42f, 0.29f, 0.18f);
            if (painted)
            {
                // The board leans 5 degrees; everything on it stays level with the screen.
                panelOuter.sprite = null;
                panelOuter.color = new Color(0f, 0f, 0f, 0f);
                Image boardImg = CreateImage(panel, "Board", board, Color.white, false);
                boardImg.type = Image.Type.Simple;
                boardImg.raycastTarget = false;
                // The board reaches a little past the panel (as tuned by hand), set slightly low.
                boardImg.rectTransform.anchorMin = Vector2.zero;
                boardImg.rectTransform.anchorMax = Vector2.one;
                boardImg.rectTransform.offsetMin = new Vector2(-76f, -66f);
                boardImg.rectTransform.offsetMax = new Vector2(76f, 20f);
                boardImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -5f);
                boardImg.transform.SetAsFirstSibling();
                panel.localScale = Vector3.one * 1.25f;
            }
            if (!painted)
            {
                Image panelInner = CreateImage(panel, "Inner", uiSprite, new Color(0.16f, 0.13f, 0.11f), false);
                Stretch(panelInner.rectTransform, 14f);
                panelInner.raycastTarget = false;
                AddRivets(panel, knob, 22f, new Color(0.55f, 0.42f, 0.3f));
            }
            // decorative wires out of the panel edges
            Color[] wireColors = { new Color(0.6f, 0.2f, 0.15f), new Color(0.2f, 0.4f, 0.6f), new Color(0.6f, 0.55f, 0.2f), new Color(0.3f, 0.5f, 0.3f) };
            for (int i = 0; i < (painted ? 0 : 6); i++)
            {
                Image w = CreateImage(panel, $"Wire_{i}", uiSprite, wireColors[i % wireColors.Length] * 0.8f, false);
                w.raycastTarget = false;
                bool leftSide = i % 2 == 0;
                Anchor(w.rectTransform, new Vector2(leftSide ? 0f : 1f, 0.5f), new Vector2(leftSide ? -40f : 40f, 260f - i * 95f), new Vector2(110f, 6f));
                w.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (leftSide ? 1 : -1) * (10f + i * 4f));
                w.transform.SetAsFirstSibling();
            }

            // Title: the painted GOING UP (WITHOUT YOU)! logo (falls back to a text plate when the art is missing).
            Sprite logo = painted ? null : LoadAiSprite("UI/Logo", 1f, new Vector2(0.5f, 0.5f));
            Sprite banner = painted ? LoadAiSprite("UI/Menu_Banner", 1f, new Vector2(0.5f, 0.5f)) : null;
            float buttonTop = -260f;
            if (banner != null)
            {
                // Purple banner over the board's top edge with GOING UP bowed along it.
                Image bannerImg = CreateImage(panel, "Banner", banner, Color.white, false);
                bannerImg.type = Image.Type.Simple;
                bannerImg.raycastTarget = false;
                float bw = 634f, bh = bw * banner.rect.height / banner.rect.width;
                Anchor(bannerImg.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(bw, bh));
                bannerImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                bannerImg.rectTransform.anchoredPosition = new Vector2(0f, -179f);
                // Marquee-bulb gold on the purple cloth, inked with a deep plum outline.
                // Cream letters on the purple cloth (as in the reference), large and airy, thin plum edge.
                TextMeshProUGUI bannerText = CreateUiText(bannerImg.transform, "Title", "GOING UP", 91f, new Color(0.91f, 0.83f, 0.65f));
                bannerText.enableAutoSizing = false;
                bannerText.fontStyle = FontStyles.Normal;
                bannerText.characterSpacing = 14f;
                RectTransform btr = bannerText.rectTransform;
                btr.anchorMin = new Vector2(0f, 0.42f);
                btr.anchorMax = new Vector2(1f, 1f);
                btr.offsetMin = new Vector2(30f, 0f);
                btr.offsetMax = new Vector2(-30f, -4f);
                bannerText.gameObject.AddComponent<ArcText>();
                Set(bannerText.GetComponent<ArcText>(), "radius", 430f);
                buttonTop = -167f; // first label just under the ribbon tips, as in the user's layout
            }
            else if (logo != null)
            {
                Image logoImg = CreateImage(panel, "Logo", logo, Color.white, false);
                logoImg.type = Image.Type.Simple;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
                Anchor(logoImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(480f, 330f));
                logoImg.rectTransform.pivot = new Vector2(0.5f, 1f);
                logoImg.rectTransform.anchoredPosition = new Vector2(0f, -22f);
                buttonTop = -398f;

                // Purple ribbon brackets either side of the title (Art/AI/UI/Menu_Headline is the left half).
                Sprite headline = LoadAiSprite("UI/Menu_Headline", 1f, new Vector2(0.5f, 0.5f));
                if (headline != null)
                {
                    float h = 300f, w = h * headline.rect.width / headline.rect.height;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Image br = CreateImage(panel, side < 0 ? "Headline_L" : "Headline_R", headline, Color.white, false);
                        br.type = Image.Type.Simple;
                        br.raycastTarget = false;
                        Anchor(br.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(w, h));
                        br.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                        br.rectTransform.anchoredPosition = new Vector2(side * (225f + w * 0.5f - 25f), -22f - 165f);
                        br.rectTransform.localScale = new Vector3(-side, 1f, 1f);
                        br.transform.SetSiblingIndex(logoImg.transform.GetSiblingIndex());
                    }
                }
            }
            else
            {
                Image titlePlate = CreateImage(panel, "Title_Plate", uiSprite, new Color(0.3f, 0.2f, 0.13f), false);
                Anchor(titlePlate.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(480f, 130f));
                titlePlate.rectTransform.pivot = new Vector2(0.5f, 1f);
                titlePlate.rectTransform.anchoredPosition = new Vector2(0f, -40f);
                TextMeshProUGUI title = CreateUiText(titlePlate.transform, "Title", "GOING UP\n<size=60%>(WITHOUT YOU)!</size>", 56f, Amber * 1.15f);
                Stretch(title.rectTransform, 6f);
                title.fontStyle = FontStyles.Bold;
                title.outlineWidth = 0.18f;
                title.outlineColor = new Color32(60, 20, 5, 255);
            }

            Sprite buttonPlate = LoadAiSprite("UI/Menu_Button", 1f, new Vector2(0.5f, 0.5f));
            MenuButtonView MakeButton(string name, string text, string key, float y)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(panel, false);
                Anchor((RectTransform)go.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), painted ? new Vector2(452f, 100f) : new Vector2(430f, 104f));
                var plate = go.AddComponent<Image>();
                if (buttonPlate != null)
                {
                    plate.sprite = buttonPlate;
                    plate.type = Image.Type.Simple;
                    plate.preserveAspect = false;
                }
                else
                {
                    plate.sprite = uiSprite; plate.type = Image.Type.Sliced; plate.color = new Color(0.4f, 0.28f, 0.18f);
                }
                var button = go.AddComponent<Button>();
                button.targetGraphic = plate;
                var colors = button.colors;
                colors.normalColor = Color.white; colors.highlightedColor = Color.white;
                colors.pressedColor = new Color(0.85f, 0.8f, 0.75f); colors.disabledColor = new Color(0.6f, 0.6f, 0.6f);
                button.colors = colors;

                TextMeshProUGUI label = CreateUiText(go.transform, "Label", text, 42f, new Color(0.86f, 0.78f, 0.66f));
                Stretch(label.rectTransform, 0f);
                label.rectTransform.offsetMin = new Vector2(40f, 8f);
                label.rectTransform.offsetMax = new Vector2(-40f, -8f);
                label.fontStyle = painted ? FontStyles.Normal : FontStyles.Bold;
                label.outlineWidth = 0.15f;
                label.outlineColor = new Color32(30, 15, 5, 255);
                Localize(label, key);
                if (painted)
                {
                    plate.color = new Color(1f, 1f, 1f, 0f); // no button backgrounds for now: ink on the board
                    label.fontSize = 54f;
                    label.characterSpacing = 4f;
                }

                var view = go.AddComponent<MenuButtonView>();
                Set(view, "plate", plate);
                Set(view, "label", label);
                if (painted && buttonPlate != null)
                {
                    // Dark ink on the paper plate.
                    label.outlineWidth = 0f;
                    Set(view, "labelIdle", new Color(0.22f, 0.1f, 0.1f));
                    Set(view, "labelHot", new Color(0.55f, 0.08f, 0.1f));
                    Set(view, "labelDisabled", new Color(0.45f, 0.4f, 0.36f));
                    Set(view, "plateIdle", new Color(1f, 1f, 1f, 0f));
                    Set(view, "plateHot", new Color(1f, 1f, 1f, 0f));
                    Set(view, "plateOff", new Color(1f, 1f, 1f, 0f));
                }
                AudioSetup.SetCue(view, "hoverSound", SoundId.UiHover);
                AudioSetup.SetCue(view, "pressSound", SoundId.UiClick);
                return view;
            }
            float step = painted ? 116f : logo != null ? 118f : 140f;
            MenuButtonView play = MakeButton("Button_Play", "PLAY", "ui.menu.play", buttonTop);
            MenuButtonView archive = MakeButton("Button_Archive", "ARCHIVE", "ui.menu.archive", buttonTop - step);
            MenuButtonView settings = MakeButton("Button_Settings", "OPTIONS", "ui.menu.options", buttonTop - step * 2f);
            MenuButtonView quit = MakeButton("Button_Quit", "QUIT", "ui.menu.quit", buttonTop - step * 3f);

            if (painted) BuildMenuWanderers((RectTransform)canvasGo.transform); // over the board, under every panel
            OptionsPanel optionsPanel = BuildOptionsPanel(canvasGo.transform, a, uiSprite);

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

            CutscenePlayer cutscene = BuildCutscenePlayer(ui);
            BuildEventSystem(systems);
            AudioSetup.AddSceneAmbience(systems, SoundId.MusicMenu);

            // ---------------- controller
            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            controller.transform.SetParent(systems, false);
            Set(controller, "playButton", play);
            Set(controller, "archiveButton", archive);
            Set(controller, "compendium", archivePanel);
            Set(controller, "settingsButton", settings);
            Set(controller, "quitButton", quit);
            Set(controller, "controlPanel", panel);
            Set(controller, "controlPanelGroup", panelGroup);
            Set(controller, "blackout", black);
            Set(controller, "options", optionsPanel);
            Set(controller, "cutscenePlayer", cutscene);
            Set(controller, "introCutscene", CreateCutscenes());
            Set(controller, "menuCamera", cam);
            Set(controller, "panelHiddenOffsetX", -1700f); // centred board slides fully off the left edge
            Set(controller, "saveService", a.SaveService);
            Set(controller, "playRequested", Load<VoidEventChannelSO>(DataEvents + "/HubRequested.asset"));
            AudioSetup.SetCue(controller, "uiClickSound", SoundId.UiClick);
            AudioSetup.SetCue(controller, "dingSound", SoundId.ElevatorDing);
            AudioSetup.SetCue(controller, "grateDoorSound", SoundId.GrateDoor);
            AudioSetup.SetCue(controller, "rumbleSound", SoundId.ElevatorRumble);
            AudioSetup.SetCue(controller, "powerDownSound", SoundId.PowerDown);

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        /// <summary>The floor's enemies strolling around behind the menu board.</summary>
        /// <summary>The floor's enemies strolling in the screen corners, over the menu board.</summary>
        private static void BuildMenuWanderers(RectTransform canvas)
        {
            var rootGo = new GameObject("Menu_Wanderers", typeof(RectTransform));
            rootGo.transform.SetParent(canvas, false);
            Stretch((RectTransform)rootGo.transform, 0f);
            (string def, int corner, bool hops, Vector2 speed)[] cast =
            {
                ("Enemy_Blingo", 0, false, new Vector2(170f, 260f)),
                ("Enemy_Bigshot", 1, true, new Vector2(70f, 120f)),
                ("Enemy_Screwball", 2, true, new Vector2(45f, 70f)),
                ("Enemy_Bigshot", 3, true, new Vector2(70f, 120f)),
                ("Enemy_Blingo", 3, false, new Vector2(170f, 260f)),
            };
            const float unitsToCanvas = 108f; // the menu camera shows 10 world units over 1080
            int n = 0;
            foreach (var (defName, corner, hops, speed) in cast)
            {
                var def = Load<EnemyDefinitionSO>($"{DataEnemies}/{defName}.asset");
                if (def == null || def.Sprite == null) continue;
                var go = new GameObject(defName.Replace("Enemy_", "") + "_" + n++, typeof(RectTransform));
                go.transform.SetParent(rootGo.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                float h = def.Sprite.bounds.size.y * def.Scale * unitsToCanvas;
                rt.sizeDelta = new Vector2(h * def.Sprite.rect.width / def.Sprite.rect.height, h);
                var img = go.AddComponent<Image>();
                img.sprite = def.Sprite;
                img.color = def.Tint;
                img.raycastTarget = false;
                var w = go.AddComponent<MenuWanderer>();
                Set(w, "startCorner", corner);
                Set(w, "hops", hops);
                Set(w, "speedRange", speed);
                if (def.SpriteUp != null) Set(w, "up", def.SpriteUp);
                if (def.SpriteDown != null) Set(w, "down", def.SpriteDown);
            }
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
