using System.Collections.Generic;
using Elevator.Core.Audio;
using Elevator.Rooms;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Elevator.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Scrap vending machines: one baked into every normal room, a random few kept per run.</summary>
    public static partial class ProjectSetup
    {
        private const float VendHeight = 2.4f;
        // Middle-shelf compartment centres in sprite pixels (308 x 514, pivot bottom-centre).
        private static readonly Vector2[] VendSlotPx = { new Vector2(125f, 225f), new Vector2(191f, 225f), new Vector2(256f, 225f) };
        private const float VendSpriteW = 308f, VendSpriteH = 514f;

        /// <summary>Against the north wall, beside the door gap; side alternates by cell.</summary>
        private static VendingMachine BuildVendingMachine(Transform room, Vector2 c, Vector2Int cell, FloorAssets f)
        {
            Sprite sprite = LoadAiSprite("Props/Vending_Machine", VendHeight, new Vector2(0.5f, 0f));
            if (sprite == null) return null;
            float side = (cell.x + cell.y) % 2 == 0 ? -1f : 1f;
            Vector2 basePos = c + new Vector2(side * 3.4f, RoomH * 0.5f - WallT * 0.5f - WallFaceHeight - 1.15f);

            var root = new GameObject("VendingMachine");
            root.transform.SetParent(room, false);
            root.transform.position = basePos;

            var art = new GameObject("Art");
            art.transform.SetParent(root.transform, false);
            art.AddComponent<SortingGroup>().sortingOrder = 10;
            var body = art.AddComponent<SpriteRenderer>();
            body.sprite = sprite;
            body.sortingOrder = 0;

            var blocker = new GameObject("Base") { layer = LayerMask.NameToLayer(ObstaclesLayer) };
            blocker.transform.SetParent(root.transform, false);
            var box = blocker.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.3f, 0.45f);
            box.offset = new Vector2(0f, 0.22f);

            float k = VendHeight / VendSpriteH;
            Sprite white = GetWhiteSprite();
            var slots = new VendingSlot[VendSlotPx.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                Vector2 local = new Vector2((VendSlotPx[i].x - VendSpriteW * 0.5f) * k, (VendSpriteH - VendSlotPx[i].y) * k);
                var slotGo = new GameObject($"Slot_{i}");
                slotGo.transform.SetParent(art.transform, false);
                slotGo.transform.localPosition = local;

                var glow = new GameObject("Highlight");
                glow.transform.SetParent(slotGo.transform, false);
                glow.transform.localScale = new Vector3(0.28f, 0.26f, 1f);
                var glowSr = glow.AddComponent<SpriteRenderer>();
                glowSr.sprite = white;
                glowSr.color = new Color(1f, 0.78f, 0.35f, 0.28f);
                glowSr.sortingOrder = 1;
                glowSr.enabled = false;

                var icon = new GameObject("Icon");
                icon.transform.SetParent(slotGo.transform, false);
                var iconSr = icon.AddComponent<SpriteRenderer>();
                iconSr.sortingOrder = 2;

                var slot = slotGo.AddComponent<VendingSlot>();
                Set(slot, "icon", iconSr);
                Set(slot, "highlight", glowSr);
                slots[i] = slot;
            }

            var lampGo = new GameObject("Lamp");
            lampGo.transform.SetParent(root.transform, false);
            lampGo.transform.localPosition = new Vector3(0f, (VendSpriteH - 45f) * k, 0f);
            var lamp = lampGo.AddComponent<Light2D>();
            lamp.lightType = Light2D.LightType.Point;
            lamp.color = new Color(1f, 0.68f, 0.3f);
            lamp.intensity = 0f;
            lamp.pointLightOuterRadius = 1.8f;
            lamp.pointLightInnerRadius = 0.15f;

            var infoGo = new GameObject("Info");
            infoGo.transform.SetParent(root.transform, false);
            infoGo.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            var info = infoGo.AddComponent<TextMeshPro>();
            FontSetup.UseBody(info);
            info.fontSize = 3.2f;
            info.alignment = TextAlignmentOptions.Top;
            info.textWrappingMode = TextWrappingModes.Normal;
            info.rectTransform.sizeDelta = new Vector2(6.5f, 1.6f);
            info.color = Color.white;
            info.sortingOrder = 60;
            info.text = "";

            var machine = root.AddComponent<VendingMachine>();
            Set(machine, "pool", f.A.ItemDatabase);
            Set(machine, "runState", f.A.RunState);
            Set(machine, "healIcon", LoadAiSprite("Hud_Heart", 0.5f, new Vector2(0.5f, 0.5f)));
            Set(machine, "body", body);
            Set(machine, "lamp", lamp);
            Set(machine, "info", info);
            SetArray(machine, "slots", slots);
            Set(machine, "shadowSprite", ShadowSprite());
            Set(machine, "glowSprite", GetSoftDiscSprite());
            Set(machine, "scrapIcon", PaintSprite("Scrap_Bit", new IconCanvas(32, 32), PaintScrapBit, new Vector2(0.5f, 0.5f), 80f));
            Set(machine, "priceFont", FontSetup.Display);
            AudioSetup.SetCue(machine, "buySound", SoundId.VendBuy);
            AudioSetup.SetCue(machine, "denySound", SoundId.VendDeny);
            AudioSetup.SetCue(machine, "dropSound", SoundId.ItemPickup);
            return machine;
        }

        /// <summary>Screen-space card for whatever the player can use with E (shop offers).</summary>
        private static void BuildInteractPrompt(Transform ui)
        {
            Canvas canvas = NewOverlayCanvas(ui, "Prompt_Canvas", 60, false);
            var root = new GameObject("InteractPrompt", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)root.transform, 0f);
            root.AddComponent<CanvasGroup>();

            Sprite plate = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Image card = CreateImage(root.transform, "Card", plate, new Color(0.07f, 0.06f, 0.05f, 0.94f), false);
            card.type = Image.Type.Sliced;
            card.raycastTarget = false;
            RectTransform crt = card.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.sizeDelta = new Vector2(460f, 150f);
            Image rim = CreateImage(card.transform, "Rim", null, new Color(0.85f, 0.6f, 0.25f, 0.9f), false);
            rim.raycastTarget = false;
            RectTransform rrt = rim.rectTransform;
            rrt.anchorMin = new Vector2(0f, 1f);
            rrt.anchorMax = new Vector2(1f, 1f);
            rrt.pivot = new Vector2(0.5f, 1f);
            rrt.sizeDelta = new Vector2(0f, 3f);
            rrt.anchoredPosition = Vector2.zero;

            Color amber = new Color(1f, 0.8f, 0.45f);
            TextMeshProUGUI title = CreateUiText(card.transform, "Title", "", 30f, amber);
            title.alignment = TextAlignmentOptions.Center;
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.Normal;
            TextMeshProUGUI body = CreateUiText(card.transform, "Body", "", 21f, new Color(0.9f, 0.88f, 0.84f));
            FontSetup.UseBody(body);
            body.alignment = TextAlignmentOptions.Center;
            body.textWrappingMode = TextWrappingModes.Normal;
            TextMeshProUGUI action = CreateUiText(card.transform, "Action", "", 24f, Color.white);
            action.alignment = TextAlignmentOptions.Center;
            foreach (TextMeshProUGUI t in new[] { title, body, action })
            {
                t.enableAutoSizing = false;
                t.overflowMode = TextOverflowModes.Overflow;
                t.raycastTarget = false;
                // Keep the UI skin pass from shrinking these: the card grows instead.
                t.gameObject.AddComponent<ContentSizeFitter>().enabled = false;
            }

            var hud = root.AddComponent<InteractPromptHUD>();
            Set(hud, "card", crt);
            Set(hud, "title", title);
            Set(hud, "body", body);
            Set(hud, "action", action);
        }

        private static void BuildVendingDirector(Transform systems, List<VendingMachine> machines)
        {
            machines.RemoveAll(m => m == null);
            if (machines.Count == 0) return;
            var go = new GameObject("VendingDirector");
            go.transform.SetParent(systems, false);
            var director = go.AddComponent<VendingDirector>();
            SetArray(director, "machines", machines.ToArray());
        }
    }
}
