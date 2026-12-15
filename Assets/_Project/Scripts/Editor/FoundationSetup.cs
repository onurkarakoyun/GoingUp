using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Core.Save;
using Elevator.Core.Targeting;
using UnityEngine.Rendering.Universal;
using Elevator.Input;
using Elevator.Items;
using Elevator.Skills;
using Elevator.Player;
using Elevator.Save;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Idempotent setup for Milestone 1: creates data assets, the tear prefab,
    /// the Bootstrap scene and a player sandbox scene. Safe to run repeatedly.
    /// </summary>
    internal static class FoundationSetup
    {
        internal const string Root = "Assets/_Project";
        internal const string DataEvents = Root + "/Data/Events";
        internal const string DataPlayer = Root + "/Data/Player";
        internal const string DataCombat = Root + "/Data/Combat";
        internal const string DataInput = Root + "/Data/Input";
        internal const string DataRun = Root + "/Data/Run";
        internal const string DataGameFlow = Root + "/Data/GameFlow";
        internal const string DataItems = Root + "/Data/Items";
        internal const string DataSkills = Root + "/Data/Skills";
        internal const string PrefabsDir = Root + "/Prefabs/Combat";
        internal const string ScenesDir = Root + "/Scenes";

        internal const string ObstaclesLayer = "Obstacles";
        /// <summary>Drawn size of the player (body, face star, shadow); the collider keeps its size.</summary>
        internal const float PlayerScale = 1.5f;
        internal const string InteractableLayer = "Interactable";

        /// <summary>Milestone 1 only. Superseded by ProjectSetup.BuildAll (menu: Elevator/Setup).</summary>
        internal static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Start from an empty scene so the scenes we overwrite are not open.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureLayer(ObstaclesLayer);
            EnsureLayer(InteractableLayer);
            EnsureFolders();

            var a = CreateAssets();
            CreateTearPrefab(a.TearData);
            AssetDatabase.SaveAssets();

            // The sandbox is built additively: NewScene(Single) unloads "unused" assets,
            // which would destroy the asset references the builders assign.
            string bootstrapPath = CreateBootstrapScene();
            string sandboxPath = CreateSandboxScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(bootstrapPath, true),
                new EditorBuildSettingsScene(sandboxPath, true)
            };

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(sandboxPath, OpenSceneMode.Single);
            Debug.Log("[Elevator] Milestone 1 setup complete. Open Sandbox_Player and press Play.");
        }

        // ------------------------------------------------------------------ assets

        /// <summary>Hand height above the player origin (feet pivot) for the Art/AI body.</summary>
        private const float HandHeight = 0.28f;

        internal sealed class Assets
        {
            public HealthChangedChannelSO PlayerHealthChanged;
            public DamageNumberChannelSO DamageNumbers;
            public CameraShakeChannelSO CameraShake;
            public VoidEventChannelSO PlayerDied;
            public VoidEventChannelSO StartRunRequested;
            public IntEventChannelSO EnterFloorRequested;
            public VoidEventChannelSO MiniBossDefeated;
            public VoidEventChannelSO EscapeTriggered;
            public VoidEventChannelSO SkillRewardRequested;
            public FloatEventChannelSO EscapeTimeLeft;
            public Elevator.Core.Map.MapEventChannelSO MapEvents;
            public VoidEventChannelSO ReachedElevator;
            public VoidEventChannelSO FinalBossDefeated;
            public GameStateChannelSO GameStateChanged;
            public PlayerStatsSO PlayerStats;
            public InputReaderSO InputReader;
            public ProjectileDataSO TearData;
            public RunStateSO RunState;
            public JsonSaveServiceSO SaveService;
            public GameFlowConfigSO GameFlowConfig;
            public TargetRegistrySO TargetRegistry;
            public VoidEventChannelSO EnemyDied;
            public ItemCollectedChannelSO ItemCollected;
            public StatsChangedChannelSO StatsChanged;
            public ItemDatabaseSO ItemDatabase;
            public SkillLoadoutStateSO SkillLoadout;
            public StringEventChannelSO BossIntro;
            public WeaponHudChannelSO WeaponHud;
            public Elevator.Core.GameFlow.RunSummaryChannelSO RunSummary;
            public VoidEventChannelSO HomeRequested;
            public VoidEventChannelSO ElevatorRequested;
            public VoidEventChannelSO RunEndContinue;
        }

        internal static Assets CreateAssets()
        {
            var a = new Assets
            {
                PlayerHealthChanged = GetOrCreate<HealthChangedChannelSO>(DataEvents, "PlayerHealthChanged"),
                DamageNumbers = GetOrCreate<DamageNumberChannelSO>(DataEvents, "DamageNumbers"),
                CameraShake = GetOrCreate<CameraShakeChannelSO>(DataEvents, "CameraShake"),
                PlayerDied = GetOrCreate<VoidEventChannelSO>(DataEvents, "PlayerDied"),
                StartRunRequested = GetOrCreate<VoidEventChannelSO>(DataEvents, "StartRunRequested"),
                EnterFloorRequested = GetOrCreate<IntEventChannelSO>(DataEvents, "EnterFloorRequested"),
                MiniBossDefeated = GetOrCreate<VoidEventChannelSO>(DataEvents, "MiniBossDefeated"),
                EscapeTriggered = GetOrCreate<VoidEventChannelSO>(DataEvents, "EscapeTriggered"),
                SkillRewardRequested = GetOrCreate<VoidEventChannelSO>(DataEvents, "SkillRewardRequested"),
                EscapeTimeLeft = GetOrCreate<FloatEventChannelSO>(DataEvents, "EscapeTimeLeft"),
                MapEvents = GetOrCreate<Elevator.Core.Map.MapEventChannelSO>(DataEvents, "MapEvents"),
                ReachedElevator = GetOrCreate<VoidEventChannelSO>(DataEvents, "ReachedElevator"),
                FinalBossDefeated = GetOrCreate<VoidEventChannelSO>(DataEvents, "FinalBossDefeated"),
                GameStateChanged = GetOrCreate<GameStateChannelSO>(DataEvents, "GameStateChanged"),
                PlayerStats = GetOrCreate<PlayerStatsSO>(DataPlayer, "PlayerStats"),
                InputReader = GetOrCreate<InputReaderSO>(DataInput, "InputReader"),
                TearData = GetOrCreate<ProjectileDataSO>(DataCombat, "TearData"),
                RunState = GetOrCreate<RunStateSO>(DataRun, "RunState"),
                SaveService = GetOrCreate<JsonSaveServiceSO>(DataRun, "JsonSaveService"),
                GameFlowConfig = GetOrCreate<GameFlowConfigSO>(DataGameFlow, "GameFlowConfig"),
                TargetRegistry = GetOrCreate<TargetRegistrySO>(DataRun, "TargetRegistry"),
                EnemyDied = GetOrCreate<VoidEventChannelSO>(DataEvents, "EnemyDied"),
                ItemCollected = GetOrCreate<ItemCollectedChannelSO>(DataEvents, "ItemCollected"),
                StatsChanged = GetOrCreate<StatsChangedChannelSO>(DataEvents, "PlayerStatsChanged"),
                ItemDatabase = GetOrCreate<ItemDatabaseSO>(DataItems, "ItemDatabase"),
                SkillLoadout = GetOrCreate<SkillLoadoutStateSO>(DataSkills, "SkillLoadoutState"),
                BossIntro = GetOrCreate<StringEventChannelSO>(DataEvents, "BossIntro"),
                WeaponHud = GetOrCreate<WeaponHudChannelSO>(DataEvents, "WeaponHud"),
                RunSummary = GetOrCreate<Elevator.Core.GameFlow.RunSummaryChannelSO>(DataEvents, "RunSummary"),
                HomeRequested = GetOrCreate<VoidEventChannelSO>(DataEvents, "HomeRequested"),
                ElevatorRequested = GetOrCreate<VoidEventChannelSO>(DataEvents, "ElevatorRequested"),
                RunEndContinue = GetOrCreate<VoidEventChannelSO>(DataEvents, "RunEndContinue")
            };

            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/Input/GameControls.inputactions");
            if (controls == null) Debug.LogError("[Elevator] GameControls.inputactions not found.");
            Set(a.InputReader, "actions", controls);

            a.TearData.ObstacleMask = LayerMask.GetMask("Default", ObstaclesLayer);
            EditorUtility.SetDirty(a.TearData);

            return a;
        }

        internal static void ConfigureGameFlow(GameFlowConfigSO config)
        {
            var so = new SerializedObject(config);
            SerializedProperty floors = so.FindProperty("floors");
            if (floors.arraySize == 0)
            {
                var entries = new List<(int, string)>
                {
                    (-2, "Floor_M2_Tutorial"),
                    (1, "Floor_01"), (2, "Floor_02"), (3, "Floor_03"), (4, "Floor_04"), (5, "Floor_05_Boss")
                };
                floors.arraySize = entries.Count;
                for (int i = 0; i < entries.Count; i++)
                {
                    SerializedProperty e = floors.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("FloorNumber").intValue = entries[i].Item1;
                    e.FindPropertyRelative("SceneName").stringValue = entries[i].Item2;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateTearPrefab(ProjectileDataSO data)
        {
            string path = PrefabsDir + "/Tear.prefab";
            var go = new GameObject("Tear");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadSprite("Assets/_Project/Art/Basic/tear_projectile.png");
                sr.sortingOrder = 20;
                go.transform.localScale = Vector3.one * 0.6f;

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
        }

        // ------------------------------------------------------------------ scenes

        internal static string CreateBootstrapScene()
        {
            // Builds into the empty scene opened by Run(). Saving it first makes the
            // following additive scene creation legal.
            string path = ScenesDir + "/Bootstrap.unity";
            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, path);
            Assets a = CreateAssets();

            var flow = new GameObject("GameFlowController").AddComponent<GameFlowController>();
            Set(flow, "config", a.GameFlowConfig);
            Set(flow, "saveService", a.SaveService);
            Set(flow, "runState", a.RunState);
            Set(flow, "startRunRequested", a.StartRunRequested);
            Set(flow, "enterFloorRequested", a.EnterFloorRequested);
            Set(flow, "escapeTriggered", a.EscapeTriggered);
            Set(flow, "reachedElevator", a.ReachedElevator);
            Set(flow, "finalBossDefeated", a.FinalBossDefeated);
            Set(flow, "playerDied", a.PlayerDied);
            Set(flow, "gameStateChanged", a.GameStateChanged);

            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        internal static string CreateSandboxScene()
        {
            string path = ScenesDir + "/Sandbox_Player.unity";
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Assets a = CreateAssets();

            Transform systems = new GameObject("--- Systems").transform;
            Transform environment = new GameObject("--- Environment").transform;
            Transform actors = new GameObject("--- Actors").transform;
            Transform cameras = new GameObject("--- Cameras").transform;
            Transform ui = new GameObject("--- UI").transform;

            BuildArena(environment);
            AddGlobalLight(environment);
            GameObject player = BuildPlayer(actors, a);
            BuildCamera(cameras, a, player.transform);
            BuildTestProps(actors, a);
            BuildHud(ui, a);

            var spawner = new GameObject("DamageNumberSpawner").AddComponent<DamageNumberSpawner>();
            spawner.transform.SetParent(systems, false);
            Set(spawner, "channel", a.DamageNumbers);
            AudioSetup.AddSceneAmbience(systems, SoundId.None);

            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
            return path;
        }

        internal static void BuildArena(Transform parent, float halfW = 9f, float halfH = 5f)
        {
            const float thickness = 1f;

            var floor = new GameObject("Floor");
            floor.transform.SetParent(parent, false);
            var floorSr = floor.AddComponent<SpriteRenderer>();
            floorSr.sprite = LoadSprite("Assets/_Project/Art/Basic/isaac_dungeon_floor.png");
            floorSr.sortingOrder = -100;
            FitSprite(floorSr, halfW * 2f, halfH * 2f);

            int obstacles = LayerMask.NameToLayer(ObstaclesLayer);
            Sprite wallSprite = LoadSprite("Assets/_Project/Art/Basic/dungeon_wall.png");
            CreateWall(parent, "Wall_Top", new Vector2(0f, halfH + thickness / 2f), new Vector2(halfW * 2f + thickness * 2f, thickness), obstacles, wallSprite);
            CreateWall(parent, "Wall_Bottom", new Vector2(0f, -halfH - thickness / 2f), new Vector2(halfW * 2f + thickness * 2f, thickness), obstacles, wallSprite);
            CreateWall(parent, "Wall_Left", new Vector2(-halfW - thickness / 2f, 0f), new Vector2(thickness, halfH * 2f), obstacles, wallSprite);
            CreateWall(parent, "Wall_Right", new Vector2(halfW + thickness / 2f, 0f), new Vector2(thickness, halfH * 2f), obstacles, wallSprite);
        }

        internal static void CreateWall(Transform parent, string name, Vector2 position, Vector2 size, int layer, Sprite sprite)
        {
            var wall = new GameObject(name) { layer = layer };
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.55f, 0.5f, 0.45f);
            sr.sortingOrder = -50;
            FitSprite(sr, size.x, size.y);

            var col = wall.AddComponent<BoxCollider2D>();
            // Collider is in local space; compensate for the visual scale.
            Vector3 s = wall.transform.localScale;
            col.size = new Vector2(size.x / s.x, size.y / s.y);
        }

        /// <summary>Star on the face: follows the face per body frame (Art/Player_Face.txt), hidden from behind.</summary>
        private static void AddFaceStar(GameObject player, SpriteRenderer body, PlayerArt.Sprites art)
        {
            string table = ProjectSetup.ArtPath("Player_Face", ".txt");
            if (art.Star == null || art.Star.Length == 0 || !System.IO.File.Exists(table)) return;
            var byName = new System.Collections.Generic.Dictionary<string, Sprite>();
            foreach (Sprite[] set in new[] { new[] { art.Down, art.Up, art.Side }, art.WalkDown, art.WalkUp, art.WalkSide, art.IdleDown, art.IdleUp, art.IdleSide, art.AtkDown, art.AtkSideA, art.AtkSideB })
                if (set != null) foreach (Sprite s in set) if (s != null) byName[s.name] = s;
            var keys = new System.Collections.Generic.List<Sprite>();
            var offs = new System.Collections.Generic.List<Vector2>();
            foreach (string line in System.IO.File.ReadAllLines(table))
            {
                string[] p = line.Split(' ');
                if (p.Length < 3) continue;
                // Weapon-drawn swings (Guardian_Atk*) aren't in the player's sets: load them by name.
                if (!byName.TryGetValue(p[0], out Sprite s)) s = AssetDatabase.LoadAssetAtPath<Sprite>(ProjectSetup.ArtPath(p[0], ".png"));
                if (s == null) continue;
                float px = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
                float py = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
                // Table is in pixels from the top-left of the 512 canvas; offsets are units from the pivot.
                float ppu = s.pixelsPerUnit, h = s.rect.height;
                keys.Add(s);
                offs.Add(new Vector2(px - s.pivot.x, (h - py) - s.pivot.y) / ppu);
            }
            var go = new GameObject("FaceStar");
            go.transform.SetParent(player.transform, false);
            go.transform.localScale = Vector3.one * PlayerScale;
            var star = go.AddComponent<SpriteRenderer>();
            star.sprite = art.Star[0];
            star.sortingOrder = body.sortingOrder + 1;
            star.enabled = false;
            var fs = player.AddComponent<PlayerFaceStar>();
            Set(fs, "body", body);
            Set(fs, "star", star);
            ProjectSetup.SetArray(fs, "frames", art.Star);
            ProjectSetup.SetArray(fs, "faceSprites", keys.ToArray());
            var so = new SerializedObject(fs);
            SerializedProperty arr = so.FindProperty("faceOffsets");
            arr.arraySize = offs.Count;
            for (int i = 0; i < offs.Count; i++) arr.GetArrayElementAtIndex(i).vector2Value = offs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject BuildPlayer(Transform parent, Assets a)
        {
            var player = new GameObject("Player") { tag = "Player" };
            player.transform.SetParent(parent, false);

            PlayerArt.Sprites art = PlayerArt.Create();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            visual.transform.localScale = Vector3.one * PlayerScale; // feet pivot: grows upward from the feet
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = art.Down;
            sr.sortingOrder = 10;

            player.AddComponent<Rigidbody2D>();
            var col = player.AddComponent<CircleCollider2D>();
            col.radius = 0.35f;

            var health = player.AddComponent<Health>();
            Set(health, "faction", Faction.Player);
            Set(health, "maxHealth", a.PlayerStats.MaxHealth);
            Set(health, "healthChangedChannel", a.PlayerHealthChanged);
            Set(health, "damageNumberChannel", a.DamageNumbers);
            Set(health, "diedChannel", a.PlayerDied);

            player.AddComponent<EnemyDamageScale>(); // easier: enemies deal 65% damage
            var iFrames = player.AddComponent<InvulnerabilityWindow>();
            Set(iFrames, "blinkRenderer", sr);

            var hit = player.AddComponent<HitFeedback>();
            Set(hit, "flashRenderer", sr);
            Set(hit, "flashColor", new Color(1f, 0.2f, 0.2f));
            Set(hit, "punchTarget", visual.transform);
            Set(hit, "cameraShakeChannel", a.CameraShake);
            Set(hit, "kick", 0.35f);     // the camera jolts the way the hit pushed you
            Set(hit, "hitStop", 0.06f);  // a beat to register the hit (x2 for heavy ones)
            AudioSetup.SetCue(hit, "hitSound", SoundId.PlayerHurt);

            var sync = player.AddComponent<PlayerHealthRunSync>();
            Set(sync, "runState", a.RunState);
            Set(sync, "stats", a.PlayerStats);

            var statManager = player.AddComponent<PlayerStatManager>();
            Set(statManager, "baseStats", a.PlayerStats);
            Set(statManager, "itemDatabase", a.ItemDatabase);
            Set(statManager, "runState", a.RunState);
            Set(statManager, "itemCollectedChannel", a.ItemCollected);
            Set(statManager, "statsChangedChannel", a.StatsChanged);

            // Q / E powers handed over by ability items (Space is the dash).
            var skills = player.AddComponent<PlayerSkillController>();
            Set(skills, "input", a.InputReader);
            Set(skills, "loadoutState", a.SkillLoadout);
            Set(skills, "runState", a.RunState);
            Set(skills, "pool", AssetDatabase.LoadAssetAtPath<SkillPoolSO>(DataSkills + "/SkillPool.asset"));

            var motor = player.AddComponent<PlayerMotor2D>();
            Set(motor, "input", a.InputReader);
            Set(motor, "stats", a.PlayerStats);
            Set(player.AddComponent<PlayerFeel>(), "body", sr); // footstep dust, dash afterimages, heal pluses
            var dash = player.AddComponent<PlayerDash>(); // Space / Shift / pad A
            Set(dash, "input", a.InputReader);
            Set(dash, "speed", 15f);        // 15 x 0.14 s = ~2.1 units (was ~3)
            Set(dash, "duration", 0.14f);
            Set(dash, "cooldown", 0.9f);
            Set(dash, "invulnerableExtra", 0.08f);
            AudioSetup.SetCue(dash, "dashSound", SoundId.SwordSwing);

            // Weapon: pivot (rotates) -> holder (moves on thrusts) -> renderer; trails are separate.
            var vfxMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            var weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(player.transform, false);
            weaponPivot.localPosition = new Vector3(0f, HandHeight, 0f);
            var holder = new GameObject("Holder").transform;
            holder.SetParent(weaponPivot, false);
            holder.localPosition = new Vector3(0.16f, 0f, 0f); // hand distance from the body centre
            var weaponGo = new GameObject("Weapon");
            weaponGo.transform.SetParent(holder, false);
            weaponGo.transform.localScale = Vector3.one * 0.85f;
            var weaponSr = weaponGo.AddComponent<SpriteRenderer>();
            weaponSr.sprite = art.Sword;
            weaponSr.sortingOrder = 11;
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(holder, false);
            muzzle.localPosition = new Vector3(0.65f, 0f, 0f);

            SpriteRenderer Trail(string name, Sprite sprite)
            {
                var go = new GameObject(name);
                go.transform.SetParent(player.transform, false);
                go.transform.localPosition = new Vector3(0f, HandHeight, 0f);
                var trail = go.AddComponent<SpriteRenderer>();
                trail.sprite = sprite;
                trail.sortingOrder = 12;
                if (vfxMat != null) trail.sharedMaterial = vfxMat;
                trail.enabled = false;
                return trail;
            }
            SpriteRenderer slash = Trail("SlashTrail", art.Slash);
            SpriteRenderer thrust = Trail("ThrustTrail", art.Thrust);

            var launcher = player.AddComponent<ProjectileLauncher>();
            Set(launcher, "faction", Faction.Player);
            Set(launcher, "muzzle", muzzle);

            var weaponDb = AssetDatabase.LoadAssetAtPath<WeaponDatabaseSO>(WeaponSetup.DatabasePath);
            var sword = player.AddComponent<PlayerWeapon>();
            Set(sword, "input", a.InputReader);
            Set(sword, "stats", a.PlayerStats);
            Set(sword, "database", weaponDb);
            Set(sword, "runState", a.RunState);
            SetLayerMask(sword, "pointerBlockMask", LayerMask.GetMask(InteractableLayer));
            Set(sword, "weaponPivot", weaponPivot);
            Set(sword, "weaponHolder", holder);
            Set(sword, "weaponRenderer", weaponSr);
            Set(sword, "slashRenderer", slash);
            Set(sword, "thrustRenderer", thrust);
            Set(sword, "launcher", launcher);
            Set(sword, "cameraShake", a.CameraShake);
            AudioSetup.SetCue(sword, "swingSound", SoundId.SwordSwing);
            AudioSetup.SetCue(sword, "parrySound", SoundId.SwordParry);
            AudioSetup.SetCue(sword, "shootSound", SoundId.Shoot);

            var look = player.AddComponent<PlayerVisual>();
            Set(look, "body", sr);
            Set(look, "down", art.Down);
            Set(look, "up", art.Up);
            Set(look, "side", art.Side);
            ProjectSetup.SetArray(look, "walkDown", art.WalkDown);
            ProjectSetup.SetArray(look, "walkUp", art.WalkUp);
            ProjectSetup.SetArray(look, "walkSide", art.WalkSide);
            ProjectSetup.SetArray(look, "idleDown", art.IdleDown);
            ProjectSetup.SetArray(look, "idleUp", art.IdleUp);
            ProjectSetup.SetArray(look, "idleSide", art.IdleSide);
            Set(look, "weaponPivot", weaponPivot);
            Set(look, "weaponHolder", holder);
            Set(look, "sword", sword);
            Set(look, "motor", motor);
            ProjectSetup.SetArray(look, "attackDown", art.AtkDown);
            ProjectSetup.SetArray(look, "attackSideA", art.AtkSideA);
            ProjectSetup.SetArray(look, "attackSideB", art.AtkSideB);
            ProjectSetup.SetArray(look, "attackUpA", art.AtkUpA);
            ProjectSetup.SetArray(look, "attackUpB", art.AtkUpB);
            if (art.AtkDown.Length > 0) Set(sword, "hideHeldWeapon", true);
            Set(look, "walkFps", 16f);
            Set(look, "bobHeight", 0f);
            AddFaceStar(player, sr, art);

            var registrant = player.AddComponent<TargetRegistrant>();
            Set(registrant, "registry", a.TargetRegistry);

            var death = player.AddComponent<PlayerDeathHandler>();
            Set(death, "motor", motor);
            Set(death, "sword", sword);
            Set(death, "visual", visual);

            Set(sword, "hudChannel", a.WeaponHud);
            Set(sword, "parryVfx", AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/VFX/VFX_Parry.prefab"));

            var stats = player.AddComponent<RunStatsTracker>();
            Set(stats, "runState", a.RunState);
            Set(stats, "enemyDied", a.EnemyDied);
            Set(stats, "summaryChannel", a.RunSummary);
            Set(stats, "escapeTimeLeft", a.EscapeTimeLeft);
            Set(stats, "damageNumbers", a.DamageNumbers);

            var cheats = player.AddComponent<DebugCheats>();
            Set(cheats, "weapon", sword);

            ProjectSetup.DecoratePlayer(player, sword, sr, a);
            return player;
        }

        internal static void BuildCamera(Transform parent, Assets a, Transform target)
        {
            var rig = new GameObject("CameraRig");
            rig.transform.SetParent(parent, false);
            rig.transform.position = new Vector3(0f, 0f, -10f);
            var follow = rig.AddComponent<CameraFollow2D>();
            Set(follow, "target", target);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(rig.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.05f);
            camGo.AddComponent<AudioListener>();

            var shaker = camGo.AddComponent<CameraShaker>();
            Set(shaker, "channel", a.CameraShake);
        }

        internal static void BuildTestProps(Transform parent, Assets a)
        {
            CreateDummy(parent, "Dummy_Hits20", new Vector2(-4f, 2f), "Assets/_Project/Art/Basic/enemy_chaser.png", 20f, 60f, a);
            CreateDummy(parent, "Dummy_Hits10", new Vector2(4f, 2f), "Assets/_Project/Art/Basic/enemy_floating_heart.png", 10f, 40f, a);

            CreatePickup<MaxHealthPickup>(parent, "Pickup_MaxHealth", new Vector2(-4f, -3f), Color.white);
            CreatePickup<HealthPickup>(parent, "Pickup_Heal", new Vector2(4f, -3f), new Color(0.5f, 1f, 0.5f));

            // Stand-in for a mini-game console: mouse fire is blocked while hovering it.
            var console = new GameObject("Console_Placeholder") { layer = LayerMask.NameToLayer(InteractableLayer) };
            console.transform.SetParent(parent, false);
            console.transform.position = new Vector2(0f, 3.5f);
            var sr = console.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Assets/_Project/Art/Basic/door_frame.png");
            sr.color = new Color(0.3f, 0.8f, 1f);
            sr.sortingOrder = 5;
            var box = console.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
        }

        internal static void CreateDummy(Transform parent, string name, Vector2 position, string spritePath,
                                        float contactDamage, float hp, Assets a)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spritePath);
            sr.sortingOrder = 9;

            go.AddComponent<CircleCollider2D>().radius = 0.4f;

            var health = go.AddComponent<Health>();
            Set(health, "faction", Faction.Enemy);
            Set(health, "maxHealth", hp);
            Set(health, "damageNumberChannel", a.DamageNumbers);

            var hit = go.AddComponent<HitFeedback>();
            Set(hit, "flashRenderer", sr);
            Set(hit, "flashColor", Color.white);
            AudioSetup.SetCue(hit, "hitSound", SoundId.HitEnemy);

            var contact = go.AddComponent<ContactDamageDealer>();
            Set(contact, "faction", Faction.Enemy);
            Set(contact, "damage", contactDamage);

            go.AddComponent<DestroyOnDeath>();
        }

        internal static void CreatePickup<T>(Transform parent, string name, Vector2 position, Color tint)
            where T : HealthPickupBase
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            // Heals use the painted candy-apple heart (untinted); max-health stays the tinted heart.
            Sprite candy = typeof(T) == typeof(HealthPickup)
                ? ProjectSetup.LoadArtSprite("Props/HealDrop_CandyHeart", 1f, new Vector2(0.5f, 0.5f)) : null;
            sr.sprite = candy != null ? candy : LoadSprite("Assets/_Project/Art/Basic/heart_full.png");
            sr.color = candy != null ? Color.white : tint;
            sr.sortingOrder = 8;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;

            var pickup = go.AddComponent<T>();
            Set(pickup, "visual", visual.transform);
        }

        internal static void BuildHud(Transform parent, Assets a)
        {
            var canvasGo = new GameObject("HUD_Canvas");
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // Expand: the 1920x1080 layout always fits, whatever the aspect ratio.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var panelColor = new Color(0.06f, 0.05f, 0.05f, 0.72f);
            var amber = new Color(1f, 0.8f, 0.45f);

            // ---------------- Tab overlay (Megabonk-style): inventory + stats, hidden until Tab ----------------
            BuildTabOverlay(canvasGo.transform, a, uiSprite);

            // ---------------- Bottom-left: health bar (Hades-style) ----------------
            BuildHealthBar(canvasGo.transform, a, amber);

            // ---------------- Bottom-right: active item keys ----------------
            BuildSkillBar(canvasGo.transform, a);

            // ---------------- Top-left: the run's items ----------------
            var barGo = new GameObject("ItemBar", typeof(RectTransform));
            barGo.transform.SetParent(canvasGo.transform, false);
            var barRt = (RectTransform)barGo.transform;
            barRt.anchorMin = barRt.anchorMax = barRt.pivot = new Vector2(0f, 1f);
            barRt.anchoredPosition = new Vector2(28f, -28f);
            barRt.sizeDelta = new Vector2(720f, 140f);
            var itemBar = barGo.AddComponent<ItemBarHUD>();
            Set(itemBar, "itemCollected", a.ItemCollected);
            Set(itemBar, "runState", a.RunState);
            Set(itemBar, "database", a.ItemDatabase);
            Set(itemBar, "row", barRt);
            Set(itemBar, "slotFrame", ProjectSetup.LoadUiSprite("UI_SlotFrame", new Vector4(70, 70, 70, 82)));
        }

        /// <summary>
        /// Long framed bar with the HP numbers to its right: dark rim and amber edge, chip, fill with a shine strip, HP ticks,
        /// a gleam that sweeps across (clipped by a mask) and a soft glow behind for heal / low HP.
        /// Plain white sprites for every filled image, so the ends stay square.
        /// </summary>
        private static void BuildHealthBar(Transform canvas, Assets a, Color amber)
        {
            Sprite heartFrame = ProjectSetup.LoadArtSprite("UI/Hud_HeartFrame", 1f, new Vector2(0.5f, 0.5f));
            Sprite heartFill = ProjectSetup.LoadArtSprite("UI/Hud_HeartFill", 1f, new Vector2(0.5f, 0.5f));
            if (heartFrame != null && heartFill != null) BuildHeartHealth(canvas, a, heartFrame, heartFill);
            else BuildHealthBarPlain(canvas, a, amber);
        }

        /// <summary>Height of the painted health heart on the 1080p HUD.</summary>
        internal const float HeartHeight = 196f;

        /// <summary>Painted health heart (Art/UI/Hud_Heart*): the red heart fills bottom-up inside the gold frame.</summary>
        private static void BuildHeartHealth(Transform canvas, Assets a, Sprite frameSprite, Sprite fillSprite)
        {
            Sprite glowSprite = ProjectSetup.PaintSprite("Hud_SoftGlow", new ProjectSetup.IconCanvas(64, 64), PaintSoftGlow, new Vector2(0.5f, 0.5f), 64f);
            Vector2 frameSize = frameSprite.rect.size * (HeartHeight / frameSprite.rect.height);

            var root = new GameObject("HealthBar", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = rootRt.anchorMax = rootRt.pivot = Vector2.zero;
            rootRt.anchoredPosition = new Vector2(18f, 18f);
            rootRt.sizeDelta = frameSize;

            var heartGo = new GameObject("Heart", typeof(RectTransform));
            heartGo.transform.SetParent(root.transform, false);
            var heart = (RectTransform)heartGo.transform;
            Stretch(heart, 0f);

            Image glow = CreateImage(heart, "Glow", glowSprite, new Color(1f, 0.2f, 0.1f, 0f), false);
            glow.type = Image.Type.Simple;
            Stretch(glow.rectTransform, -30f);

            // The fill sits where it was painted (same 960x540 canvas: frame x339-621 y125-365, fill x380-584 y134-357).
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(heart, false);
            var fa = (RectTransform)fillArea.transform;
            fa.anchorMin = new Vector2(41f / 282f, 8f / 240f);
            fa.anchorMax = new Vector2(245f / 282f, 231f / 240f);
            fa.offsetMin = fa.offsetMax = Vector2.zero;

            Image Layer(string name, Color color, bool filled)
            {
                Image img = CreateImage(fa, name, fillSprite, color, false);
                img.type = Image.Type.Simple;
                Stretch(img.rectTransform, 0f);
                if (filled)
                {
                    img.type = Image.Type.Filled;
                    img.fillMethod = Image.FillMethod.Vertical;
                    img.fillOrigin = (int)Image.OriginVertical.Bottom;
                    img.fillAmount = 1f;
                }
                return img;
            }
            Layer("Empty", new Color(0.16f, 0.08f, 0.09f, 0.85f), false);
            Image chip = Layer("Chip", new Color(1f, 0.85f, 0.75f), true);
            Image fill = Layer("Fill", Color.white, true);

            Image frame = CreateImage(heart, "Frame", frameSprite, Color.white, false);
            frame.type = Image.Type.Simple;
            Stretch(frame.rectTransform, 0f);

            // HP numbers sit on the heart itself (in the lower bowl, under the gem).
            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(root.transform, false);
            var label = labelGo.AddComponent<TextMeshProUGUI>();
            label.text = "100/100";
            label.fontSize = 30f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.96f, 0.9f);
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(40, 6, 8, 255);
            label.raycastTarget = false;
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.42f);
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.anchoredPosition = Vector2.zero;
            lrt.sizeDelta = new Vector2(150f, 40f);

            var hud = root.AddComponent<HealthBarHUD>();
            Set(hud, "channel", a.PlayerHealthChanged);
            Set(hud, "fill", fill);
            Set(hud, "chip", chip);
            Set(hud, "label", label);
            Set(hud, "shakeTarget", rootRt);
            Set(hud, "heart", heart);
            Set(hud, "glow", glow);
            // The art is already red: tint white when healthy, warm when low, pale red on a hit.
            Set(hud, "healthyColor", Color.white);
            Set(hud, "lowColor", new Color(1f, 0.72f, 0.5f));
            Set(hud, "hitFlashColor", new Color(1f, 0.6f, 0.6f));
            // Standard, calm HUD: still at full health, a soft beat only when low, small hit kick.
            Set(hud, "idleHeartbeat", false);
            Set(hud, "hitPunch", 0.12f);
            Set(hud, "healPunch", 0.08f);
            Set(hud, "shakeStrength", 3f);
        }

        private static void BuildHealthBarPlain(Transform canvas, Assets a, Color amber)
        {
            Sprite white = WhiteUiSprite();
            Sprite glowSprite = ProjectSetup.PaintSprite("Hud_SoftGlow", new ProjectSetup.IconCanvas(64, 64), PaintSoftGlow, new Vector2(0.5f, 0.5f), 64f);

            var root = new GameObject("HealthBar", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            var rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = rootRt.anchorMax = rootRt.pivot = Vector2.zero;
            rootRt.anchoredPosition = new Vector2(24f, 36f);
            rootRt.sizeDelta = new Vector2(540f, 40f); // Hades-style: thin bar, numbers to its right

            Image glow = CreateImage(root.transform, "Glow", glowSprite, new Color(1f, 0.2f, 0.1f, 0f), false);
            glow.type = Image.Type.Simple;
            Stretch(glow.rectTransform, -26f);

            // Bar
            var bar = new GameObject("Bar", typeof(RectTransform));
            bar.transform.SetParent(root.transform, false);
            var barRt = (RectTransform)bar.transform;
            barRt.anchorMin = barRt.anchorMax = new Vector2(0f, 0.5f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = new Vector2(0f, 0f);
            barRt.sizeDelta = new Vector2(380f, 20f);

            Image outer = CreateImage(bar.transform, "Outer", white, new Color(0.03f, 0.02f, 0.02f, 0.95f), false);
            Stretch(outer.rectTransform, -5f);
            Image rim = CreateImage(bar.transform, "Rim", white, new Color(amber.r * 0.75f, amber.g * 0.62f, amber.b * 0.45f, 1f), false);
            Stretch(rim.rectTransform, -2f);
            Image back = CreateImage(bar.transform, "Background", white, new Color(0.13f, 0.03f, 0.03f, 1f), false);
            Stretch(back.rectTransform, 0f);

            Image chip = CreateImage(bar.transform, "Chip", white, new Color(1f, 0.88f, 0.7f), true);
            Stretch(chip.rectTransform, 0f);
            Image fill = CreateImage(bar.transform, "Fill", white, new Color(0.82f, 0.12f, 0.14f), true);
            Stretch(fill.rectTransform, 0f);
            Image shine = CreateImage(bar.transform, "Shine", white, new Color(1f, 1f, 1f, 0.16f), true);
            shine.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            shine.rectTransform.anchorMax = new Vector2(1f, 0.9f);
            shine.rectTransform.offsetMin = shine.rectTransform.offsetMax = Vector2.zero;
            Image shade = CreateImage(bar.transform, "Shade", white, new Color(0f, 0f, 0f, 0.22f), false);
            shade.rectTransform.anchorMin = new Vector2(0f, 0f);
            shade.rectTransform.anchorMax = new Vector2(1f, 0.28f);
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;

            var ticks = new GameObject("Ticks", typeof(RectTransform));
            ticks.transform.SetParent(bar.transform, false);
            Stretch((RectTransform)ticks.transform, 0f);

            var mask = new GameObject("GleamMask", typeof(RectTransform));
            mask.transform.SetParent(bar.transform, false);
            Stretch((RectTransform)mask.transform, 0f);
            mask.AddComponent<RectMask2D>();
            Image gleam = CreateImage(mask.transform, "Gleam", white, new Color(1f, 0.97f, 0.9f, 0.32f), false);
            gleam.rectTransform.anchorMin = gleam.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            gleam.rectTransform.sizeDelta = new Vector2(26f, 70f);
            gleam.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.transform.SetParent(bar.transform, false);
            var label = labelGo.AddComponent<TextMeshProUGUI>();
            label.text = "100 / 100";
            label.fontSize = 30f;
            label.alignment = TextAlignmentOptions.Left;
            label.color = new Color(1f, 0.96f, 0.9f);
            label.outlineWidth = 0.22f;
            label.outlineColor = new Color32(30, 5, 5, 255);
            label.raycastTarget = false;
            RectTransform lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(1f, 0.5f);
            lrt.pivot = new Vector2(0f, 0.5f);
            lrt.anchoredPosition = new Vector2(22f, 0f);
            lrt.sizeDelta = new Vector2(160f, 40f);

            var hud = root.AddComponent<HealthBarHUD>();
            Set(hud, "channel", a.PlayerHealthChanged);
            Set(hud, "fill", fill);
            Set(hud, "fillShine", shine);
            Set(hud, "chip", chip);
            Set(hud, "label", label);
            Set(hud, "shakeTarget", rootRt);
            Set(hud, "glow", glow);
            Set(hud, "gleam", gleam.rectTransform);
            Set(hud, "ticksRoot", (RectTransform)ticks.transform);
        }

        private static Sprite WhiteUiSprite() =>
            ProjectSetup.PaintSprite("Hud_White", new ProjectSetup.IconCanvas(8, 8),
                c => { for (int i = 0; i < c.Px.Length; i++) c.Px[i] = Color.white; }, new Vector2(0.5f, 0.5f), 8f);

        private static void PaintSoftGlow(ProjectSetup.IconCanvas c)
        {
            for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float dx = (x + 0.5f) / c.W * 2f - 1f, dy = (y + 0.5f) / c.H * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                c.Px[y * c.W + x] = new Color(1f, 1f, 1f, a * a);
            }
        }

        /// <summary>
        /// Hold-Tab overlay like Megabonk: an "Inventory" panel (weapon, skills, items with counts)
        /// and a "Stats" panel (name/value column), over a dark backdrop.
        /// </summary>
        private static void BuildTabOverlay(Transform canvas, Assets a, Sprite uiSprite)
        {
            var panelColor = new Color(0.06f, 0.05f, 0.05f, 0.92f);
            var band = new Color(0.16f, 0.11f, 0.08f, 1f);
            var titleColor = new Color(1f, 0.8f, 0.45f);

            Image backdrop = CreateImage(canvas, "Tab_Backdrop", null, new Color(0f, 0f, 0f, 0.6f), false);
            Stretch(backdrop.rectTransform, 0f);

            RectTransform Panel(string name, string titleKey, string title, float x, float width)
            {
                RectTransform panel = CreatePanel(canvas, name, uiSprite, panelColor, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(width, 620f));
                Image head = CreateImage(panel, "TitleBand", null, band, false);
                RectTransform hrt = head.rectTransform;
                hrt.anchorMin = new Vector2(0f, 1f);
                hrt.anchorMax = new Vector2(1f, 1f);
                hrt.pivot = new Vector2(0.5f, 1f);
                hrt.offsetMin = new Vector2(10f, -58f);
                hrt.offsetMax = new Vector2(-10f, -10f);
                TextMeshProUGUI t = CreateLabel(head.transform, "Title", 30f, TextAlignmentOptions.Left, titleColor);
                t.text = title;
                t.fontStyle = FontStyles.Bold;
                Stretch(t.rectTransform, 0f);
                t.rectTransform.offsetMin = new Vector2(14f, 0f);
                AddLocalization(t, titleKey);
                return panel;
            }

            // ---- Inventory: sections stack top to bottom, each grid grows with its content.
            RectTransform inv = Panel("Tab_Inventory", "ui.tab.inventory", "Inventory", -250f, 480f);
            var content = new GameObject("Sections", typeof(RectTransform));
            content.transform.SetParent(inv, false);
            var crt = (RectTransform)content.transform;
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(22f, 18f);
            crt.offsetMax = new Vector2(-22f, -70f);
            var column = content.AddComponent<VerticalLayoutGroup>();
            column.spacing = 6f;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            RectTransform Section(string key, string label)
            {
                TextMeshProUGUI head = CreateLabel(content.transform, label + "_Label", 26f, TextAlignmentOptions.Left, new Color(0.92f, 0.86f, 0.74f));
                head.text = label;
                head.fontStyle = FontStyles.Bold;
                head.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
                AddLocalization(head, key);
                var gridGo = new GameObject(label + "_Grid", typeof(RectTransform));
                gridGo.transform.SetParent(content.transform, false);
                var grid = gridGo.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(64f, 64f);
                grid.spacing = new Vector2(8f, 8f);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 6;
                gridGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                return (RectTransform)gridGo.transform;
            }
            RectTransform weapons = Section("ui.tab.weapon", "Weapon");
            RectTransform items = Section("ui.tab.items", "Items");

            var list = inv.gameObject.AddComponent<ItemListHUD>();
            Set(list, "statsChanged", a.StatsChanged);
            Set(list, "itemCollected", a.ItemCollected);
            Set(list, "weaponChannel", a.WeaponHud);
            Set(list, "container", items);
            Set(list, "weaponContainer", weapons);
            Set(list, "frameSprite", uiSprite);

            // ---- Stats: names left, values in a column (StatsPanelHUD uses <pos>).
            RectTransform stats = Panel("Tab_Stats", "ui.tab.stats", "Stats", 225f, 400f);
            TextMeshProUGUI statsText = CreateLabel(stats, "StatsText", 23f, TextAlignmentOptions.TopLeft, new Color(0.92f, 0.92f, 0.88f));
            FontSetup.UseBody(statsText);
            statsText.richText = true;
            statsText.lineSpacing = 4f;
            RectTransform srt = statsText.rectTransform;
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(26f, 18f);
            srt.offsetMax = new Vector2(-26f, -72f);
            var statsHud = stats.gameObject.AddComponent<StatsPanelHUD>();
            Set(statsHud, "statsChanged", a.StatsChanged);
            Set(statsHud, "playerHealth", a.PlayerHealthChanged);
            Set(statsHud, "text", statsText);

            var tab = canvas.gameObject.AddComponent<TabOverlayHUD>();
            Set(tab, "input", a.InputReader);
            ProjectSetup.SetArray(tab, "groups", new[]
            {
                backdrop.gameObject.AddComponent<CanvasGroup>(),
                inv.gameObject.AddComponent<CanvasGroup>(),
                stats.gameObject.AddComponent<CanvasGroup>()
            });
        }

        private static void AddLocalization(TMP_Text text, string key)
        {
            var loc = text.gameObject.AddComponent<LocalizedText>();
            Set(loc, "key", key);
            Set(loc, "fallback", text.text);
        }

        private static RectTransform CreatePanel(Transform parent, string name, Sprite sprite, Color color,
                                                 Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
            var bg = go.AddComponent<Image>();
            bg.sprite = sprite;
            bg.type = Image.Type.Sliced;
            bg.color = color;
            bg.raycastTarget = false;
            return rt;
        }

        /// <summary>Adds (or rebuilds) the skill bar in the floor scenes' HUD without rebuilding the scenes.</summary>
        public static void AddSkillBarToFloors()
        {
            string back = SceneManager.GetActiveScene().path;
            var a = new Assets { SkillLoadout = AssetDatabase.LoadAssetAtPath<SkillLoadoutStateSO>(DataSkills + "/SkillLoadoutState.asset") };
            foreach (string path in new[] { "Assets/_Project/Scenes/Floor_01.unity", "Assets/_Project/Scenes/Floor_M2_Tutorial.unity" })
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t == null) continue; // the old bar destroyed below
                        if (t.name != "HUD_Canvas" && t.name != "HUD_Tuval") continue; // the Hierarchy is renamed to Turkish
                        foreach (SkillBarHUD old in t.GetComponentsInChildren<SkillBarHUD>(true)) Object.DestroyImmediate(old.gameObject);
                        BuildSkillBar(t, a);
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back);
        }

        /// <summary>Bottom-right row of the active items' keys (R Q E X C) with cooldowns; empty slots hide.</summary>
        internal static SkillBarHUD BuildSkillBar(Transform canvas, Assets a)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var amber = new Color(1f, 0.8f, 0.45f);
            var skillBar = new GameObject("SkillBar", typeof(RectTransform));
            skillBar.transform.SetParent(canvas, false);
            var rt = (RectTransform)skillBar.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-28f, 24f);
            rt.sizeDelta = new Vector2((SkillLoadoutStateSO.SlotCount + 1) * 124f, 146f);
            var row = skillBar.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 4f;
            row.childAlignment = TextAnchor.LowerRight;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            // Key order on screen: Q E R X C.
            SkillSlot[] order = { SkillSlot.Control, SkillSlot.Utility, SkillSlot.Mobility, SkillSlot.Gadget, SkillSlot.Trick };
            // Dash first (always shown, no icon yet), then the item keys.
            SkillSlotView dash = CreateSkillSlot(skillBar.transform, 99, uiSprite, knob, amber);
            dash.name = "Slot_Dash";
            var views = new SkillSlotView[SkillLoadoutStateSO.SlotCount];
            foreach (SkillSlot s in order) views[(int)s] = CreateSkillSlot(skillBar.transform, (int)s, uiSprite, knob, amber);
            var hud = skillBar.AddComponent<SkillBarHUD>();
            Set(hud, "loadout", a.SkillLoadout);
            Set(hud, "dashSlot", dash);
            AudioSetup.SetCue(hud, "readySound", SoundId.SkillReady);
            var so = new SerializedObject(hud);
            SerializedProperty slots = so.FindProperty("slots");
            slots.arraySize = views.Length;
            for (int i = 0; i < views.Length; i++) slots.GetArrayElementAtIndex(i).objectReferenceValue = views[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return hud;
        }

        private static SkillSlotView CreateSkillSlot(Transform parent, int index, Sprite frameSprite, Sprite round, Color amber)
        {
            var go = new GameObject($"Slot_{index}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(120f, 146f);

            // Hades-style diamond: frame, back and cooldown wipe sit in a square turned 45 degrees;
            // the icon stays upright on top.
            var diamond = new GameObject("Diamond", typeof(RectTransform));
            diamond.transform.SetParent(go.transform, false);
            var drt = (RectTransform)diamond.transform;
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1f);
            drt.pivot = new Vector2(0.5f, 0.5f);
            drt.anchoredPosition = new Vector2(0f, -60f); // diamond in the top 120 px, keycap below
            drt.sizeDelta = new Vector2(84f, 84f); // diagonal ~119 fits the 120 slot
            drt.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Image frame = CreateImage(diamond.transform, "Frame", frameSprite, amber, false);
            Stretch(frame.rectTransform, 0f);
            Image back = CreateImage(diamond.transform, "Back", frameSprite, new Color(0.07f, 0.06f, 0.06f, 0.95f), false);
            Stretch(back.rectTransform, 4f);

            var fillGo = new GameObject("Cooldown", typeof(RectTransform));
            fillGo.transform.SetParent(diamond.transform, false);
            var fill = fillGo.AddComponent<Image>();
            fill.sprite = frameSprite; // square radial wipe over the whole slot
            fill.color = new Color(0f, 0f, 0f, 0.75f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = false;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;
            Stretch(fill.rectTransform, 4f);

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(go.transform, false);
            var icon = iconGo.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iconRt = icon.rectTransform;
            iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -26f);
            iconRt.sizeDelta = new Vector2(68f, 68f);

            TextMeshProUGUI seconds = CreateLabel(go.transform, "Seconds", 36f, TextAlignmentOptions.Center, Color.white);
            var secRt = seconds.rectTransform;
            secRt.anchorMin = secRt.anchorMax = secRt.pivot = new Vector2(0.5f, 1f);
            secRt.anchoredPosition = new Vector2(0f, -30f);
            secRt.sizeDelta = new Vector2(100f, 60f);

            // Keycap badge under the diamond's bottom tip: amber rim, dark face, grows with the key name.
            var cap = new GameObject("Keycap", typeof(RectTransform));
            cap.transform.SetParent(go.transform, false);
            var capRt = (RectTransform)cap.transform;
            capRt.anchorMin = capRt.anchorMax = capRt.pivot = new Vector2(0.5f, 0f);
            capRt.anchoredPosition = new Vector2(0f, 6f);
            var capRim = cap.AddComponent<Image>();
            capRim.sprite = frameSprite; capRim.type = Image.Type.Sliced;
            capRim.color = amber * 0.85f;
            capRim.raycastTarget = false;
            var capLayout = cap.AddComponent<HorizontalLayoutGroup>();
            capLayout.padding = new RectOffset(3, 3, 3, 3);
            capLayout.childControlWidth = capLayout.childControlHeight = true;
            capLayout.childForceExpandWidth = capLayout.childForceExpandHeight = true;
            var capFit = cap.AddComponent<ContentSizeFitter>();
            capFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            capFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var face = new GameObject("Face", typeof(RectTransform));
            face.transform.SetParent(cap.transform, false);
            var faceImg = face.AddComponent<Image>();
            faceImg.sprite = frameSprite; faceImg.type = Image.Type.Sliced;
            faceImg.color = new Color(0.09f, 0.075f, 0.065f, 0.96f);
            faceImg.raycastTarget = false;
            var faceLayout = face.AddComponent<HorizontalLayoutGroup>();
            faceLayout.padding = new RectOffset(10, 10, 2, 3);
            faceLayout.childControlWidth = faceLayout.childControlHeight = true;
            var faceSize = face.AddComponent<LayoutElement>();
            faceSize.minWidth = 34f;
            faceSize.minHeight = 28f;

            TextMeshProUGUI key = CreateLabel(face.transform, "Key", 19f, TextAlignmentOptions.Center, amber);
            key.fontStyle = FontStyles.Bold;
            key.textWrappingMode = TextWrappingModes.NoWrap;
            key.characterSpacing = 2f;
            FontSetup.UseBody(key); // single letters (Q, E) are ambiguous in the blackletter

            var view = go.AddComponent<SkillSlotView>();
            Set(view, "icon", icon);
            Set(view, "cooldownFill", fill);
            Set(view, "keyLabel", key);
            Set(view, "secondsLabel", seconds);
            Set(view, "frame", frame);
            return view;
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, float size, TextAlignmentOptions align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.text = string.Empty;
            return tmp;
        }

        internal static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, bool filled)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (filled)
            {
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                image.fillOrigin = (int)Image.OriginHorizontal.Left;
                image.fillAmount = 1f;
            }
            else
            {
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        internal static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        // ------------------------------------------------------------------ helpers

        internal static void AddGlobalLight(Transform parent)
        {
            var go = new GameObject("Global Light 2D");
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
        }

        internal static void EnsureFolders()
        {
            foreach (string folder in new[] { DataEvents, DataPlayer, DataCombat, DataInput, DataRun, DataGameFlow, DataItems, DataSkills, PrefabsDir, ScenesDir })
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
        }

        internal static T GetOrCreate<T>(string folder, string name) where T : ScriptableObject
        {
            string path = $"{folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static void EnsureLayer(string layerName)
        {
            if (LayerMask.NameToLayer(layerName) >= 0) return;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return;
                }
            }
            Debug.LogError($"[Elevator] No free layer slot for '{layerName}'.");
        }

        internal static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[Elevator] Sprite not found: {path}");
            return sprite;
        }

        internal static void FitSprite(SpriteRenderer sr, float width, float height)
        {
            if (sr.sprite == null)
            {
                sr.transform.localScale = new Vector3(width, height, 1f);
                return;
            }
            Vector2 size = sr.sprite.bounds.size;
            sr.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
        }

        internal static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"[Elevator] Field '{field}' not found on {target.GetType().Name}.");
                return;
            }

            switch (value)
            {
                case Object obj: p.objectReferenceValue = obj; break;
                case string str: p.stringValue = str; break;
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
                case Color c: p.colorValue = c; break;
                case Vector2Int v2i: p.vector2IntValue = v2i; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case Vector3 v3: p.vector3Value = v3; break;
                case Rect r: p.rectValue = r; break;
                case System.Enum e: p.enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(e.GetType()), e); break;
                case null: p.objectReferenceValue = null; break;
                default: Debug.LogError($"[Elevator] Unsupported type for '{field}'."); break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetLayerMask(Object target, string field, int mask)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = mask;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
