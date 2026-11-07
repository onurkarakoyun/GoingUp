using Elevator.Core.Audio;
using Elevator.Menu;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Hades-style OPTIONS plate, PLAY save-slot screen and the cutscene overlay.</summary>
    public static partial class ProjectSetup
    {
        private static readonly Color OptAmber = new Color(1f, 0.8f, 0.45f);
        private static readonly Color OptText = new Color(0.9f, 0.86f, 0.8f);
        private static readonly Color OptRed = new Color(0.86f, 0.2f, 0.16f);

        /// <summary>A text-only menu entry (Hades style): label brightens/reddens on hover.</summary>
        private static Button TextButton(Transform parent, string name, string key, string fallback, Vector2 pos, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Anchor((RectTransform)go.transform, new Vector2(0.5f, 1f), pos, size);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            var b = go.AddComponent<Button>();
            TextMeshProUGUI label = CreateUiText(go.transform, "Label", fallback, fontSize, Color.white);
            Stretch(label.rectTransform, 0f);
            label.fontStyle = FontStyles.Bold;
            if (!string.IsNullOrEmpty(key)) Localize(label, key);
            b.targetGraphic = label;
            ColorBlock c = b.colors;
            c.normalColor = OptText;
            c.highlightedColor = OptRed * 1.25f;
            c.selectedColor = OptText;
            c.pressedColor = OptRed;
            c.colorMultiplier = 1f;
            b.colors = c;
            return b;
        }

        private static Image Plate(Transform parent, string name, Vector2 size, Sprite uiSprite)
        {
            Image plate = CreateImage(parent, name, uiSprite, new Color(0.1f, 0.085f, 0.075f, 0.97f), false);
            plate.type = Image.Type.Sliced;
            Anchor(plate.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return plate;
        }

        // =============================================================== OPTIONS

        internal static OptionsPanel BuildOptionsPanel(Transform canvas, Assets a, Sprite uiSprite)
        {
            var rootGo = new GameObject("OptionsPanel", typeof(RectTransform));
            rootGo.transform.SetParent(canvas, false);
            Stretch((RectTransform)rootGo.transform, 0f);
            rootGo.AddComponent<CanvasGroup>();
            Image dim = rootGo.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);

            Image plate = Plate(rootGo.transform, "Plate", new Vector2(760f, 820f), uiSprite);
            Transform p = plate.transform;
            TextMeshProUGUI header = CreateUiText(p, "Header", "OPTIONS", 46f, OptAmber);
            header.fontStyle = FontStyles.Bold;
            header.characterSpacing = 12f;
            Anchor(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(640f, 70f));
            Image rule = CreateImage(p, "Rule", null, new Color(0.75f, 0.55f, 0.25f, 0.7f), false);
            Anchor(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(560f, 3f));

            GameObject Page(string name)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(p, false);
                Stretch((RectTransform)go.transform, 0f);
                return go;
            }

            // ---- list
            GameObject list = Page("List");
            Button settings = TextButton(list.transform, "Settings", "ui.options.settings", "SETTINGS", new Vector2(0f, -190f), new Vector2(520f, 70f), 40f);
            Button controls = TextButton(list.transform, "Controls", "ui.options.controls", "CONTROLS", new Vector2(0f, -280f), new Vector2(520f, 70f), 40f);
            Button languages = TextButton(list.transform, "Languages", "ui.options.languages", "LANGUAGES", new Vector2(0f, -420f), new Vector2(520f, 70f), 40f);
            Button credits = TextButton(list.transform, "Credits", "ui.options.credits", "CREDITS", new Vector2(0f, -510f), new Vector2(520f, 70f), 40f);
            Button close = TextButton(list.transform, "Close", "ui.common.back", "BACK", new Vector2(0f, -680f), new Vector2(320f, 64f), 32f);

            // ---- settings
            GameObject settingsPage = Page("SettingsPage");
            Slider Row(string name, string key, string fallback, float y)
            {
                TextMeshProUGUI label = LocText(settingsPage.transform, name + "_Label", key, fallback, 30f, OptText);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                Anchor(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(-150f, y), new Vector2(320f, 50f));
                return CreateSlider(settingsPage.transform, name, uiSprite, OptAmber, new Vector2(0.5f, 1f), new Vector2(160f, y), new Vector2(280f, 26f));
            }
            Slider master = Row("Master", "ui.settings.master", "Master", -200f);
            Slider music = Row("Music", "ui.settings.music", "Music", -280f);
            Slider sfx = Row("Sfx", "ui.settings.sfx", "Effects", -360f);
            Slider shake = Row("Shake", "ui.settings.shake", "Screen shake", -440f);

            // ---- controls
            GameObject controlsPage = Page("ControlsPage");
            (string action, string part, string key, string fallback)[] binds =
            {
                ("Move", "up", "ui.controls.up", "Move up"),
                ("Move", "down", "ui.controls.down", "Move down"),
                ("Move", "left", "ui.controls.left", "Move left"),
                ("Move", "right", "ui.controls.right", "Move right"),
                ("Fire", "", "ui.controls.attack", "Attack"),
                ("SkillMobility", "", "ui.controls.mobility", "Mobility skill"),
                ("SkillControl", "", "ui.controls.control", "Control skill"),
                ("SkillUtility", "", "ui.controls.utility", "Utility skill"),
                ("Interact", "", "ui.controls.interact", "Interact / buy"),
                ("Map", "", "ui.controls.items", "Items & stats (hold)"),
                ("MapZoom", "", "ui.controls.map", "Big map (hold)")
            };
            var rows = new RebindRow[binds.Length];
            for (int i = 0; i < binds.Length; i++)
            {
                float y = -150f - i * 46f;
                var rowGo = new GameObject($"Bind_{binds[i].action}_{binds[i].part}", typeof(RectTransform));
                rowGo.transform.SetParent(controlsPage.transform, false);
                Anchor((RectTransform)rowGo.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(620f, 42f));
                TextMeshProUGUI label = LocText(rowGo.transform, "Label", binds[i].key, binds[i].fallback, 25f, OptText);
                FontSetup.UseBody(label);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                Anchor(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(380f, 42f));
                label.rectTransform.pivot = new Vector2(0f, 0.5f);
                Button keyButton = CreateUiButton(rowGo.transform, "Key", "-", uiSprite, new Color(0.22f, 0.18f, 0.14f));
                RectTransform krt = (RectTransform)keyButton.transform;
                krt.anchorMin = krt.anchorMax = krt.pivot = new Vector2(1f, 0.5f);
                krt.anchoredPosition = Vector2.zero;
                krt.sizeDelta = new Vector2(220f, 38f);
                TextMeshProUGUI keyLabel = keyButton.GetComponentInChildren<TextMeshProUGUI>();
                keyLabel.color = OptAmber;
                keyLabel.fontSize = 22f;
                var row = rowGo.AddComponent<RebindRow>();
                Set(row, "actionName", binds[i].action);
                Set(row, "compositePart", binds[i].part);
                Set(row, "keyLabel", keyLabel);
                Set(row, "keyButton", keyButton);
                rows[i] = row;
            }
            Button reset = TextButton(controlsPage.transform, "Reset", "ui.controls.reset", "RESET TO DEFAULTS", new Vector2(0f, -665f), new Vector2(420f, 50f), 26f);

            // ---- languages
            GameObject languagesPage = Page("LanguagesPage");
            Button tr = CreateUiButton(languagesPage.transform, "Turkish", "TÜRKÇE", uiSprite, new Color(0.25f, 0.2f, 0.17f));
            Anchor((RectTransform)tr.transform, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(360f, 70f));
            Button en = CreateUiButton(languagesPage.transform, "English", "ENGLISH", uiSprite, new Color(0.25f, 0.2f, 0.17f));
            Anchor((RectTransform)en.transform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(360f, 70f));
            foreach (Button b in new[] { tr, en })
            {
                TextMeshProUGUI l = b.GetComponentInChildren<TextMeshProUGUI>();
                l.fontSize = 32f;
                l.color = OptAmber;
            }

            // ---- credits
            GameObject creditsPage = Page("CreditsPage");
            TextMeshProUGUI creditsText = LocText(creditsPage.transform, "Text", "ui.credits.body", "GOING UP (WITHOUT YOU)!", 26f, OptText);
            FontSetup.UseBody(creditsText);
            creditsText.alignment = TextAlignmentOptions.Top;
            creditsText.textWrappingMode = TextWrappingModes.Normal;
            Anchor(creditsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(600f, 500f));

            Button back = TextButton(p, "Back", "ui.common.back", "BACK", new Vector2(0f, -740f), new Vector2(320f, 56f), 30f);

            var panel = rootGo.AddComponent<OptionsPanel>();
            Set(panel, "plate", plate.rectTransform);
            Set(panel, "header", header);
            Set(panel, "listPage", list);
            Set(panel, "settingsPage", settingsPage);
            Set(panel, "controlsPage", controlsPage);
            Set(panel, "languagesPage", languagesPage);
            Set(panel, "creditsPage", creditsPage);
            Set(panel, "settingsButton", settings);
            Set(panel, "controlsButton", controls);
            Set(panel, "languagesButton", languages);
            Set(panel, "creditsButton", credits);
            Set(panel, "closeButton", close);
            Set(panel, "masterSlider", master);
            Set(panel, "musicSlider", music);
            Set(panel, "sfxSlider", sfx);
            Set(panel, "shakeSlider", shake);
            Set(panel, "input", a.InputReader);
            SetArray(panel, "rebindRows", rows);
            Set(panel, "resetBindingsButton", reset);
            Set(panel, "turkishButton", tr);
            Set(panel, "englishButton", en);
            Set(panel, "backButton", back);
            AudioSetup.SetCue(panel, "clickSound", SoundId.UiClick);
            return panel;
        }

        // =============================================================== SAVE SLOTS

        private static SaveSlotPanel BuildSaveSlotPanel(Transform canvas, Sprite uiSprite)
        {
            var rootGo = new GameObject("SaveSlotPanel", typeof(RectTransform));
            rootGo.transform.SetParent(canvas, false);
            Stretch((RectTransform)rootGo.transform, 0f);
            rootGo.AddComponent<CanvasGroup>();
            Image dim = rootGo.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);

            Image plate = Plate(rootGo.transform, "Plate", new Vector2(1560f, 860f), uiSprite);
            Transform p = plate.transform;
            TextMeshProUGUI title = LocText(p, "Title", "ui.slots.title", "PLAY", 56f, OptAmber);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 16f;
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(800f, 76f));
            TextMeshProUGUI sub = LocText(p, "Subtitle", "ui.slots.subtitle", "Choose a save slot to begin", 24f, new Color(0.75f, 0.7f, 0.62f));
            FontSetup.UseBody(sub);
            Anchor(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(900f, 36f));

            var cards = new SaveSlotPanel.SlotCard[Elevator.Core.Save.SaveSlots.Count];
            const float cw = 330f, ch = 560f, gap = 30f;
            float x0 = -(cards.Length - 1) * (cw + gap) / 2f;
            for (int i = 0; i < cards.Length; i++)
            {
                var cardGo = new GameObject($"Slot_{i + 1}", typeof(RectTransform));
                cardGo.transform.SetParent(p, false);
                var crt = (RectTransform)cardGo.transform;
                Anchor(crt, new Vector2(0.5f, 0.5f), new Vector2(x0 + i * (cw + gap), -10f), new Vector2(cw, ch));
                Image bg = cardGo.AddComponent<Image>();
                bg.sprite = uiSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(0.06f, 0.05f, 0.045f, 1f);
                var button = cardGo.AddComponent<Button>();
                button.targetGraphic = bg;
                ColorBlock cb = button.colors;
                cb.highlightedColor = new Color(1.9f, 1.6f, 1.2f);
                cb.pressedColor = new Color(1.4f, 1.2f, 1f);
                button.colors = cb;
                TextMeshProUGUI num = CreateUiText(cardGo.transform, "Number", $"{i + 1}", 30f, new Color(0.6f, 0.5f, 0.38f));
                Anchor(num.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(80f, 40f));
                num.raycastTarget = false;

                var filled = new GameObject("Filled", typeof(RectTransform));
                filled.transform.SetParent(cardGo.transform, false);
                Stretch((RectTransform)filled.transform, 0f);
                Image badge = CreateImage(filled.transform, "Badge", GetCircleSprite(), new Color(0.78f, 0.56f, 0.2f), false);
                Anchor(badge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(70f, 70f));
                badge.raycastTarget = false;
                Image badgeInner = CreateImage(badge.transform, "Inner", GetCircleSprite(), new Color(0.18f, 0.12f, 0.07f), false);
                Stretch(badgeInner.rectTransform, 8f);
                badgeInner.raycastTarget = false;
                TextMeshProUGUI details = CreateUiText(filled.transform, "Details", "", 22f, OptText);
                FontSetup.UseBody(details);
                details.alignment = TextAlignmentOptions.TopLeft;
                details.textWrappingMode = TextWrappingModes.Normal;
                details.raycastTarget = false;
                Anchor(details.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(cw - 50f, ch - 240f));
                details.gameObject.AddComponent<ContentSizeFitter>().enabled = false; // keep its size: no autosize pass

                var empty = new GameObject("Empty", typeof(RectTransform));
                empty.transform.SetParent(cardGo.transform, false);
                Stretch((RectTransform)empty.transform, 0f);
                TextMeshProUGUI emptyText = LocText(empty.transform, "Text", "ui.slots.empty", "( EMPTY SAVE SLOT )", 24f, new Color(0.62f, 0.58f, 0.52f));
                Stretch(emptyText.rectTransform, 20f);
                emptyText.raycastTarget = false;

                Button del = CreateUiButton(cardGo.transform, "Delete", "DELETE", uiSprite, new Color(0.38f, 0.1f, 0.08f));
                Anchor((RectTransform)del.transform, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(150f, 40f));
                TextMeshProUGUI delLabel = del.GetComponentInChildren<TextMeshProUGUI>();
                delLabel.fontSize = 20f;
                delLabel.color = new Color(1f, 0.8f, 0.7f);
                Localize(delLabel, "ui.slots.delete");

                cards[i] = new SaveSlotPanel.SlotCard { Button = button, FilledRoot = filled, EmptyRoot = empty, Details = details, Root = crt, DeleteButton = del };
            }
            TextMeshProUGUI note = LocText(p, "Note", "ui.slots.note", "Progress saves automatically whenever you return to the elevator.", 20f, new Color(0.6f, 0.56f, 0.5f));
            FontSetup.UseBody(note);
            Anchor(note.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(1100f, 30f));
            Button back = TextButton(p, "Back", "ui.common.back", "BACK", new Vector2(0f, -800f), new Vector2(260f, 50f), 28f);

            // ---- popup
            var popGo = new GameObject("Popup", typeof(RectTransform));
            popGo.transform.SetParent(rootGo.transform, false);
            Stretch((RectTransform)popGo.transform, 0f);
            var popGroup = popGo.AddComponent<CanvasGroup>();
            Image popDim = popGo.AddComponent<Image>();
            popDim.color = new Color(0f, 0f, 0f, 0.65f);
            Image box = Plate(popGo.transform, "Box", new Vector2(640f, 380f), uiSprite);
            TextMeshProUGUI popTitle = CreateUiText(box.transform, "Title", "SLOT 1", 40f, OptAmber);
            popTitle.fontStyle = FontStyles.Bold;
            Anchor(popTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(560f, 56f));
            TextMeshProUGUI popBody = CreateUiText(box.transform, "Body", "", 24f, OptText);
            FontSetup.UseBody(popBody);
            popBody.textWrappingMode = TextWrappingModes.Normal;
            Anchor(popBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(560f, 90f));
            Button cont = CreateUiButton(box.transform, "Continue", "CONTINUE", uiSprite, new Color(0.25f, 0.2f, 0.15f));
            Anchor((RectTransform)cont.transform, new Vector2(0.5f, 0f), new Vector2(-140f, 90f), new Vector2(250f, 64f));
            Button restart = CreateUiButton(box.transform, "Restart", "START OVER", uiSprite, new Color(0.42f, 0.13f, 0.1f));
            Anchor((RectTransform)restart.transform, new Vector2(0.5f, 0f), new Vector2(140f, 90f), new Vector2(250f, 64f));
            foreach (Button b in new[] { cont, restart })
            {
                TextMeshProUGUI l = b.GetComponentInChildren<TextMeshProUGUI>();
                l.color = OptAmber;
                l.fontSize = 26f;
            }
            Button popBack = TextButton(box.transform, "Back", "ui.common.back", "BACK", new Vector2(0f, -330f), new Vector2(220f, 40f), 24f);

            var panel = rootGo.AddComponent<SaveSlotPanel>();
            Set(panel, "plate", plate.rectTransform);
            var so = new SerializedObject(panel);
            SerializedProperty arr = so.FindProperty("cards");
            arr.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++)
            {
                SerializedProperty e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Button").objectReferenceValue = cards[i].Button;
                e.FindPropertyRelative("FilledRoot").objectReferenceValue = cards[i].FilledRoot;
                e.FindPropertyRelative("EmptyRoot").objectReferenceValue = cards[i].EmptyRoot;
                e.FindPropertyRelative("Details").objectReferenceValue = cards[i].Details;
                e.FindPropertyRelative("Root").objectReferenceValue = cards[i].Root;
                e.FindPropertyRelative("DeleteButton").objectReferenceValue = cards[i].DeleteButton;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(panel, "backButton", back);
            Set(panel, "popup", popGroup);
            Set(panel, "popupTitle", popTitle);
            Set(panel, "popupBody", popBody);
            Set(panel, "continueButton", cont);
            Set(panel, "continueLabel", cont.GetComponentInChildren<TextMeshProUGUI>());
            Set(panel, "restartButton", restart);
            Set(panel, "restartLabel", restart.GetComponentInChildren<TextMeshProUGUI>());
            Set(panel, "popupBackButton", popBack);
            AudioSetup.SetCue(panel, "clickSound", SoundId.UiClick);
            return panel;
        }

        // =============================================================== CUTSCENES

        internal static CutscenePlayer BuildCutscenePlayer(Transform parent)
        {
            Canvas canvas = NewOverlayCanvas(parent, "Cutscene_Canvas", 1100, true); // above the scene fader
            var rootGo = new GameObject("CutscenePlayer", typeof(RectTransform));
            rootGo.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)rootGo.transform, 0f);
            rootGo.AddComponent<CanvasGroup>();
            Image black = rootGo.AddComponent<Image>();
            black.color = Color.black;

            var frame = new GameObject("Frame", typeof(RectTransform));
            frame.transform.SetParent(rootGo.transform, false);
            Stretch((RectTransform)frame.transform, 0f);
            frame.AddComponent<RectMask2D>();
            RawImage Img(string name)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(frame.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                var img = go.AddComponent<RawImage>();
                img.raycastTarget = false;
                return img;
            }
            RawImage a = Img("ImageA");
            RawImage b = Img("ImageB");

            var bar = new GameObject("CaptionBar", typeof(RectTransform));
            bar.transform.SetParent(rootGo.transform, false);
            var brt = (RectTransform)bar.transform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.sizeDelta = new Vector2(0f, 230f);
            Image shade = bar.AddComponent<Image>();
            shade.sprite = PaintSprite("Cutscene_Shade", new IconCanvas(4, 64), c =>
            {
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 4; x++)
                        c.Px[y * c.W + x] = new Color(0f, 0f, 0f, Mathf.Pow(1f - y / 63f, 1.4f) * 0.9f);
            }, new Vector2(0.5f, 0.5f));
            shade.raycastTarget = false;
            TextMeshProUGUI caption = CreateUiText(bar.transform, "Caption", "", 34f, new Color(0.95f, 0.92f, 0.86f));
            FontSetup.UseBody(caption);
            caption.alignment = TextAlignmentOptions.Center;
            caption.textWrappingMode = TextWrappingModes.Normal;
            Anchor(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1400f, 120f));
            caption.rectTransform.pivot = new Vector2(0.5f, 0f);
            caption.gameObject.AddComponent<ContentSizeFitter>().enabled = false;
            TextMeshProUGUI hint = CreateUiText(bar.transform, "Hint", "", 18f, new Color(0.65f, 0.6f, 0.55f));
            FontSetup.UseBody(hint);
            Anchor(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-30f, 22f), new Vector2(600f, 30f));
            hint.rectTransform.pivot = new Vector2(1f, 0f);
            hint.alignment = TextAlignmentOptions.Right;
            Image ring = CreateImage(bar.transform, "SkipRing", GetCircleSprite(), new Color(1f, 0.8f, 0.45f, 0.8f), true);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillAmount = 0f;
            Anchor(ring.rectTransform, new Vector2(1f, 0f), new Vector2(-640f, 20f), new Vector2(34f, 34f));

            var player = rootGo.AddComponent<CutscenePlayer>();
            Set(player, "imageA", a);
            Set(player, "imageB", b);
            Set(player, "caption", caption);
            Set(player, "hint", hint);
            Set(player, "skipRing", ring);
            Set(player, "musicChannel", AudioSetup.AmbienceChannel);
            AudioSetup.SetCue(player, "pageSound", SoundId.GrateDoor);
            return player;
        }
    }
}
