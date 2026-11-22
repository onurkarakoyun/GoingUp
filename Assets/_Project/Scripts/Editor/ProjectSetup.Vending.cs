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
    }
}
