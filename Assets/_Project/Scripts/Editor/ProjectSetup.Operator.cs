using Elevator.Core.Audio;
using Elevator.Hub;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Hub operator conversation: script asset (localization keys), the clickable operator with
    /// a hover outline, and the bottom dialogue box (portrait, typewriter text, choices).
    /// </summary>
    public static partial class ProjectSetup
    {
        private static OperatorScriptSO CreateOperatorScript()
        {
            var s = GetOrCreate<OperatorScriptSO>(DataHub, "OperatorScript");
            s.SpeakerKey = "operator.name";
            s.FirstVisit = Keys("operator.first.", 3);
            s.AfterDeath = Keys("operator.death.", 6);
            s.AfterEscape = Keys("operator.escape.", 2);
            s.AfterReturn = Keys("operator.return.", 2);
            s.AfterTutorial = Keys("operator.tutorial.", 2);
            s.Question = Keys("operator.ask.", 3);
            s.NoFloor = Keys("operator.nofloor.", 1);
            s.AnswerWhere = Keys("operator.where.", 2);
            s.AnswerWho = Keys("operator.who.", 2);
            s.Tips = Keys("operator.tip.", 8);
            s.FloorConfirm = Keys("operator.go.", 2);
            s.Leave = Keys("operator.leave.", 1);
            s.AskIntro = Keys("operator.askintro.", 2);
            EditorUtility.SetDirty(s);
            return s;
        }

        private static string[] Keys(string prefix, int count)
        {
            var k = new string[count];
            for (int i = 0; i < count; i++) k[i] = prefix + (i + 1);
            return k;
        }

        private static void BuildOperatorDialogue(Transform ui, GameObject operatorGo, ElevatorPanel panel, Assets a)
        {
            OperatorScriptSO script = CreateOperatorScript();
            var sr = operatorGo.GetComponent<SpriteRenderer>();

            // Click target + hover outline (silhouette copy drawn slightly larger behind).
            var col = operatorGo.AddComponent<BoxCollider2D>();
            Bounds b = sr.sprite.bounds;
            col.size = b.size;
            col.offset = b.center;
            SpriteRenderer outlineSr = CreateOutlineRenderer(operatorGo.transform, "Outline", sr.sprite, sr.sortingOrder - 1);
            outlineSr.transform.localScale = new Vector3(1.07f, 1.035f, 1f);
            outlineSr.transform.localPosition = new Vector3(0f, -0.012f, 0f);
            var outline = operatorGo.AddComponent<WorldHoverOutline>();
            SetOutlines(outline, outlineSr);

            DialogueBox box = BuildDialogueBox(ui, a);

            var npc = operatorGo.AddComponent<OperatorNpc>();
            Set(npc, "script", script);
            Set(npc, "dialogue", box);
            Set(npc, "panel", panel);
            Set(npc, "portrait", sr.sprite);
            Set(npc, "body", operatorGo.transform);
            Set(npc, "outline", outline);
        }

        private static DialogueBox BuildDialogueBox(Transform ui, Assets a)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var amber = new Color(1f, 0.8f, 0.45f);
            Canvas canvas = NewOverlayCanvas(ui, "Dialogue_Canvas", 60, true);

            var rootGo = new GameObject("DialogueBox", typeof(RectTransform));
            rootGo.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)rootGo.transform, 0f);
            rootGo.AddComponent<CanvasGroup>();

            // Panel: border + body
            Image border = CreateImage(rootGo.transform, "Panel", uiSprite, new Color(0.55f, 0.4f, 0.24f, 1f), false);
            Anchor(border.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1440f, 330f));
            border.raycastTarget = true; // swallow clicks on the box
            Image inner = CreateImage(border.transform, "Inner", uiSprite, new Color(0.07f, 0.055f, 0.05f, 0.97f), false);
            Stretch(inner.rectTransform, 5f);

            // Portrait (head and shoulders of the full-body sprite, clipped by a mask)
            Image frame = CreateImage(inner.transform, "PortraitFrame", uiSprite, new Color(0.16f, 0.12f, 0.1f, 1f), false);
            RectTransform frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(22f, 0f);
            frt.sizeDelta = new Vector2(220f, 270f);
            var mask = new GameObject("Mask", typeof(RectTransform));
            mask.transform.SetParent(frame.transform, false);
            Stretch((RectTransform)mask.transform, 6f);
            mask.AddComponent<RectMask2D>();
            Image portrait = CreateImage(mask.transform, "Portrait", null, Color.white, false);
            portrait.type = Image.Type.Simple;
            portrait.preserveAspect = true;
            RectTransform prt = portrait.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = new Vector2(0f, 6f);
            prt.sizeDelta = new Vector2(300f, 600f);

            // Speaker name
            TextMeshProUGUI speaker = CreateUiText(inner.transform, "Speaker", "ŞOFÖR", 34f, amber);
            speaker.alignment = TextAlignmentOptions.Left;
            RectTransform srt = speaker.rectTransform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0f, 1f);
            srt.anchoredPosition = new Vector2(270f, -16f);
            srt.sizeDelta = new Vector2(600f, 44f);

            // Body text
            TextMeshProUGUI body = CreateUiText(inner.transform, "Body", "", 31f, new Color(0.93f, 0.9f, 0.84f));
            FontSetup.UseBody(body);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.textWrappingMode = TextWrappingModes.Normal;
            RectTransform brt = body.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 1f);
            brt.offsetMin = new Vector2(270f, 22f);
            brt.offsetMax = new Vector2(270f + 670f, -66f);

            // Continue mark (pulsing diamond, bottom right of the text area)
            Image mark = CreateImage(inner.transform, "Continue", null, amber, false);
            mark.type = Image.Type.Simple;
            RectTransform mrt = mark.rectTransform;
            mrt.anchorMin = mrt.anchorMax = mrt.pivot = new Vector2(0f, 0f);
            mrt.anchoredPosition = new Vector2(270f + 670f - 18f, 24f);
            mrt.sizeDelta = new Vector2(14f, 14f);
            mrt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            mark.gameObject.AddComponent<HubCharacterIdle>(); // gentle pulse

            // Choices column (right)
            var choices = new GameObject("Choices", typeof(RectTransform));
            choices.transform.SetParent(inner.transform, false);
            var crt = (RectTransform)choices.transform;
            crt.anchorMin = new Vector2(1f, 0f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.offsetMin = new Vector2(-470f, 18f);
            crt.offsetMax = new Vector2(-20f, -18f);
            var layout = choices.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Button template = CreateUiButton(choices.transform, "ChoiceTemplate", "Choice", uiSprite, new Color(0.2f, 0.16f, 0.13f));
            ((RectTransform)template.transform).sizeDelta = new Vector2(450f, 36f);
            TextMeshProUGUI choiceLabel = template.GetComponentInChildren<TextMeshProUGUI>();
            FontSetup.UseBody(choiceLabel);
            choiceLabel.fontSize = 25f;
            choiceLabel.alignment = TextAlignmentOptions.Left;
            choiceLabel.color = new Color(0.95f, 0.88f, 0.75f);
            choiceLabel.rectTransform.offsetMin = new Vector2(14f, 0f);
            // Text-only choices (no plate): the line grows and brightens on hover, like the menus.
            var choicePlate = template.GetComponent<Image>();
            choicePlate.sprite = null;
            choicePlate.color = new Color(1f, 1f, 1f, 0f); // still catches the pointer
            template.transition = Selectable.Transition.None;
            var juice = template.gameObject.AddComponent<TextButtonJuice>();
            Set(juice, "label", choiceLabel);
            Set(juice, "idle", new Color(0.95f, 0.88f, 0.75f));
            Set(juice, "hot", new Color(1f, 0.82f, 0.45f));

            var box = rootGo.AddComponent<DialogueBox>();
            Set(box, "input", a.InputReader);
            Set(box, "panel", border.rectTransform);
            Set(box, "portrait", portrait);
            Set(box, "speakerLabel", speaker);
            Set(box, "body", body);
            Set(box, "continueMark", mark.gameObject);
            Set(box, "choicesRoot", crt);
            Set(box, "choiceTemplate", template);
            AudioSetup.SetCue(box, "blipSound", SoundId.UiHover);
            AudioSetup.SetCue(box, "choiceSound", SoundId.UiClick);
            return box;
        }
    }
}
