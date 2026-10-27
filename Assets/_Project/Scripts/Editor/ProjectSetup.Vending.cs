using System.Collections.Generic;
using Elevator.Core.Audio;
using Elevator.Rooms;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
                var col = slotGo.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.29f, 0.27f);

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
            AudioSetup.SetCue(machine, "buySound", SoundId.VendBuy);
            AudioSetup.SetCue(machine, "denySound", SoundId.VendDeny);
            AudioSetup.SetCue(machine, "hoverSound", SoundId.UiHover);
            return machine;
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
