using DG.Tweening;
using ElevatorGame.Cinematic;
using ElevatorGame.Combat;
using ElevatorGame.Core;
using ElevatorGame.Dungeon;
using ElevatorGame.Player;
using ElevatorGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ElevatorGame.Editor
{
    public static class SceneSetupHelper
    {
        [MenuItem("Tools/Elevator Game/Build Complete Scene & Prefabs")]
        public static void BuildCompleteScene()
        {
            Debug.Log("[SceneSetupHelper] Starting scene build...");

            // 1. Create Prefabs
            var tearPrefab = CreateTearPrefab();
            var enemyPrefab = CreateEnemyPrefab();

            // 2. Setup Camera
            SetupCamera();

            // 3. Setup Elevator and Mirror
            var (elevatorRoot, mirrorObj) = SetupElevatorAndMirror();

            // 4. Setup Dungeon Room
            var dungeonRoom = SetupDungeonRoom(enemyPrefab);

            // 5. Setup Player
            var playerObj = SetupPlayer(tearPrefab);

            // 6. Setup UI
            var (menuGroup, startBtn, hudGroup, healthHUD, screenFade, gameOverUI) = SetupUI();

            // 7. Setup Transition Manager & GameManager
            SetupManagers(mirrorObj, elevatorRoot, menuGroup, startBtn, screenFade, dungeonRoom, playerObj, hudGroup, gameOverUI);

            // Save Scene
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("[SceneSetupHelper] Complete Scene & Prefabs built and saved successfully!");
        }

        private static GameObject CreateTearPrefab()
        {
            var tearGo = new GameObject("Tear_Projectile");
            tearGo.tag = "Untagged";

            var sr = tearGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/tear_projectile.png");
            sr.sortingOrder = 5;

            var col = tearGo.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.22f;

            var rb = tearGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            tearGo.AddComponent<TearProjectile>();

            string prefabPath = "Assets/Prefabs/TearPrefab.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(tearGo, prefabPath);
            Object.DestroyImmediate(tearGo);

            Debug.Log("[SceneSetupHelper] Tear prefab created at: " + prefabPath);
            return prefab;
        }

        private static GameObject CreateEnemyPrefab()
        {
            var enemyGo = new GameObject("Enemy_Chaser");
            enemyGo.tag = "Enemy";

            var sr = enemyGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/enemy_chaser.png");
            sr.sortingOrder = 2;

            var col = enemyGo.AddComponent<CircleCollider2D>();
            col.radius = 0.38f;

            var rb = enemyGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.linearDamping = 6f;

            var enemyCtrl = enemyGo.AddComponent<EnemyController2D>();

            // Assign serialized references via SerializedObject
            var so = new SerializedObject(enemyCtrl);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.ApplyModifiedProperties();

            string prefabPath = "Assets/Prefabs/EnemyPrefab.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(enemyGo, prefabPath);
            Object.DestroyImmediate(enemyGo);

            Debug.Log("[SceneSetupHelper] Enemy prefab created at: " + prefabPath);
            return prefab;
        }

        private static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }

            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
        }

        private static (GameObject elevatorRoot, Transform mirrorObj) SetupElevatorAndMirror()
        {
            var elevator = GameObject.Find("Asansör");
            if (elevator == null)
            {
                elevator = new GameObject("Asansör");
            }

            elevator.transform.position = Vector3.zero;

            // Make sure all elevator parts exist and are positioned centered
            var arka = GameObject.Find("arka");
            if (arka == null)
            {
                // Look for inactive
                foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (go.name == "arka" && go.scene.isLoaded)
                    {
                        arka = go;
                        break;
                    }
                }
            }

            if (arka != null)
            {
                arka.SetActive(true);
                arka.transform.SetParent(elevator.transform);
                arka.transform.localPosition = Vector3.zero;
                var sr = arka.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sortingOrder = -10;
            }

            // Adjust children sorting orders
            foreach (Transform child in elevator.transform)
            {
                var sr = child.GetComponent<SpriteRenderer>();
                if (sr == null) continue;

                if (child.name == "taban") sr.sortingOrder = -6;
                else if (child.name == "tavan") sr.sortingOrder = -4;
                else if (child.name == "sol" || child.name == "sag") sr.sortingOrder = -2;
                else if (child.name == "ön") sr.sortingOrder = 4;
            }

            // Mirror Object
            var mirrorObj = elevator.transform.Find("Mirror_Object");
            if (mirrorObj == null)
            {
                var mGo = new GameObject("Mirror_Object");
                mGo.transform.SetParent(elevator.transform);
                mirrorObj = mGo.transform;
            }

            mirrorObj.localPosition = new Vector3(0f, 0.2f, 0f);
            mirrorObj.localScale = new Vector3(1.3f, 1.3f, 1f);

            var mirrorSr = mirrorObj.GetComponent<SpriteRenderer>();
            if (mirrorSr == null) mirrorSr = mirrorObj.gameObject.AddComponent<SpriteRenderer>();
            mirrorSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/mirror_object.png");
            mirrorSr.sortingOrder = -1;

            return (elevator, mirrorObj);
        }

        private static RoomManager SetupDungeonRoom(GameObject enemyPrefab)
        {
            var roomGo = GameObject.Find("Dungeon_Room");
            if (roomGo != null) Object.DestroyImmediate(roomGo);

            roomGo = new GameObject("Dungeon_Room");
            roomGo.transform.position = new Vector3(0f, -25f, 0f); // Centered at (0, -25, 0)

            // 1. Room Floor
            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(roomGo.transform);
            floorGo.transform.localPosition = Vector3.zero;
            var floorSr = floorGo.AddComponent<SpriteRenderer>();
            floorSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/dungeon_floor.png");
            floorSr.drawMode = SpriteDrawMode.Tiled;
            floorSr.size = new Vector2(16f, 10f);
            floorSr.sortingOrder = -10;

            // 2. Walls
            var wallsGo = new GameObject("Walls");
            wallsGo.transform.SetParent(roomGo.transform);
            wallsGo.transform.localPosition = Vector3.zero;

            CreateWall(wallsGo, "Wall_Top_Left", new Vector3(-4.5f, 5.2f, 0f), new Vector2(7f, 1f));
            CreateWall(wallsGo, "Wall_Top_Right", new Vector3(4.5f, 5.2f, 0f), new Vector2(7f, 1f));
            CreateWall(wallsGo, "Wall_Bottom", new Vector3(0f, -5.2f, 0f), new Vector2(16f, 1f));
            CreateWall(wallsGo, "Wall_Left", new Vector3(-8.2f, 0f, 0f), new Vector2(1f, 11f));
            CreateWall(wallsGo, "Wall_Right", new Vector3(8.2f, 0f, 0f), new Vector2(1f, 11f));

            // 3. Top Gate (Door)
            var gateGo = new GameObject("Door_Top_Gate");
            gateGo.transform.SetParent(wallsGo.transform);
            gateGo.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            var gateSr = gateGo.AddComponent<SpriteRenderer>();
            gateSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/door_frame.png");
            gateSr.sortingOrder = 1;
            var gateCol = gateGo.AddComponent<BoxCollider2D>();
            gateCol.size = new Vector2(2f, 1.2f);
            gateGo.tag = "Wall";

            // 4. Center Obstacles (Rocks)
            var rocksGo = new GameObject("Obstacles");
            rocksGo.transform.SetParent(roomGo.transform);
            rocksGo.transform.localPosition = Vector3.zero;

            CreateRock(rocksGo, "Rock_1", new Vector3(-4f, 2f, 0f));
            CreateRock(rocksGo, "Rock_2", new Vector3(4f, 2f, 0f));
            CreateRock(rocksGo, "Rock_3", new Vector3(-4f, -2f, 0f));
            CreateRock(rocksGo, "Rock_4", new Vector3(4f, -2f, 0f));

            // 5. Enemy Spawn Points
            var spawnsGo = new GameObject("SpawnPoints");
            spawnsGo.transform.SetParent(roomGo.transform);
            spawnsGo.transform.localPosition = Vector3.zero;

            var sp1 = CreateSpawnPoint(spawnsGo, "Spawn_1", new Vector3(-5.5f, 2.5f, 0f), enemyPrefab);
            var sp2 = CreateSpawnPoint(spawnsGo, "Spawn_2", new Vector3(5.5f, 2.5f, 0f), enemyPrefab);
            var sp3 = CreateSpawnPoint(spawnsGo, "Spawn_3", new Vector3(0f, -3.2f, 0f), enemyPrefab);

            // 6. Player Spawn Point
            var playerSpawn = new GameObject("PlayerSpawnPoint");
            playerSpawn.transform.SetParent(roomGo.transform);
            playerSpawn.transform.localPosition = new Vector3(0f, 0f, 0f);

            // 7. Room Manager Component
            var roomManager = roomGo.AddComponent<RoomManager>();
            var roomSo = new SerializedObject(roomManager);
            var spawnListProp = roomSo.FindProperty("spawnPoints");
            spawnListProp.arraySize = 3;
            spawnListProp.GetArrayElementAtIndex(0).objectReferenceValue = sp1;
            spawnListProp.GetArrayElementAtIndex(1).objectReferenceValue = sp2;
            spawnListProp.GetArrayElementAtIndex(2).objectReferenceValue = sp3;
            roomSo.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
            roomSo.FindProperty("playerSpawnPoint").objectReferenceValue = playerSpawn.transform;

            var doorListProp = roomSo.FindProperty("doorGates");
            doorListProp.arraySize = 1;
            doorListProp.GetArrayElementAtIndex(0).objectReferenceValue = gateGo;

            roomSo.ApplyModifiedProperties();

            return roomManager;
        }

        private static void CreateWall(GameObject parent, string name, Vector3 localPos, Vector2 size)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent.transform);
            wall.transform.localPosition = localPos;
            wall.tag = "Wall";

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/dungeon_wall.png");
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 0;

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateRock(GameObject parent, string name, Vector3 localPos)
        {
            var rock = new GameObject(name);
            rock.transform.SetParent(parent.transform);
            rock.transform.localPosition = localPos;
            rock.tag = "Obstacle";

            var sr = rock.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/dungeon_rock.png");
            sr.sortingOrder = 1;

            var col = rock.AddComponent<CircleCollider2D>();
            col.radius = 0.42f;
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

        private static GameObject SetupPlayer(GameObject tearPrefab)
        {
            var playerGo = GameObject.Find("Player");
            if (playerGo != null) Object.DestroyImmediate(playerGo);

            playerGo = new GameObject("Player");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, -25f, 0f);

            var sr = playerGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/player.png");
            sr.sortingOrder = 3;

            var col = playerGo.AddComponent<CircleCollider2D>();
            col.radius = 0.38f;

            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.linearDamping = 8f;

            var pc = playerGo.AddComponent<PlayerController2D>();
            var ps = playerGo.AddComponent<PlayerShooting2D>();
            var ph = playerGo.AddComponent<PlayerHealth>();

            // Wire shooting prefab
            var psSo = new SerializedObject(ps);
            psSo.FindProperty("tearPrefab").objectReferenceValue = tearPrefab;
            psSo.FindProperty("visualTransform").objectReferenceValue = playerGo.transform;
            psSo.FindProperty("firePoint").objectReferenceValue = playerGo.transform;
            psSo.ApplyModifiedProperties();

            // Wire health
            var phSo = new SerializedObject(ph);
            phSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            phSo.FindProperty("rb").objectReferenceValue = rb;
            phSo.ApplyModifiedProperties();

            // Wire controller visual
            var pcSo = new SerializedObject(pc);
            pcSo.FindProperty("visualTransform").objectReferenceValue = playerGo.transform;
            pcSo.ApplyModifiedProperties();

            // Start inactive until game begins
            playerGo.SetActive(false);
            return playerGo;
        }

        private static (CanvasGroup menuGroup, Button startBtn, CanvasGroup hudGroup, HealthHUD healthHUD, ScreenFadeOverlay screenFade, GameOverUI gameOverUI) SetupUI()
        {
            // Event System
            var es = Object.FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
            }

            // Canvas
            var canvasGo = GameObject.Find("Canvas");
            if (canvasGo != null) Object.DestroyImmediate(canvasGo);

            canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. Menu Canvas Group
            var menuGo = new GameObject("Menu_CanvasGroup");
            menuGo.transform.SetParent(canvasGo.transform, false);
            var menuRect = menuGo.AddComponent<RectTransform>();
            menuRect.anchorMin = Vector2.zero;
            menuRect.anchorMax = Vector2.one;
            menuRect.sizeDelta = Vector2.zero;
            var menuCg = menuGo.AddComponent<CanvasGroup>();

            // Title
            var titleGo = new GameObject("TitleText");
            titleGo.transform.SetParent(menuGo.transform, false);
            var titleText = titleGo.AddComponent<Text>();
            titleText.text = "THE ELEVATOR";
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleText.fontSize = 64;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color(0.95f, 0.88f, 0.75f, 1f);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0f, 180f);
            titleRt.sizeDelta = new Vector2(800f, 100f);

            // Subtitle
            var subGo = new GameObject("SubtitleText");
            subGo.transform.SetParent(menuGo.transform, false);
            var subText = subGo.AddComponent<Text>();
            subText.text = "Aynanın Ötesindeki Zindan | Isaac-Style Action";
            subText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            subText.fontSize = 24;
            subText.alignment = TextAnchor.MiddleCenter;
            subText.color = new Color(0.7f, 0.72f, 0.8f, 0.9f);
            var subRt = subGo.GetComponent<RectTransform>();
            subRt.anchoredPosition = new Vector2(0f, 110f);
            subRt.sizeDelta = new Vector2(800f, 50f);

            // Start Button
            var btnGo = new GameObject("btn_start");
            btnGo.transform.SetParent(menuGo.transform, false);
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.18f, 0.22f, 0.28f, 0.95f);
            var btn = btnGo.AddComponent<Button>();
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchoredPosition = new Vector2(0f, -140f);
            btnRt.sizeDelta = new Vector2(300f, 75f);

            var btnTextGo = new GameObject("Text");
            btnTextGo.transform.SetParent(btnGo.transform, false);
            var btnText = btnTextGo.AddComponent<Text>();
            btnText.text = "OYUNA BAŞLA";
            btnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            btnText.fontSize = 28;
            btnText.fontStyle = FontStyle.Bold;
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = new Color(0.95f, 0.82f, 0.35f, 1f);
            var btnTextRt = btnTextGo.GetComponent<RectTransform>();
            btnTextRt.anchorMin = Vector2.zero;
            btnTextRt.anchorMax = Vector2.one;
            btnTextRt.sizeDelta = Vector2.zero;

            // Controls Hint Text
            var hintGo = new GameObject("ControlsHint");
            hintGo.transform.SetParent(menuGo.transform, false);
            var hintText = hintGo.AddComponent<Text>();
            hintText.text = "WASD: Hareket  |  Ok Tuşları / Sol Tık: 4 Yönlü Ateş";
            hintText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hintText.fontSize = 20;
            hintText.alignment = TextAnchor.MiddleCenter;
            hintText.color = new Color(0.6f, 0.65f, 0.72f, 0.8f);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchoredPosition = new Vector2(0f, -220f);
            hintRt.sizeDelta = new Vector2(800f, 40f);

            // 2. HUD Canvas Group
            var hudGo = new GameObject("HUD_CanvasGroup");
            hudGo.transform.SetParent(canvasGo.transform, false);
            var hudRt = hudGo.AddComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.sizeDelta = Vector2.zero;
            var hudCg = hudGo.AddComponent<CanvasGroup>();

            // Hearts Container
            var heartsContainer = new GameObject("HeartsContainer");
            heartsContainer.transform.SetParent(hudGo.transform, false);
            var heartsRt = heartsContainer.AddComponent<RectTransform>();
            heartsRt.anchorMin = new Vector2(0f, 1f);
            heartsRt.anchorMax = new Vector2(0f, 1f);
            heartsRt.pivot = new Vector2(0f, 1f);
            heartsRt.anchoredPosition = new Vector2(35f, -35f);
            heartsRt.sizeDelta = new Vector2(220f, 60f);

            var fullHeartSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/heart_full.png");
            var emptyHeartSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/heart_empty.png");

            var heartImgs = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var hGo = new GameObject("Heart_" + (i + 1));
                hGo.transform.SetParent(heartsContainer.transform, false);
                var hImg = hGo.AddComponent<Image>();
                hImg.sprite = fullHeartSpr;
                var hRt = hGo.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 0.5f);
                hRt.anchorMax = new Vector2(0f, 0.5f);
                hRt.pivot = new Vector2(0f, 0.5f);
                hRt.anchoredPosition = new Vector2(i * 65f, 0f);
                hRt.sizeDelta = new Vector2(54f, 54f);
                heartImgs[i] = hImg;
            }

            var healthHUD = heartsContainer.AddComponent<HealthHUD>();
            var hSo = new SerializedObject(healthHUD);
            var hListProp = hSo.FindProperty("heartImages");
            hListProp.arraySize = 3;
            for (int i = 0; i < 3; i++) hListProp.GetArrayElementAtIndex(i).objectReferenceValue = heartImgs[i];
            hSo.FindProperty("fullHeartSprite").objectReferenceValue = fullHeartSpr;
            hSo.FindProperty("emptyHeartSprite").objectReferenceValue = emptyHeartSpr;
            hSo.ApplyModifiedProperties();

            // 3. Screen Fade Overlay
            var fadeGo = new GameObject("Screen_Fade");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var fadeRt = fadeGo.AddComponent<RectTransform>();
            fadeRt.anchorMin = Vector2.zero;
            fadeRt.anchorMax = Vector2.one;
            fadeRt.sizeDelta = Vector2.zero;
            var fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.color = Color.black;
            var fadeCg = fadeGo.AddComponent<CanvasGroup>();
            fadeCg.alpha = 0f;
            fadeCg.blocksRaycasts = false;
            var screenFade = fadeGo.AddComponent<ScreenFadeOverlay>();

            // 4. Game Over UI
            var goGo = new GameObject("GameOver_CanvasGroup");
            goGo.transform.SetParent(canvasGo.transform, false);
            var goRt = goGo.AddComponent<RectTransform>();
            goRt.anchorMin = Vector2.zero;
            goRt.anchorMax = Vector2.one;
            goRt.sizeDelta = Vector2.zero;
            var goCg = goGo.AddComponent<CanvasGroup>();

            // Panel Content
            var panelGo = new GameObject("PanelContent");
            panelGo.transform.SetParent(goGo.transform, false);
            var panelRt = panelGo.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(500f, 300f);

            var goTitleGo = new GameObject("GameOverTitle");
            goTitleGo.transform.SetParent(panelGo.transform, false);
            var goTitleText = goTitleGo.AddComponent<Text>();
            goTitleText.text = "OYUN BİTTİ";
            goTitleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            goTitleText.fontSize = 52;
            goTitleText.fontStyle = FontStyle.Bold;
            goTitleText.alignment = TextAnchor.MiddleCenter;
            goTitleText.color = new Color(0.92f, 0.2f, 0.25f, 1f);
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
            var rBtnText = rBtnTextGo.AddComponent<Text>();
            rBtnText.text = "YENİDEN DENE";
            rBtnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rBtnText.fontSize = 24;
            rBtnText.fontStyle = FontStyle.Bold;
            rBtnText.alignment = TextAnchor.MiddleCenter;
            rBtnText.color = Color.white;
            var rBtnTextRt = rBtnTextGo.GetComponent<RectTransform>();
            rBtnTextRt.anchorMin = Vector2.zero;
            rBtnTextRt.anchorMax = Vector2.one;
            rBtnTextRt.sizeDelta = Vector2.zero;

            var gameOverUI = goGo.AddComponent<GameOverUI>();
            var goSo = new SerializedObject(gameOverUI);
            goSo.FindProperty("canvasGroup").objectReferenceValue = goCg;
            goSo.FindProperty("btnRestart").objectReferenceValue = rBtn;
            goSo.FindProperty("panelContent").objectReferenceValue = panelGo.transform;
            goSo.ApplyModifiedProperties();

            hudCg.alpha = 0f;
            hudGo.SetActive(false);
            goGo.SetActive(false);

            return (menuCg, btn, hudCg, healthHUD, screenFade, gameOverUI);
        }

        private static void SetupManagers(
            Transform mirrorObj,
            GameObject elevatorRoot,
            CanvasGroup menuGroup,
            Button startBtn,
            ScreenFadeOverlay screenFade,
            RoomManager dungeonRoom,
            GameObject playerObj,
            CanvasGroup hudGroup,
            GameOverUI gameOverUI)
        {
            var managersGo = GameObject.Find("--- MANAGERS ---");
            if (managersGo == null) managersGo = new GameObject("--- MANAGERS ---");

            // Transition Manager
            var transitionMgr = managersGo.GetComponent<ElevatorTransitionManager>();
            if (transitionMgr == null) transitionMgr = managersGo.AddComponent<ElevatorTransitionManager>();

            var tSo = new SerializedObject(transitionMgr);
            tSo.FindProperty("mirrorObject").objectReferenceValue = mirrorObj;
            tSo.FindProperty("elevatorRoot").objectReferenceValue = elevatorRoot;
            tSo.FindProperty("menuCanvasGroup").objectReferenceValue = menuGroup;
            tSo.FindProperty("btnStart").objectReferenceValue = startBtn;
            tSo.FindProperty("screenFade").objectReferenceValue = screenFade;
            tSo.FindProperty("targetCamera").objectReferenceValue = Camera.main;
            tSo.FindProperty("dungeonRoom").objectReferenceValue = dungeonRoom;
            tSo.FindProperty("playerObject").objectReferenceValue = playerObj;
            tSo.FindProperty("hudCanvasGroup").objectReferenceValue = hudGroup;
            tSo.ApplyModifiedProperties();

            // Game Manager
            var gameMgr = managersGo.GetComponent<GameManager>();
            if (gameMgr == null) gameMgr = managersGo.AddComponent<GameManager>();

            var gSo = new SerializedObject(gameMgr);
            gSo.FindProperty("transitionManager").objectReferenceValue = transitionMgr;
            gSo.FindProperty("gameOverUI").objectReferenceValue = gameOverUI;
            gSo.FindProperty("roomManager").objectReferenceValue = dungeonRoom;
            gSo.ApplyModifiedProperties();
        }
    }
}
