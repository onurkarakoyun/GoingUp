using System.Collections.Generic;
using System.IO;
using Elevator.Core.Audio;
using Elevator.Hub;
using TMPro;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Temporary elevator hub (Art/AI/Hub2, hand-drawn): one painted interior instead of the
    /// perspective cabin and mirror, the Conductor in place of the operator, and a parchment button
    /// panel on the right wall. Clicking it opens the big parchment with the floor buttons
    /// (1, -1, -2 drawn; empty sockets for floors not yet installed).
    /// </summary>
    public static partial class ProjectSetup
    {
        private static bool HasHub2 => File.Exists($"{ArtOverrides}/Hub2/Elevator.png");

        // The painted interior covers the hub view (camera ortho HubCamOrtho at HubCamCenter).
        private static float Hub2Height => HubCamOrtho * 2f;

        /// <summary>Art pixel (2035x1080 interior) to world.</summary>
        private static Vector2 Hub2Point(float px, float py)
        {
            float h = Hub2Height, w = h * 2035f / 1080f;
            return HubCamCenter + new Vector2((px / 2035f - 0.5f) * w, (0.5f - py / 1080f) * h);
        }

        private static void BuildHub2Interior(Transform cabin)
        {
            var bg = new GameObject("Interior");
            bg.transform.SetParent(cabin, false);
            bg.transform.position = HubCamCenter;
            var sr = bg.AddComponent<SpriteRenderer>();
            sr.sprite = LoadAiSprite("Hub2/Elevator", Hub2Height, new Vector2(0.5f, 0.5f));
            sr.sortingOrder = -110;
        }

        /// <summary>The Conductor stands on the left, feet just below the frame. Returns the clickable NPC body.</summary>
        private static GameObject BuildHub2Conductor(Transform cabin)
        {
            var go = new GameObject("Conductor");
            go.transform.SetParent(cabin, false);
            go.transform.position = new Vector2(Hub2Point(606f, 0f).x, HubCamCenter.y - HubCamOrtho - 0.4f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadAiSprite("Hub2/Conductor", 4.6f, new Vector2(0.5f, 0f));
            sr.sortingOrder = -40;
            go.AddComponent<HubCharacterIdle>();
            return go;
        }

        /// <summary>The cabin mirror sits in the painted window (art px 656-1361 x 288-565), scaled to its height.</summary>
        private static void FitHub2Mirror(MirrorPortal mirror)
        {
            if (mirror == null) return;
            Transform root = mirror.transform;
            Transform glass = root.Find("GlassMask");
            if (glass == null) return;
            Vector2 a = Hub2Point(656f, 565f), b = Hub2Point(1361f, 288f);
            Vector2 window = b - a;
            float scale = window.y / Mathf.Max(0.01f, glass.localScale.y);
            root.localScale = root.localScale * scale;
            root.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, root.position.z);
        }

        /// <summary>The player, seen from behind (Art/AI/Player_Up), beside the Conductor.</summary>
        private static void BuildHub2Player(Transform cabin)
        {
            // The in-game sprite as imported for the player (never re-imported here, or the floors'
            // player would change size); scaled up on the transform instead.
            Sprite back = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtOverrides}/Player_Up.png");
            if (back == null) return;
            const float height = 3.2f;
            float k = height / Mathf.Max(0.01f, back.bounds.size.y);
            float feetBelowPivot = (back.pivot.y / back.rect.height) * height; // the pivot sits above the feet
            var go = new GameObject("Player_Back");
            go.transform.SetParent(cabin, false);
            go.transform.localScale = Vector3.one * k;
            go.transform.position = new Vector2(Hub2Point(1080f, 0f).x, HubCamCenter.y - HubCamOrtho - 0.25f + feetBelowPivot);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = back;
            sr.sortingOrder = -42;
            go.AddComponent<HubCharacterIdle>();
        }

        private static ElevatorPanel BuildHub2Panel(Transform cabin, Assets a)
        {
            var panelGo = new GameObject("ElevatorPanel");
            panelGo.transform.SetParent(cabin, false);

            // ---- On the wall: the small parchment on the right inner wall; click to open.
            Sprite wallSprite = LoadAiSprite("Hub2/Panel_Wall", 1.66f, new Vector2(0.5f, 0.5f));
            var wallHit = new GameObject("Wall_Surface") { layer = LayerMask.NameToLayer(InteractableLayer) };
            wallHit.transform.SetParent(panelGo.transform, false);
            wallHit.transform.position = Hub2Point(307f, 384f); // left wall, where the old panel was
            var wallSr = wallHit.AddComponent<SpriteRenderer>();
            wallSr.sprite = wallSprite;
            wallSr.sortingOrder = -90;
            var wallCol = wallHit.AddComponent<BoxCollider2D>();
            wallCol.size = wallSprite.bounds.size;
            SpriteRenderer wallGlow = CreateOutlineRenderer(wallHit.transform, "Outline", wallSprite, -91);
            wallGlow.transform.localScale = new Vector3(1.12f, 1.06f, 1f);
            var wallSurface = wallHit.AddComponent<ElevatorPanelSurface>();
            var wallOutline = wallHit.AddComponent<WorldHoverOutline>();
            SetOutlines(wallOutline, wallGlow);

            // ---- Close-up: the big parchment with the buttons over a dark backdrop (laid out for ortho 5).
            var closeUp = new GameObject("CloseUp");
            closeUp.transform.SetParent(panelGo.transform, false);
            closeUp.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 500;
            closeUp.transform.position = new Vector3(HubCamCenter.x, HubCamCenter.y, 0f);
            closeUp.transform.localScale = Vector3.one * (HubCamOrtho / 5f);
            var backdropGo = new GameObject("Backdrop") { layer = LayerMask.NameToLayer(InteractableLayer) };
            backdropGo.transform.SetParent(closeUp.transform, false);
            Vector2 px1 = GetWhiteSprite().bounds.size;
            backdropGo.transform.localScale = new Vector3(60f / px1.x, 30f / px1.y, 1f);
            var backdropSr = backdropGo.AddComponent<SpriteRenderer>();
            backdropSr.sprite = GetWhiteSprite();
            backdropSr.sharedMaterial = GetUnlitMaterial("Mat_Backdrop", GetWhiteSprite().texture);
            backdropSr.color = new Color(0f, 0f, 0f, 0.8f);
            backdropSr.sortingOrder = -10;
            backdropGo.AddComponent<BoxCollider2D>();
            var backdrop = backdropGo.AddComponent<ElevatorPanelSurface>();

            var content = new GameObject("Content").transform;
            content.SetParent(closeUp.transform, false);
            content.localPosition = new Vector3(-5.2f, 0f, 0f); // left of the screen, like the old panel
            const float panelHeight = 8.6f;
            Sprite big = LoadAiSprite("Hub2/Panel_Big", panelHeight, new Vector2(0.5f, 0.5f));
            float panelWidth = panelHeight * big.rect.width / big.rect.height;
            var plate = new GameObject("Plate");
            plate.transform.SetParent(content, false);
            var plateSr = plate.AddComponent<SpriteRenderer>();
            plateSr.sprite = big;
            plateSr.sortingOrder = 0;

            var surfaceGo = new GameObject("Surface") { layer = LayerMask.NameToLayer(InteractableLayer) };
            surfaceGo.transform.SetParent(content, false);
            var surfaceCol = surfaceGo.AddComponent<BoxCollider2D>();
            surfaceCol.size = new Vector2(panelWidth, panelHeight);
            var surface = surfaceGo.AddComponent<ElevatorPanelSurface>();
            SpriteRenderer plateOutline = CreateOutlineRenderer(content, "Plate_Outline", big, -1);
            plateOutline.transform.localScale = new Vector3(1.04f, 1.025f, 1f);
            var panelOutline = surfaceGo.AddComponent<WorldHoverOutline>();
            SetOutlines(panelOutline, plateOutline);

            Vector2 PanelPoint(float u, float vTop) => new Vector2((u - 0.5f) * panelWidth, (0.5f - vTop) * panelHeight);

            Sprite blank = LoadAiSprite("Hub2/Button_Blank", 1f, new Vector2(0.5f, 0.5f));
            var drawn = new Dictionary<string, Sprite>
            {
                ["Floor_1"] = LoadAiSprite("Hub2/Button_1", 1f, new Vector2(0.5f, 0.5f)),
                ["Floor_M1"] = LoadAiSprite("Hub2/Button_M1", 1f, new Vector2(0.5f, 0.5f)),
                ["Floor_M2"] = LoadAiSprite("Hub2/Button_M2", 1f, new Vector2(0.5f, 0.5f)),
            };
            float[] cols = { 0.31f, 0.69f };
            float[] rows = { 0.28f, 0.44f, 0.6f, 0.76f };
            string[] slotFloors = { "Floor_5", "Floor_4", "Floor_3", "Floor_2", "Floor_1", "Floor_M1", "Floor_M2" };
            var buttons = new List<ElevatorButton>();
            for (int i = 0; i < slotFloors.Length; i++)
            {
                var floorSo = Load<ElevatorFloorSO>($"{DataHub}/Floors/{slotFloors[i]}.asset");
                Vector2 at = i == slotFloors.Length - 1 && slotFloors.Length % 2 == 1
                    ? PanelPoint(0.5f, rows[i / 2]) // the last one centred under the others
                    : PanelPoint(cols[i % 2], rows[i / 2]);
                drawn.TryGetValue(slotFloors[i], out Sprite own);
                buttons.Add(CreatePaperFloorButton(content, floorSo, at, own != null ? own : blank, blank, own == null));
            }

            // Floor display: ink on the parchment's top.
            var displayGo = new GameObject("FloorDisplay");
            displayGo.transform.SetParent(content, false);
            displayGo.transform.localPosition = PanelPoint(0.5f, 0.13f);
            var display = displayGo.AddComponent<TextMeshPro>();
            display.text = "--";
            display.fontSize = 7f;
            display.alignment = TextAlignmentOptions.Center;
            display.color = new Color(0.28f, 0.13f, 0.06f);
            display.rectTransform.sizeDelta = new Vector2(3f, 1f);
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

        // A drawn brass button: the number is painted on it (no label) unless it is an empty socket.
        private static ElevatorButton CreatePaperFloorButton(Transform parent, ElevatorFloorSO floor, Vector2 local,
                                                             Sprite installed, Sprite missing, bool needsLabel)
        {
            const float diameter = 1.45f;
            var go = new GameObject($"Button_{floor.Label}") { layer = LayerMask.NameToLayer(InteractableLayer) };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.AddComponent<CircleCollider2D>().radius = diameter * 0.5f;

            var socketGo = new GameObject("Socket");
            socketGo.transform.SetParent(go.transform, false);
            socketGo.transform.localScale = Vector3.one * (diameter / installed.bounds.size.x);
            var socket = socketGo.AddComponent<SpriteRenderer>();
            socket.sprite = installed;
            socket.sortingOrder = 5;
            SpriteRenderer socketOutline = CreateOutlineRenderer(socketGo.transform, "Outline", installed, 4);
            socketOutline.transform.localScale = Vector3.one * 1.14f;
            var outline = go.AddComponent<WorldHoverOutline>();
            SetOutlines(outline, socketOutline);

            var button = go.AddComponent<ElevatorButton>();
            Set(button, "floor", floor);
            Set(button, "socket", socket);
            Set(button, "installedSprite", installed);
            Set(button, "missingSprite", missing);
            Set(button, "outline", outline);
            if (needsLabel)
            {
                var labelGo = new GameObject("Label");
                labelGo.transform.SetParent(go.transform, false);
                var label = labelGo.AddComponent<TextMeshPro>();
                label.text = floor.Label;
                label.fontSize = 7f;
                label.alignment = TextAlignmentOptions.Center;
                label.rectTransform.sizeDelta = new Vector2(1.2f, 1f);
                label.sortingOrder = 6;
                Set(button, "label", label);
                Set(button, "availableLabel", new Color(0.22f, 0.12f, 0.05f));
                Set(button, "lockedLabel", new Color(0.22f, 0.12f, 0.05f, 0.5f));
            }
            AudioSetup.SetCue(button, "hoverSound", SoundId.UiHover);
            AudioSetup.SetCue(button, "pressSound", SoundId.UiClick);
            AudioSetup.SetCue(button, "deniedSound", SoundId.UiClick);
            return button;
        }
    }
}
