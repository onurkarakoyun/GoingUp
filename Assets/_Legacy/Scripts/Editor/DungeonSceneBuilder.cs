using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Combat;
using ElevatorGame.Core;
using ElevatorGame.Dungeon;
using ElevatorGame.Escape;
using ElevatorGame.Lobby;
using ElevatorGame.MiniGame;
using ElevatorGame.Player;
using ElevatorGame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ElevatorGame.Editor
{
    public static class DungeonSceneBuilder
    {
        [MenuItem("Tools/Elevator Game/Build Elevator & Dungeon Scenes")]
        public static void BuildBothScenes()
        {
            Debug.Log("[DungeonSceneBuilder] Starting complete build of Elevator Lobby and Isaac Dungeon scenes...");

            // 1. Create all Prefabs
            var tearPrefab = BuildTearPrefab();
            var heartEnemyPrefab = BuildEnemyPrefab("Enemy_FloatingHeart", "Assets/Sprites/enemy_floating_heart.png", 30, 2.8f);
            var maskEnemyPrefab = BuildEnemyPrefab("Enemy_CryingMask", "Assets/Sprites/enemy_crying_mask.png", 40, 2.4f);
            var chaserEnemyPrefab = BuildEnemyPrefab("Enemy_Chaser", "Assets/Sprites/enemy_chaser.png", 25, 3.2f);
            var damageTextPrefab = BuildDamageTextPrefab();

            // 2. Setup Elevator Lobby Scene (SampleScene)
            SetupElevatorScene();

            // 3. Setup Isaac Dungeon Scene (DungeonScene)
            SetupDungeonScene(tearPrefab, heartEnemyPrefab, maskEnemyPrefab, chaserEnemyPrefab, damageTextPrefab);

            // 4. Update Build Settings
            UpdateBuildSettings();

            Debug.Log("[DungeonSceneBuilder] Complete build finished and saved successfully!");
        }

        private static GameObject BuildTearPrefab()
        {
            var go = new GameObject("Tear_Projectile");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/tear_projectile.png");
            sr.sortingOrder = 5;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.22f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            go.AddComponent<TearProjectile>();

            string path = "Assets/Prefabs/TearPrefab.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildEnemyPrefab(string name, string spritePath, int hp, float speed)
        {
            var go = new GameObject(name);
            go.tag = "Enemy";

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = 2;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.4f;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.linearDamping = 6f;

            var ctrl = go.AddComponent<EnemyController2D>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("maxHealth").intValue = hp;
            so.FindProperty("currentHealth").intValue = hp;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.ApplyModifiedProperties();

            string path = "Assets/Prefabs/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildDamageTextPrefab()
        {
            var go = new GameObject("DamageText_Prefab");
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 5.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingOrder = 50;

            go.AddComponent<FloatingDamageText>();

            string path = "Assets/Prefabs/DamageTextPrefab.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static TextMeshProUGUI GetOrAddTMP(GameObject go)
        {
            var oldText = go.GetComponent<Text>();
            if (oldText != null) Object.DestroyImmediate(oldText);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
            return tmp;
        }

        private static void SetupElevatorScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");

            // Clean any old dungeon room or player from the elevator scene
            var oldDungeon = GameObject.Find("Dungeon_Room");
            if (oldDungeon != null) Object.DestroyImmediate(oldDungeon);

            var oldPlayer = GameObject.Find("Player");
            if (oldPlayer != null) Object.DestroyImmediate(oldPlayer);

            var oldMirror = GameObject.Find("Asansör/Mirror_Object");
            if (oldMirror != null) Object.DestroyImmediate(oldMirror);

            // Configure Camera in PERSPECTIVE mode
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }
            cam.orthographic = false;
            cam.fieldOfView = 60f;
            cam.transform.position = new Vector3(0f, 0f, -4.68f);
            cam.transform.rotation = Quaternion.identity;
            cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);

            // Align elevator parts
            var elevator = GameObject.Find("Asansör");
            MirrorAmbianceView ambianceView = null;
            Transform mirrorFocus = null;
            ElevatorPanelDisplay panelDisplay = null;
            var buttonList = new List<ElevatorButton2D>();

            if (elevator != null)
            {
                elevator.transform.position = Vector3.zero;
                var onObj = elevator.transform.Find("ön");
                if (onObj != null)
                {
                    onObj.localPosition = Vector3.zero;

                    // Mirror Ambiance Portal
                    var portalTransform = onObj.Find("MirrorPortal");
                    GameObject portalGo;
                    if (portalTransform != null) portalGo = portalTransform.gameObject;
                    else
                    {
                        portalGo = new GameObject("MirrorPortal");
                        portalGo.transform.SetParent(onObj, false);
                    }
                    portalGo.transform.localPosition = new Vector3(0f, 0.45f, -0.02f);
                    portalGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

                    var portalSr = portalGo.GetComponent<SpriteRenderer>();
                    if (portalSr == null) portalSr = portalGo.AddComponent<SpriteRenderer>();
                    portalSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/door_demon_gate.png");
                    portalSr.color = new Color(0.9f, 0.25f, 0.25f, 0.85f);
                    portalSr.sortingOrder = 2;

                    ambianceView = portalGo.GetComponent<MirrorAmbianceView>();
                    if (ambianceView == null) ambianceView = portalGo.AddComponent<MirrorAmbianceView>();
                    mirrorFocus = portalGo.transform;
                }

                // Clean any old FloorButtons on right wall
                var oldButtonsRoot = elevator.transform.Find("FloorButtons");
                if (oldButtonsRoot != null) Object.DestroyImmediate(oldButtonsRoot.gameObject);

                // Setup Physical Elevator Panel on Left Wall (Asansör/sol/panel)
                var solTransform = elevator.transform.Find("sol");
                Transform panelTransform = solTransform != null ? solTransform.Find("panel") : null;

                if (panelTransform != null)
                {
                    // 1. Digital Kat Text (Floor Display Screen in upper window)
                    var katTextTransform = panelTransform.Find("KatText");
                    GameObject katTextGo;
                    if (katTextTransform != null) katTextGo = katTextTransform.gameObject;
                    else
                    {
                        katTextGo = new GameObject("KatText");
                        katTextGo.transform.SetParent(panelTransform, false);
                    }
                    katTextGo.transform.localPosition = new Vector3(0.0f, 5.22f, -0.02f);
                    katTextGo.transform.localRotation = Quaternion.identity;
                    katTextGo.transform.localScale = Vector3.one;

                    var screenTmp = katTextGo.GetComponent<TextMeshPro>();
                    if (screenTmp == null) screenTmp = katTextGo.AddComponent<TextMeshPro>();
                    screenTmp.text = "KAT 1\nPASLI MADEN";
                    screenTmp.fontSize = 3.6f;
                    screenTmp.fontStyle = FontStyles.Bold;
                    screenTmp.alignment = TextAlignmentOptions.Center;
                    screenTmp.color = new Color(1f, 0.72f, 0.15f, 1f); // Warm Amber LED
                    screenTmp.sortingOrder = 15;

                    panelDisplay = katTextGo.GetComponent<ElevatorPanelDisplay>();
                    if (panelDisplay == null) panelDisplay = katTextGo.AddComponent<ElevatorPanelDisplay>();
                    var soPd = new SerializedObject(panelDisplay);
                    soPd.FindProperty("screenText").objectReferenceValue = screenTmp;
                    soPd.ApplyModifiedProperties();

                    // Load all sprites from Assets/Assets/dügme.png
                    var allDügmeSprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Assets/dügme.png");
                    var spriteMap = new Dictionary<string, Sprite>();
                    foreach (var a in allDügmeSprites)
                    {
                        if (a is Sprite spr) spriteMap[spr.name] = spr;
                    }

                    // 2. Physical 8 Buttons + Keyhole on Panel
                    // Grid coordinates derived from panel.png socket centers:
                    // Row 1 (Bottom): 1 (dügme_0), 2 (dügme_1)
                    // Row 2: 3 (dügme_2), B (dügme_3) -> Floor -1
                    // Row 3: A (dügme_4) -> Floor -2, ^ (dügme_5) -> Floor 4
                    // Row 4: v (dügme_6) -> Floor 5, Bell (dügme_7) -> Alarm
                    // Keyhole: dügme_9 (Keyhole socket)
                    string[] btnNames = { "dügme_0", "dügme_1", "dügme_2", "dügme_3", "dügme_4", "dügme_5", "dügme_6", "dügme_7", "dügme_9" };
                    Vector3[] btnPositions = {
                        new Vector3(-0.81f, -2.03f, -0.02f),
                        new Vector3(0.23f, -2.03f, -0.02f),
                        new Vector3(-0.81f, -1.09f, -0.02f),
                        new Vector3(0.23f, -1.09f, -0.02f),
                        new Vector3(-0.81f, -0.15f, -0.02f),
                        new Vector3(0.23f, -0.15f, -0.02f),
                        new Vector3(-0.81f, 0.79f, -0.02f),
                        new Vector3(0.23f, 0.79f, -0.02f),
                        new Vector3(0.23f, 1.65f, -0.02f)
                    };
                    int[] btnFloors = { 1, 2, 3, -1, -2, 4, 5, 0, 999 };
                    string[] btnLabels = { "1", "2", "3", "B", "A", "4", "5", "ALARM", "KEY" };
                    bool[] isBells = { false, false, false, false, false, false, false, true, false };
                    float[] scales = { 0.18f, 0.18f, 0.18f, 0.18f, 0.18f, 0.18f, 0.18f, 0.18f, 0.28f };

                    for (int i = 0; i < btnNames.Length; i++)
                    {
                        var childTransform = panelTransform.Find(btnNames[i]);
                        GameObject btnGo;
                        if (childTransform != null) btnGo = childTransform.gameObject;
                        else
                        {
                            btnGo = new GameObject(btnNames[i]);
                            btnGo.transform.SetParent(panelTransform, false);
                        }

                        btnGo.transform.localPosition = btnPositions[i];
                        btnGo.transform.localRotation = Quaternion.identity;
                        btnGo.transform.localScale = Vector3.one * scales[i];

                        var bSr = btnGo.GetComponent<SpriteRenderer>();
                        if (bSr == null) bSr = btnGo.AddComponent<SpriteRenderer>();
                        if (spriteMap.ContainsKey(btnNames[i])) bSr.sprite = spriteMap[btnNames[i]];
                        bSr.sortingOrder = 5;

                        // Only interactive buttons get BoxCollider2D & ElevatorButton2D
                        if (btnNames[i] != "dügme_9")
                        {
                            var bCol = btnGo.GetComponent<BoxCollider2D>();
                            if (bCol == null) bCol = btnGo.AddComponent<BoxCollider2D>();
                            bCol.size = new Vector2(2.4f, 2.4f);

                            var eBtn = btnGo.GetComponent<ElevatorButton2D>();
                            if (eBtn == null) eBtn = btnGo.AddComponent<ElevatorButton2D>();
                            var soBtn = new SerializedObject(eBtn);
                            soBtn.FindProperty("floorNumber").intValue = btnFloors[i];
                            soBtn.FindProperty("floorLabel").stringValue = btnLabels[i];
                            soBtn.FindProperty("isAlarmBell").boolValue = isBells[i];
                            soBtn.FindProperty("buttonSprite").objectReferenceValue = bSr;
                            soBtn.ApplyModifiedProperties();

                            buttonList.Add(eBtn);
                        }
                    }
                }
            }

            // Wire UI Canvas
            var canvas = GameObject.Find("Canvas");
            if (canvas != null)
            {
                var canvasComp = canvas.GetComponent<Canvas>();
                canvasComp.renderMode = RenderMode.ScreenSpaceCamera;
                canvasComp.worldCamera = cam;
                canvasComp.planeDistance = 2f;
                canvasComp.sortingOrder = 100;

                var menuCg = canvas.transform.Find("Menu_CanvasGroup")?.GetComponent<CanvasGroup>();
                var btnStart = canvas.transform.Find("Menu_CanvasGroup/btn_start")?.GetComponent<Button>();
                var screenFade = canvas.transform.Find("Screen_Fade")?.GetComponent<ScreenFadeOverlay>();

                // Title Text
                var titleGo = canvas.transform.Find("Menu_CanvasGroup/TitleText")?.gameObject;
                if (titleGo != null)
                {
                    var titleTmp = GetOrAddTMP(titleGo);
                    titleTmp.text = "THE ELEVATOR";
                    titleTmp.fontSize = 54;
                    titleTmp.fontStyle = FontStyles.Bold;
                    titleTmp.alignment = TextAlignmentOptions.Center;
                    titleTmp.color = new Color(0.95f, 0.88f, 0.75f, 1f);
                }

                // Subtitle Text
                var subGo = canvas.transform.Find("Menu_CanvasGroup/SubtitleText")?.gameObject;
                if (subGo != null)
                {
                    var subTmp = GetOrAddTMP(subGo);
                    subTmp.text = "Aynanın Ötesindeki Zindan | Isaac-Style Action";
                    subTmp.fontSize = 20;
                    subTmp.alignment = TextAlignmentOptions.Center;
                    subTmp.color = new Color(0.7f, 0.72f, 0.8f, 0.9f);
                }

                // Selected Floor Info Text
                var infoGo = canvas.transform.Find("Menu_CanvasGroup/SelectedFloorInfo")?.gameObject;
                if (infoGo == null)
                {
                    infoGo = new GameObject("SelectedFloorInfo");
                    infoGo.transform.SetParent(canvas.transform.Find("Menu_CanvasGroup"), false);
                    var rt = infoGo.AddComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(0f, 30f);
                    rt.sizeDelta = new Vector2(600f, 40f);
                }
                var selectedTmp = GetOrAddTMP(infoGo);
                selectedTmp.text = "SEÇİLİ KAT: Kat 1: Paslı Maden";
                selectedTmp.fontSize = 22;
                selectedTmp.fontStyle = FontStyles.Bold;
                selectedTmp.alignment = TextAlignmentOptions.Center;
                selectedTmp.color = new Color(0.9f, 0.3f, 0.3f, 1f);

                // Start Button
                var btnTextGo = canvas.transform.Find("Menu_CanvasGroup/btn_start/Text")?.gameObject;
                if (btnTextGo != null)
                {
                    var btnTmp = GetOrAddTMP(btnTextGo);
                    btnTmp.text = "OYUNA BAŞLA";
                    btnTmp.fontSize = 26;
                    btnTmp.fontStyle = FontStyles.Bold;
                    btnTmp.alignment = TextAlignmentOptions.Center;
                    btnTmp.color = new Color(0.95f, 0.82f, 0.35f, 1f);
                }

                // Controls Hint
                var hintGo = canvas.transform.Find("Menu_CanvasGroup/ControlsHint")?.gameObject;
                if (hintGo != null)
                {
                    var hintTmp = GetOrAddTMP(hintGo);
                    hintTmp.text = "WASD: Hareket | Sol Tık: Ateş & Kablo Bağla | Q: EMP | E: Kanca | Boşluk: Dash";
                    hintTmp.fontSize = 17;
                    hintTmp.alignment = TextAlignmentOptions.Center;
                    hintTmp.color = new Color(0.6f, 0.65f, 0.72f, 0.8f);
                }

                // Hide HUD in elevator lobby
                var hudGo = canvas.transform.Find("HUD_CanvasGroup");
                if (hudGo != null) hudGo.gameObject.SetActive(false);

                var goUi = canvas.transform.Find("GameOver_CanvasGroup");
                if (goUi != null) goUi.gameObject.SetActive(false);

                // Setup ElevatorLobbyManager
                var managers = GameObject.Find("--- MANAGERS ---");
                if (managers == null) managers = new GameObject("--- MANAGERS ---");

                var lobbyMgr = managers.GetComponent<ElevatorLobbyManager>();
                if (lobbyMgr == null) lobbyMgr = managers.AddComponent<ElevatorLobbyManager>();

                var so = new SerializedObject(lobbyMgr);
                var btnProp = so.FindProperty("floorButtons");
                btnProp.arraySize = buttonList.Count;
                for (int i = 0; i < buttonList.Count; i++)
                {
                    btnProp.GetArrayElementAtIndex(i).objectReferenceValue = buttonList[i];
                }
                so.FindProperty("mirrorAmbiance").objectReferenceValue = ambianceView;
                so.FindProperty("mirrorFocusPoint").objectReferenceValue = mirrorFocus;
                so.FindProperty("menuCanvasGroup").objectReferenceValue = menuCg;
                so.FindProperty("btnEnterFloor").objectReferenceValue = btnStart;
                so.FindProperty("txtSelectedFloorInfo").objectReferenceValue = selectedTmp;
                so.FindProperty("panelDisplay").objectReferenceValue = panelDisplay;
                so.FindProperty("screenFade").objectReferenceValue = screenFade;
                so.FindProperty("lobbyCamera").objectReferenceValue = cam;
                so.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[DungeonSceneBuilder] Elevator Lobby Scene configured and saved!");
        }

        private static void SetupDungeonScene(GameObject tearPrefab, GameObject heartEnemyPrefab, GameObject maskEnemyPrefab, GameObject chaserEnemyPrefab, GameObject damageTextPrefab)
        {
            Scene dungeonScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. 2D Orthographic Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.05f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();

            // 2. Global Light 2D
            var lightGo = new GameObject("Global Light 2D");
            var light = lightGo.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
            light.intensity = 1.05f;
            light.color = Color.white;

            // 3. EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 4. Managers
            var mgrGo = new GameObject("--- MANAGERS ---");
            var gameMgr = mgrGo.AddComponent<GameManager>();
            var floorMgr = mgrGo.AddComponent<FloorManager>();
            var floatingMgr = mgrGo.AddComponent<FloatingTextManager>();
            var bloodMgr = mgrGo.AddComponent<BloodSplatterSpawner>();
            var escapeMgr = mgrGo.AddComponent<EscapePhaseManager>();

            var floatSo = new SerializedObject(floatingMgr);
            floatSo.FindProperty("damageTextPrefab").objectReferenceValue = damageTextPrefab;
            floatSo.ApplyModifiedProperties();

            // 5. Isaac Dungeon Arena (Room)
            var roomGo = new GameObject("Isaac_Dungeon_Room");

            // A. Floor
            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(roomGo.transform);
            floorGo.transform.position = Vector3.zero;
            var floorSr = floorGo.AddComponent<SpriteRenderer>();
            floorSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/isaac_dungeon_floor.png");
            floorSr.drawMode = SpriteDrawMode.Tiled;
            floorSr.size = new Vector2(16.5f, 9.8f);
            floorSr.sortingOrder = -10;

            // B. Decorative Blood Puddles
            CreateBloodPuddle(roomGo.transform, new Vector3(4.2f, 1.2f, 0f), 1.2f);
            CreateBloodPuddle(roomGo.transform, new Vector3(0.5f, -2.4f, 0f), 1.4f);
            CreateBloodPuddle(roomGo.transform, new Vector3(-3.8f, 2.0f, 0f), 0.9f);

            // C. 4 Thick Stone Walls
            var wallsGo = new GameObject("Walls");
            wallsGo.transform.SetParent(roomGo.transform);

            CreateWall(wallsGo, "Wall_Top", new Vector3(0f, 5.0f, 0f), new Vector2(17f, 1.2f));
            CreateWall(wallsGo, "Wall_Left", new Vector3(-8.3f, 0f, 0f), new Vector2(1.2f, 11f));
            CreateWall(wallsGo, "Wall_Right", new Vector3(8.3f, 0f, 0f), new Vector2(1.2f, 11f));
            CreateWall(wallsGo, "Wall_Bottom_Left", new Vector3(-4.8f, -5.0f, 0f), new Vector2(7.5f, 1.2f));
            CreateWall(wallsGo, "Wall_Bottom_Right", new Vector3(4.8f, -5.0f, 0f), new Vector2(7.5f, 1.2f));

            // D. Demonic Arch Door (Room 1 Elevator Cabin Exit)
            var doorGo = new GameObject("Demon_Gate_Bottom");
            doorGo.transform.SetParent(wallsGo.transform);
            doorGo.transform.position = new Vector3(0f, -4.75f, 0f);
            var doorSr = doorGo.AddComponent<SpriteRenderer>();
            doorSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/door_demon_gate.png");
            doorSr.sortingOrder = 1;
            var doorCol = doorGo.AddComponent<BoxCollider2D>();
            doorCol.size = new Vector2(2.2f, 1.4f);
            doorCol.isTrigger = true;
            doorGo.tag = "Wall";

            // E. Spawn Points
            var spawnsGo = new GameObject("SpawnPoints");
            spawnsGo.transform.SetParent(roomGo.transform);

            var sp1 = CreateSpawnPoint(spawnsGo, "Spawn_Heart", new Vector3(-4.5f, 2.2f, 0f), heartEnemyPrefab);
            var sp2 = CreateSpawnPoint(spawnsGo, "Spawn_Mask", new Vector3(-0.8f, 1.8f, 0f), maskEnemyPrefab);
            var sp3 = CreateSpawnPoint(spawnsGo, "Spawn_Chaser", new Vector3(4.5f, 2.0f, 0f), chaserEnemyPrefab);

            // F. Player Spawn Point
            var playerSpawnGo = new GameObject("PlayerSpawnPoint");
            playerSpawnGo.transform.SetParent(roomGo.transform);
            playerSpawnGo.transform.position = new Vector3(3.5f, -1.8f, 0f);

            // G. In-World Clickable Mini-Game: Cable Wiring / Fuse Box
            var fuseboxGo = new GameObject("FuseBox_Terminal");
            fuseboxGo.transform.SetParent(roomGo.transform);
            fuseboxGo.transform.position = new Vector3(-5.2f, -0.2f, 0f);

            var fbSr = fuseboxGo.AddComponent<SpriteRenderer>();
            fbSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/fusebox_panel.png");
            fbSr.drawMode = SpriteDrawMode.Sliced;
            fbSr.size = new Vector2(2.0f, 2.0f);
            fbSr.sortingOrder = 4;

            var fbCol = fuseboxGo.AddComponent<BoxCollider2D>();
            fbCol.size = new Vector2(2.0f, 2.0f);

            // Status light
            var statusLightGo = new GameObject("StatusLight");
            statusLightGo.transform.SetParent(fuseboxGo.transform, false);
            statusLightGo.transform.localPosition = new Vector3(0f, 0.85f, -0.02f);
            var slSr = statusLightGo.AddComponent<SpriteRenderer>();
            slSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/tear_projectile.png");
            slSr.color = Color.red;
            slSr.sortingOrder = 16;
            statusLightGo.transform.localScale = Vector3.one * 0.45f;

            // Prompt text above fusebox
            var promptGo = new GameObject("InteractPrompt");
            promptGo.transform.SetParent(fuseboxGo.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, 1.35f, -0.02f);
            var promptTmp = promptGo.AddComponent<TextMeshPro>();
            promptTmp.text = "SİGORTA KUTUSU\n[Kabloları Sürükle]";
            promptTmp.fontSize = 2.6f;
            promptTmp.fontStyle = FontStyles.Bold;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = Color.yellow;
            promptTmp.sortingOrder = 20;

            var wireMiniGame = fuseboxGo.AddComponent<WireMiniGame>();
            wireMiniGame.SetupDefaultWires(fuseboxGo.transform);

            var wireSo = new SerializedObject(wireMiniGame);
            wireSo.FindProperty("consoleRenderer").objectReferenceValue = fbSr;
            wireSo.FindProperty("statusLight").objectReferenceValue = slSr;
            wireSo.FindProperty("promptText").objectReferenceValue = promptTmp;
            wireSo.FindProperty("interactPromptRoot").objectReferenceValue = promptGo.transform;
            wireSo.ApplyModifiedProperties();

            // Continuous Spawner during mini-game
            var contSpawner = fuseboxGo.AddComponent<ContinuousSpawner>();
            var csSo = new SerializedObject(contSpawner);
            csSo.FindProperty("miniGame").objectReferenceValue = wireMiniGame;
            csSo.FindProperty("enemyPrefab").objectReferenceValue = chaserEnemyPrefab;
            csSo.FindProperty("spawnInterval").floatValue = 4.2f;
            csSo.FindProperty("maxConcurrentSpawned").intValue = 4;
            csSo.ApplyModifiedProperties();

            // H. Electric Floor Hazards
            var hazard1 = CreateElectricHazard(roomGo.transform, "Hazard_Electric_1", new Vector3(1.5f, 1.8f, 0f));
            var hazard2 = CreateElectricHazard(roomGo.transform, "Hazard_Electric_2", new Vector3(-1.8f, -2.4f, 0f));

            // I. Room Manager
            var roomManager = roomGo.AddComponent<RoomManager>();
            var roomSo = new SerializedObject(roomManager);
            var spList = roomSo.FindProperty("spawnPoints");
            spList.arraySize = 3;
            spList.GetArrayElementAtIndex(0).objectReferenceValue = sp1;
            spList.GetArrayElementAtIndex(1).objectReferenceValue = sp2;
            spList.GetArrayElementAtIndex(2).objectReferenceValue = sp3;
            roomSo.FindProperty("enemyPrefab").objectReferenceValue = heartEnemyPrefab;
            roomSo.FindProperty("playerSpawnPoint").objectReferenceValue = playerSpawnGo.transform;
            roomSo.FindProperty("autoStartOnEnable").boolValue = true;

            var gatesProp = roomSo.FindProperty("doorGates");
            gatesProp.arraySize = 1;
            gatesProp.GetArrayElementAtIndex(0).objectReferenceValue = doorGo;
            roomSo.ApplyModifiedProperties();

            // 6. Player Object with Skills
            var playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = playerSpawnGo.transform.position;

            var pSr = playerGo.AddComponent<SpriteRenderer>();
            pSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/player.png");
            pSr.sortingOrder = 3;

            var pCol = playerGo.AddComponent<CircleCollider2D>();
            pCol.radius = 0.38f;

            var pRb = playerGo.AddComponent<Rigidbody2D>();
            pRb.gravityScale = 0f;
            pRb.freezeRotation = true;
            pRb.linearDamping = 8f;

            var pc = playerGo.AddComponent<PlayerController2D>();
            var ps = playerGo.AddComponent<PlayerShooting2D>();
            var ph = playerGo.AddComponent<PlayerHealth>();
            var pSkills = playerGo.AddComponent<PlayerSkills>();

            var psSo = new SerializedObject(ps);
            psSo.FindProperty("tearPrefab").objectReferenceValue = tearPrefab;
            psSo.FindProperty("visualTransform").objectReferenceValue = playerGo.transform;
            psSo.FindProperty("firePoint").objectReferenceValue = playerGo.transform;
            psSo.ApplyModifiedProperties();

            var phSo = new SerializedObject(ph);
            phSo.FindProperty("spriteRenderer").objectReferenceValue = pSr;
            phSo.FindProperty("rb").objectReferenceValue = pRb;
            phSo.ApplyModifiedProperties();

            var pcSo = new SerializedObject(pc);
            pcSo.FindProperty("visualTransform").objectReferenceValue = playerGo.transform;
            pcSo.ApplyModifiedProperties();

            // 7. Full Isaac HUD Canvas
            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 2f;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // A. Hearts & Consumables Container (Top Left)
            var hudTopLeft = new GameObject("HUD_TopLeft");
            hudTopLeft.transform.SetParent(canvasGo.transform, false);
            var hudTlRt = hudTopLeft.AddComponent<RectTransform>();
            hudTlRt.anchorMin = new Vector2(0f, 1f);
            hudTlRt.anchorMax = new Vector2(0f, 1f);
            hudTlRt.pivot = new Vector2(0f, 1f);
            hudTlRt.anchoredPosition = new Vector2(40f, -35f);
            hudTlRt.sizeDelta = new Vector2(300f, 180f);

            var fullHeartSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/heart_full.png");
            var emptyHeartSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/heart_empty.png");
            var heartImgs = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var hGo = new GameObject("Heart_" + (i + 1));
                hGo.transform.SetParent(hudTopLeft.transform, false);
                var hImg = hGo.AddComponent<Image>();
                hImg.sprite = fullHeartSpr;
                var hRt = hGo.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 1f);
                hRt.anchorMax = new Vector2(0f, 1f);
                hRt.pivot = new Vector2(0f, 1f);
                hRt.anchoredPosition = new Vector2(i * 55f, 0f);
                hRt.sizeDelta = new Vector2(48f, 48f);
                heartImgs[i] = hImg;
            }

            var healthHUD = hudTopLeft.AddComponent<HealthHUD>();
            var hSo = new SerializedObject(healthHUD);
            var hList = hSo.FindProperty("heartImages");
            hList.arraySize = 3;
            for (int i = 0; i < 3; i++) hList.GetArrayElementAtIndex(i).objectReferenceValue = heartImgs[i];
            hSo.FindProperty("fullHeartSprite").objectReferenceValue = fullHeartSpr;
            hSo.FindProperty("emptyHeartSprite").objectReferenceValue = emptyHeartSpr;
            hSo.ApplyModifiedProperties();

            // Consumables counter text with TextMeshProUGUI
            var statsGo = new GameObject("ConsumablesText");
            statsGo.transform.SetParent(hudTopLeft.transform, false);
            var statsTmp = statsGo.AddComponent<TextMeshProUGUI>();
            statsTmp.text = "ALTIN: 05\nBOMBA: 01\nANAHTAR: 00";
            statsTmp.fontSize = 24;
            statsTmp.fontStyle = FontStyles.Bold;
            statsTmp.lineSpacing = 8f;
            statsTmp.color = new Color(0.95f, 0.95f, 0.95f, 1f);
            var statsRt = statsGo.GetComponent<RectTransform>();
            statsRt.anchorMin = new Vector2(0f, 1f);
            statsRt.anchorMax = new Vector2(0f, 1f);
            statsRt.pivot = new Vector2(0f, 1f);
            statsRt.anchoredPosition = new Vector2(0f, -65f);
            statsRt.sizeDelta = new Vector2(160f, 110f);

            // B. Top Boss Health Bar
            var bossBarGo = new GameObject("BossHealthBar");
            bossBarGo.transform.SetParent(canvasGo.transform, false);
            var bbRt = bossBarGo.AddComponent<RectTransform>();
            bbRt.anchorMin = new Vector2(0.5f, 1f);
            bbRt.anchorMax = new Vector2(0.5f, 1f);
            bbRt.pivot = new Vector2(0.5f, 1f);
            bbRt.anchoredPosition = new Vector2(0f, -35f);
            bbRt.sizeDelta = new Vector2(450f, 30f);

            var barBgImg = bossBarGo.AddComponent<Image>();
            barBgImg.color = new Color(0.12f, 0.12f, 0.14f, 0.95f);

            var skullGo = new GameObject("SkullIcon");
            skullGo.transform.SetParent(bossBarGo.transform, false);
            var skullImg = skullGo.AddComponent<Image>();
            skullImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/icon_skull.png");
            var skullRt = skullGo.GetComponent<RectTransform>();
            skullRt.anchorMin = new Vector2(0f, 0.5f);
            skullRt.anchorMax = new Vector2(0f, 0.5f);
            skullRt.pivot = new Vector2(1f, 0.5f);
            skullRt.anchoredPosition = new Vector2(-10f, 0f);
            skullRt.sizeDelta = new Vector2(38f, 38f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(bossBarGo.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.85f, 0.12f, 0.15f, 1f);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0.02f, 0.15f);
            fillRt.anchorMax = new Vector2(0.98f, 0.85f);
            fillRt.sizeDelta = Vector2.zero;

            // C. Escape Timer HUD (Top Center)
            var escapeHudGo = new GameObject("Escape_Timer_HUD");
            escapeHudGo.transform.SetParent(canvasGo.transform, false);
            var escRt = escapeHudGo.AddComponent<RectTransform>();
            escRt.anchorMin = new Vector2(0.5f, 1f);
            escRt.anchorMax = new Vector2(0.5f, 1f);
            escRt.pivot = new Vector2(0.5f, 1f);
            escRt.anchoredPosition = new Vector2(0f, -80f);
            escRt.sizeDelta = new Vector2(320f, 60f);

            var escBg = escapeHudGo.AddComponent<Image>();
            escBg.color = new Color(0.15f, 0.05f, 0.05f, 0.85f);

            var escTextGo = new GameObject("TimerText");
            escTextGo.transform.SetParent(escapeHudGo.transform, false);
            var timerTmp = escTextGo.AddComponent<TextMeshProUGUI>();
            timerTmp.text = "02:00.00";
            timerTmp.fontSize = 36;
            timerTmp.fontStyle = FontStyles.Bold;
            timerTmp.alignment = TextAlignmentOptions.Center;
            timerTmp.color = new Color(1f, 0.2f, 0.2f, 1f);
            var escTextRt = escTextGo.GetComponent<RectTransform>();
            escTextRt.anchorMin = Vector2.zero;
            escTextRt.anchorMax = Vector2.one;
            escTextRt.sizeDelta = Vector2.zero;

            // Fullscreen Alarm Vignette
            var vigGo = new GameObject("Alarm_Vignette");
            vigGo.transform.SetParent(canvasGo.transform, false);
            var vigRt = vigGo.AddComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.sizeDelta = Vector2.zero;
            var vigImg = vigGo.AddComponent<Image>();
            vigImg.color = new Color(1f, 0f, 0f, 0f);
            vigImg.raycastTarget = false;

            // D. Escape Minimap (Bottom Left)
            var minimapGo = new GameObject("Escape_Minimap");
            minimapGo.transform.SetParent(canvasGo.transform, false);
            var mapRt = minimapGo.AddComponent<RectTransform>();
            mapRt.anchorMin = new Vector2(0f, 0f);
            mapRt.anchorMax = new Vector2(0f, 0f);
            mapRt.pivot = new Vector2(0f, 0f);
            mapRt.anchoredPosition = new Vector2(40f, 35f);
            mapRt.sizeDelta = new Vector2(220f, 90f);

            var mapBg = minimapGo.AddComponent<Image>();
            mapBg.color = new Color(0.1f, 0.1f, 0.14f, 0.85f);
            var mapCg = minimapGo.AddComponent<CanvasGroup>();

            var escMinimap = minimapGo.AddComponent<EscapeMinimap>();

            // 4 Room boxes (1: Elevator, 2, 3, 4: Boss)
            var roomImgs = new Image[4];
            for (int r = 0; r < 4; r++)
            {
                var rGo = new GameObject($"RoomNode_{r + 1}");
                rGo.transform.SetParent(minimapGo.transform, false);
                var rImg = rGo.AddComponent<Image>();
                rImg.color = r == 0 ? Color.green : (r == 3 ? Color.red : Color.gray);
                var rRt = rGo.GetComponent<RectTransform>();
                rRt.anchorMin = new Vector2(0f, 0.5f);
                rRt.anchorMax = new Vector2(0f, 0.5f);
                rRt.pivot = new Vector2(0.5f, 0.5f);
                rRt.anchoredPosition = new Vector2(30f + r * 50f, 0f);
                rRt.sizeDelta = new Vector2(36f, 36f);
                roomImgs[r] = rImg;
            }

            var arrowGo = new GameObject("NavArrow");
            arrowGo.transform.SetParent(minimapGo.transform, false);
            var arrowImg = arrowGo.AddComponent<Image>();
            arrowImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/tear_projectile.png");
            arrowImg.color = Color.yellow;
            var arrowRt = arrowGo.GetComponent<RectTransform>();
            arrowRt.anchorMin = new Vector2(0.5f, 1f);
            arrowRt.anchorMax = new Vector2(0.5f, 1f);
            arrowRt.pivot = new Vector2(0.5f, 1f);
            arrowRt.anchoredPosition = new Vector2(0f, -8f);
            arrowRt.sizeDelta = new Vector2(24f, 24f);

            var objTextGo = new GameObject("ObjectiveText");
            objTextGo.transform.SetParent(minimapGo.transform, false);
            var objTmp = objTextGo.AddComponent<TextMeshProUGUI>();
            objTmp.text = "ZİNDAN HARİTASI";
            objTmp.fontSize = 14;
            objTmp.fontStyle = FontStyles.Bold;
            objTmp.alignment = TextAlignmentOptions.Center;
            objTmp.color = Color.white;
            var objRt = objTextGo.GetComponent<RectTransform>();
            objRt.anchorMin = new Vector2(0.5f, 0f);
            objRt.anchorMax = new Vector2(0.5f, 0f);
            objRt.pivot = new Vector2(0.5f, 0f);
            objRt.anchoredPosition = new Vector2(0f, 6f);
            objRt.sizeDelta = new Vector2(200f, 20f);

            var emSo = new SerializedObject(escMinimap);
            emSo.FindProperty("minimapCanvasGroup").objectReferenceValue = mapCg;
            var rbList = emSo.FindProperty("roomBoxes");
            rbList.arraySize = 4;
            for (int i = 0; i < 4; i++) rbList.GetArrayElementAtIndex(i).objectReferenceValue = roomImgs[i];
            emSo.FindProperty("arrowIndicator").objectReferenceValue = arrowRt;
            emSo.FindProperty("objectiveLabel").objectReferenceValue = objTmp;
            emSo.ApplyModifiedProperties();

            // E. Active Skills HUD (Bottom Center)
            var skillsHudGo = new GameObject("Skills_HUD");
            skillsHudGo.transform.SetParent(canvasGo.transform, false);
            var sRt = skillsHudGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0f);
            sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 35f);
            sRt.sizeDelta = new Vector2(280f, 75f);

            var skillsHUD = skillsHudGo.AddComponent<SkillsHUD>();

            // Setup Q, E, Space slots
            var qSlot = CreateSkillSlotUI(skillsHudGo.transform, "Slot_Q", "Q", "Assets/Sprites/skill_icon_emp.png", new Vector2(-90f, 0f));
            var eSlot = CreateSkillSlotUI(skillsHudGo.transform, "Slot_E", "E", "Assets/Sprites/skill_icon_hook.png", new Vector2(0f, 0f));
            var spSlot = CreateSkillSlotUI(skillsHudGo.transform, "Slot_Space", "SPACE", "Assets/Sprites/skill_icon_dash.png", new Vector2(90f, 0f));

            var skSo = new SerializedObject(skillsHUD);
            skSo.FindProperty("playerSkills").objectReferenceValue = pSkills;
            AssignSkillSlotProp(skSo.FindProperty("slotQ"), qSlot);
            AssignSkillSlotProp(skSo.FindProperty("slotE"), eSlot);
            AssignSkillSlotProp(skSo.FindProperty("slotSpace"), spSlot);
            skSo.ApplyModifiedProperties();

            // F. Card indicator with TextMeshProUGUI
            var cardGo = new GameObject("CardIndicator");
            cardGo.transform.SetParent(canvasGo.transform, false);
            var cardTmp = cardGo.AddComponent<TextMeshProUGUI>();
            cardTmp.text = "XVII - The Stars";
            cardTmp.fontSize = 22;
            cardTmp.fontStyle = FontStyles.Bold;
            cardTmp.alignment = TextAlignmentOptions.Right;
            cardTmp.color = new Color(0.9f, 0.9f, 0.95f, 0.9f);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(1f, 0f);
            cardRt.anchorMax = new Vector2(1f, 0f);
            cardRt.pivot = new Vector2(1f, 0f);
            cardRt.anchoredPosition = new Vector2(-40f, 35f);
            cardRt.sizeDelta = new Vector2(300f, 40f);

            // G. Screen Fade Overlay
            var fadeGo = new GameObject("Screen_Fade");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var fadeRt = fadeGo.AddComponent<RectTransform>();
            fadeRt.anchorMin = Vector2.zero;
            fadeRt.anchorMax = Vector2.one;
            fadeRt.sizeDelta = Vector2.zero;
            var fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.color = Color.black;
            var fadeCg = fadeGo.AddComponent<CanvasGroup>();
            fadeCg.alpha = 1f;
            var screenFade = fadeGo.AddComponent<ScreenFadeOverlay>();

            DOVirtual.DelayedCall(0.1f, () => screenFade.FadeOut(0.5f));

            // H. Game Over UI
            var goGo = new GameObject("GameOver_CanvasGroup");
            goGo.transform.SetParent(canvasGo.transform, false);
            var goRt = goGo.AddComponent<RectTransform>();
            goRt.anchorMin = Vector2.zero;
            goRt.anchorMax = Vector2.one;
            goRt.sizeDelta = Vector2.zero;
            var goCg = goGo.AddComponent<CanvasGroup>();

            var panelGo = new GameObject("PanelContent");
            panelGo.transform.SetParent(goGo.transform, false);
            var panelRt = panelGo.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(500f, 300f);

            var goTitleGo = new GameObject("GameOverTitle");
            goTitleGo.transform.SetParent(panelGo.transform, false);
            var goTitleTmp = goTitleGo.AddComponent<TextMeshProUGUI>();
            goTitleTmp.text = "OYUN BİTTİ";
            goTitleTmp.fontSize = 54;
            goTitleTmp.fontStyle = FontStyles.Bold;
            goTitleTmp.alignment = TextAlignmentOptions.Center;
            goTitleTmp.color = new Color(0.92f, 0.2f, 0.25f, 1f);
            var goTitleRt = goTitleGo.GetComponent<RectTransform>();
            goTitleRt.anchoredPosition = new Vector2(0f, 60f);
            goTitleRt.sizeDelta = new Vector2(500f, 70f);

            var restartBtnGo = new GameObject("btn_restart");
            restartBtnGo.transform.SetParent(panelGo.transform, false);
            var rBtnImg = restartBtnGo.AddComponent<Image>();
            rBtnImg.color = new Color(0.2f, 0.22f, 0.26f, 0.95f);
            var rBtn = restartBtnGo.AddComponent<Button>();
            var rBtnRt = restartBtnGo.GetComponent<RectTransform>();
            rBtnRt.anchoredPosition = new Vector2(0f, -40f);
            rBtnRt.sizeDelta = new Vector2(240f, 60f);

            var rBtnTextGo = new GameObject("Text");
            rBtnTextGo.transform.SetParent(restartBtnGo.transform, false);
            var rBtnTmp = rBtnTextGo.AddComponent<TextMeshProUGUI>();
            rBtnTmp.text = "YENİDEN DENE";
            rBtnTmp.fontSize = 24;
            rBtnTmp.fontStyle = FontStyles.Bold;
            rBtnTmp.alignment = TextAlignmentOptions.Center;
            rBtnTmp.color = Color.white;
            var rBtnTextRt = rBtnTextGo.GetComponent<RectTransform>();
            rBtnTextRt.anchorMin = Vector2.zero;
            rBtnTextRt.anchorMax = Vector2.one;
            rBtnTextRt.sizeDelta = Vector2.zero;

            var gameOverUI = goGo.AddComponent<GameOverUI>();
            var gameOverSo = new SerializedObject(gameOverUI);
            gameOverSo.FindProperty("canvasGroup").objectReferenceValue = goCg;
            gameOverSo.FindProperty("btnRestart").objectReferenceValue = rBtn;
            gameOverSo.FindProperty("panelContent").objectReferenceValue = panelGo.transform;
            gameOverSo.ApplyModifiedProperties();

            goGo.SetActive(false);

            // Wire EscapePhaseManager
            var escSo = new SerializedObject(escapeMgr);
            escSo.FindProperty("escapeHUDPanel").objectReferenceValue = escapeHudGo;
            escSo.FindProperty("timerText").objectReferenceValue = timerTmp;
            escSo.FindProperty("alarmVignette").objectReferenceValue = vigImg;
            escSo.FindProperty("escapeMinimap").objectReferenceValue = escMinimap;
            escSo.FindProperty("elevatorExitCollider").objectReferenceValue = doorCol;

            var hazardList = escSo.FindProperty("hazardTraps");
            hazardList.arraySize = 2;
            hazardList.GetArrayElementAtIndex(0).objectReferenceValue = hazard1;
            hazardList.GetArrayElementAtIndex(1).objectReferenceValue = hazard2;
            escSo.ApplyModifiedProperties();

            // Wire GameManager in Dungeon Scene
            var gmSo = new SerializedObject(gameMgr);
            gmSo.FindProperty("gameOverUI").objectReferenceValue = gameOverUI;
            gmSo.FindProperty("roomManager").objectReferenceValue = roomManager;
            gmSo.ApplyModifiedProperties();

            // Save Dungeon Scene
            string dungeonScenePath = "Assets/Scenes/DungeonScene.unity";
            EditorSceneManager.SaveScene(dungeonScene, dungeonScenePath);
            Debug.Log("[DungeonSceneBuilder] Isaac Dungeon Scene created and saved at: " + dungeonScenePath);
        }

        private static void CreateWall(GameObject parent, string name, Vector3 localPos, Vector2 size)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent.transform);
            wall.transform.localPosition = localPos;
            wall.tag = "Wall";

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/isaac_dungeon_wall.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 0;

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateBloodPuddle(Transform parent, Vector3 localPos, float scale)
        {
            var blood = new GameObject("Blood_Decal");
            blood.transform.SetParent(parent);
            blood.transform.localPosition = localPos;
            blood.transform.localScale = Vector3.one * scale;
            blood.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            var sr = blood.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/blood_splat.png");
            sr.sortingOrder = -5;
            sr.color = new Color(0.85f, 0.05f, 0.08f, 0.9f);
        }

        private static ElectricHazardTrap CreateElectricHazard(Transform parent, string name, Vector3 localPos)
        {
            var hazardGo = new GameObject(name);
            hazardGo.transform.SetParent(parent);
            hazardGo.transform.localPosition = localPos;

            var sr = hazardGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/electric_hazard.png");
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = new Vector2(1.8f, 1.2f);
            sr.sortingOrder = -4;

            var col = hazardGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.8f, 1.2f);
            col.isTrigger = true;

            return hazardGo.AddComponent<ElectricHazardTrap>();
        }

        private static EnemySpawnPoint CreateSpawnPoint(GameObject parent, string name, Vector3 localPos, GameObject enemyPrefab)
        {
            var spGo = new GameObject(name);
            spGo.transform.SetParent(parent.transform);
            spGo.transform.localPosition = localPos;

            var sp = spGo.AddComponent<EnemySpawnPoint>();
            var so = new SerializedObject(sp);
            so.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
            so.ApplyModifiedProperties();

            return sp;
        }

        private static SkillSlotUI CreateSkillSlotUI(Transform parent, string name, string key, string iconPath, Vector2 pos)
        {
            var slotGo = new GameObject(name);
            slotGo.transform.SetParent(parent, false);
            var rt = slotGo.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(64f, 64f);

            var bgImg = slotGo.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.14f, 0.18f, 0.9f);

            // Icon
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(slotGo.transform, false);
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.sizeDelta = new Vector2(-8f, -8f);

            // Cooldown Overlay (radial/vertical fill)
            var overlayGo = new GameObject("CooldownOverlay");
            overlayGo.transform.SetParent(slotGo.transform, false);
            var ovImg = overlayGo.AddComponent<Image>();
            ovImg.color = new Color(0f, 0f, 0f, 0.75f);
            ovImg.type = Image.Type.Filled;
            ovImg.fillMethod = Image.FillMethod.Radial360;
            ovImg.fillAmount = 0f;
            var ovRt = overlayGo.GetComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.sizeDelta = Vector2.zero;

            // Key label
            var keyGo = new GameObject("KeyLabel");
            keyGo.transform.SetParent(slotGo.transform, false);
            var keyTmp = keyGo.AddComponent<TextMeshProUGUI>();
            keyTmp.text = key;
            keyTmp.fontSize = 14;
            keyTmp.fontStyle = FontStyles.Bold;
            keyTmp.alignment = TextAlignmentOptions.BottomRight;
            keyTmp.color = Color.yellow;
            var keyRt = keyGo.GetComponent<RectTransform>();
            keyRt.anchorMin = Vector2.zero;
            keyRt.anchorMax = Vector2.one;
            keyRt.sizeDelta = new Vector2(-4f, -4f);

            return new SkillSlotUI
            {
                keyName = key,
                iconImage = iconImg,
                cooldownOverlay = ovImg,
                keyLabel = keyTmp
            };
        }

        private static void AssignSkillSlotProp(SerializedProperty prop, SkillSlotUI slot)
        {
            if (prop == null || slot == null) return;
            prop.FindPropertyRelative("keyName").stringValue = slot.keyName;
            prop.FindPropertyRelative("iconImage").objectReferenceValue = slot.iconImage;
            prop.FindPropertyRelative("cooldownOverlay").objectReferenceValue = slot.cooldownOverlay;
            prop.FindPropertyRelative("keyLabel").objectReferenceValue = slot.keyLabel;
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/DungeonScene.unity", true)
            };
            EditorBuildSettings.scenes = scenes;
            Debug.Log("[DungeonSceneBuilder] Updated EditorBuildSettings with SampleScene and DungeonScene.");
        }
    }
}
