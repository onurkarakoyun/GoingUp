using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Second hand-drawn UI set (Art/AI/UI2): diamond-patterned panels for pause / options / the field
    /// manual, a ticket headline behind panel titles, the timer box, and one star-rimmed button drawn
    /// in four states (normal red, hover pink, pressed violet, disabled navy) for in-game buttons.
    /// Runs inside the skin pass on every gameplay scene (the hand-tuned main menu is not touched).
    /// </summary>
    public static partial class ProjectSetup
    {
        private struct Ui2Set
        {
            public Sprite PanelPause, PanelOptions, PanelGuide, Headline, Timer;
            public Sprite BtnNormal, BtnHover, BtnPressed, BtnDisabled;
            public bool Valid => PanelPause != null && BtnNormal != null;
        }

        private static readonly Vector4 PanelBorder = new Vector4(60, 60, 60, 60);

        private static Ui2Set LoadUi2()
        {
            return new Ui2Set
            {
                PanelPause = LoadUiSprite("UI2/Panel_Pause", PanelBorder),
                PanelOptions = LoadUiSprite("UI2/Panel_Options", PanelBorder),
                PanelGuide = LoadUiSprite("UI2/Panel_Guide", PanelBorder),
                Headline = LoadUiSprite("UI2/Headline", new Vector4(150, 40, 150, 40)),
                Timer = LoadUiSprite("UI2/Timer", PanelBorder),
                BtnNormal = LoadUiSprite("UI2/Button_Normal", new Vector4(120, 60, 120, 60)),
                BtnHover = LoadUiSprite("UI2/Button_Hover", new Vector4(120, 60, 120, 60)),
                BtnPressed = LoadUiSprite("UI2/Button_Pressed", new Vector4(120, 60, 120, 60)),
                BtnDisabled = LoadUiSprite("UI2/Button_Disabled", new Vector4(120, 60, 120, 60)),
            };
        }

        /// <summary>Restyles one scene's UI with the second set; returns how many elements changed.</summary>
        private static int ApplyUi2(UnityEngine.SceneManagement.Scene scene, Ui2Set ui)
        {
            if (!ui.Valid) return 0;
            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Image img in root.GetComponentsInChildren<Image>(true))
                {
                    if (img == null) continue; // a frame overlay removed by Panel() earlier in this loop
                    Transform t = img.transform;
                    string parent = t.parent != null ? t.parent.name : "";
                    if (img.name == "Card" && t.parent != null && t.parent.GetComponent<Elevator.UI.PauseMenu>() != null)
                    {
                        Panel(img, ui.PanelPause); n++;
                        Headline(t.Find("Title"), ui.Headline); n++;
                    }
                    else if (img.name == "Plate" && parent == "OptionsPanel")
                    {
                        Panel(img, ui.PanelOptions); n++;
                        Headline(t.Find("Header"), ui.Headline); n++;
                    }
                    else if (img.name == "Compendium_Panel")
                    {
                        Panel(img, ui.PanelGuide); n++;
                        foreach (Transform c in t)
                        {
                            if (c.name.StartsWith("Rivet_") || c.name.StartsWith("Chain_") || c.name == "Title_Rule") c.gameObject.SetActive(false);
                            if (c.name == "Inner" && c.TryGetComponent(out Image inner)) inner.color = new Color(0.06f, 0.04f, 0.08f, 0.55f);
                        }
                        Headline(t.Find("Title"), ui.Headline); n++;
                    }
                    else if (img.name == "FloorTimer")
                    {
                        Panel(img, ui.Timer, tiled: false); n++;
                        // Dark ink on the pale lilac box.
                        // Title and time stacked inside the box's pale face (the jagged rim takes the edges).
                        foreach (TMP_Text tx in t.GetComponentsInChildren<TMP_Text>(true))
                        {
                            tx.color = new Color(0.14f, 0.1f, 0.3f);
                            tx.outlineWidth = 0f;
                            bool title = tx.name == "Title";
                            RectTransform r = tx.rectTransform;
                            r.anchorMin = new Vector2(0.1f, title ? 0.6f : 0.14f);
                            r.anchorMax = new Vector2(0.9f, title ? 0.84f : 0.62f);
                            r.pivot = new Vector2(0.5f, 0.5f);
                            r.offsetMin = r.offsetMax = Vector2.zero;
                            tx.alignment = TextAlignmentOptions.Center;
                            float size = tx.enableAutoSizing ? tx.fontSizeMax : tx.fontSize;
                            tx.enableAutoSizing = true;
                            tx.fontSizeMax = size;
                            tx.fontSizeMin = 12f;
                        }
                    }
                }

                foreach (Button b in root.GetComponentsInChildren<Button>(true))
                {
                    if (b.transform.parent != null && b.transform.parent.name == "Choices") continue; // dialogue lines stay text-only
                    if (!(b.targetGraphic is Image img)) continue;
                    bool plated = img.sprite != null && img.sprite.name == "UI_Plate";
                    bool textOnly = b.GetComponent<Elevator.UI.TextButtonJuice>() != null;
                    if (!plated && !textOnly) continue;
                    Btn(b, img, ui); n++;
                }
            }
            return n;
        }

        private static void Panel(Image img, Sprite sprite, bool tiled = true)
        {
            img.sprite = sprite;
            img.type = tiled ? Image.Type.Tiled : Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = 1.4f;
            img.color = Color.white;
            Transform frame = img.transform.Find(SkinChild);
            if (frame != null) Object.DestroyImmediate(frame.gameObject);
        }

        // The title moves onto a ticket: the ticket takes the title's place, the text sits inside it.
        private static void Headline(Transform titleT, Sprite ticket)
        {
            if (titleT == null || !(titleT is RectTransform title) || ticket == null) return;
            if (title.parent != null && title.parent.name == "Headline") return;
            var go = new GameObject("Headline", typeof(RectTransform));
            go.transform.SetParent(title.parent, false);
            go.transform.SetSiblingIndex(title.GetSiblingIndex());
            var rt = (RectTransform)go.transform;
            rt.anchorMin = title.anchorMin;
            rt.anchorMax = title.anchorMax;
            rt.pivot = title.pivot;
            rt.anchoredPosition = title.anchoredPosition;
            rt.sizeDelta = title.sizeDelta;
            if (Mathf.Approximately(title.anchorMin.x, title.anchorMax.x))
            {
                // A bit wider than the words, never wider than the panel title box, same centre.
                float w = title.sizeDelta.x, nw = Mathf.Min(w, 720f);
                float h = title.sizeDelta.y, nh = Mathf.Max(h + 22f, 86f);
                Vector2 p = rt.anchoredPosition;
                p.x += (0.5f - rt.pivot.x) * (w - nw);
                p.y += (0.5f - rt.pivot.y) * (h - nh);
                rt.anchoredPosition = p;
                rt.sizeDelta = new Vector2(nw, nh);
            }
            var img = go.AddComponent<Image>();
            img.sprite = ticket;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2.2f;
            img.raycastTarget = false;
            title.SetParent(rt, false);
            title.anchorMin = Vector2.zero;
            title.anchorMax = Vector2.one;
            title.pivot = new Vector2(0.5f, 0.5f);
            title.offsetMin = new Vector2(70f, 6f);
            title.offsetMax = new Vector2(-70f, -6f);
            if (title.TryGetComponent(out TMP_Text text))
            {
                text.color = new Color(0.3f, 0.09f, 0.2f); // plum ink on the tan ticket
                text.fontStyle &= ~FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                float size = text.enableAutoSizing ? text.fontSizeMax : text.fontSize;
                text.enableAutoSizing = true;
                text.fontSizeMax = size;
                text.fontSizeMin = 14f;
                text.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private static void Btn(Button b, Image img, Ui2Set ui)
        {
            // Drawn whole (slicing flattens the star rim): the button takes the drawing's shape,
            // at least 70 tall and no wider than it was.
            img.sprite = ui.BtnNormal;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
            var rt = (RectTransform)b.transform;
            bool fixedSize = Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x) && Mathf.Approximately(rt.anchorMin.y, rt.anchorMax.y);
            if (fixedSize && rt.sizeDelta.y > 1f)
            {
                float aspect = ui.BtnNormal.rect.width / ui.BtnNormal.rect.height;
                float h = Mathf.Max(rt.sizeDelta.y, 70f);
                float w = Mathf.Min(rt.sizeDelta.x, h * aspect);
                h = Mathf.Min(h, w / aspect * 1.15f);
                // Keep the button where it was laid out (its centre), only its size changes.
                Vector2 c = rt.anchoredPosition + Vector2.Scale(new Vector2(0.5f, 0.5f) - rt.pivot, rt.sizeDelta);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = c - Vector2.Scale(new Vector2(0.5f, 0.5f) - rt.pivot, rt.sizeDelta);
            }
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                highlightedSprite = ui.BtnHover,
                selectedSprite = ui.BtnHover,
                pressedSprite = ui.BtnPressed,
                disabledSprite = ui.BtnDisabled
            };
            foreach (TMP_Text label in b.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.color.r < 0.5f && label.color.g < 0.5f) label.color = new Color(1f, 0.93f, 0.8f);
                // Inside the star rim, centred, shrinking to fit instead of spilling over the edge.
                RectTransform lt = label.rectTransform;
                lt.anchorMin = Vector2.zero;
                lt.anchorMax = Vector2.one;
                lt.pivot = new Vector2(0.5f, 0.5f);
                lt.offsetMin = new Vector2(rt.sizeDelta.x * 0.11f, rt.sizeDelta.y * 0.14f);
                lt.offsetMax = new Vector2(-rt.sizeDelta.x * 0.11f, -rt.sizeDelta.y * 0.14f);
                label.alignment = TextAlignmentOptions.Center;
                // Long labels (BOSSES & ENEMIES) may take two lines rather than shrink to nothing.
                label.textWrappingMode = TextWrappingModes.Normal;
                label.lineSpacing = -18f;
                float size = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
                label.enableAutoSizing = true;
                label.fontSizeMax = size;
                label.fontSizeMin = Mathf.Min(size, 16f);
                label.fontStyle &= ~FontStyles.Bold;
                label.margin = Vector4.zero;
                label.overflowMode = TextOverflowModes.Overflow;
            }
        }
    }
}
