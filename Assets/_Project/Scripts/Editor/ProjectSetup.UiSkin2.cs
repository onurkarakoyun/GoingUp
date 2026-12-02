using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Second hand-drawn UI set (Art/UI2): diamond-patterned panels for pause / options / the field
    /// manual, a ticket headline behind panel titles, the timer box, and one star-rimmed button drawn
    /// in four states (normal red, hover pink, pressed violet, disabled navy). Everything is drawn
    /// whole (Simple), never sliced. Small key caps use the timer box instead of the star button.
    /// The hand-tuned main menu and hub get it through <see cref="ReskinHandTunedScenes"/>, which
    /// only touches their UI panels.
    /// </summary>
    public static partial class ProjectSetup
    {
        private struct Ui2Set
        {
            public Sprite PanelPause, PanelOptions, PanelGuide, Headline, Timer, Sign;
            public Sprite BtnNormal, BtnHover, BtnPressed, BtnDisabled;
            public bool Valid => PanelPause != null && BtnNormal != null;
        }

        private static Ui2Set LoadUi2()
        {
            Sprite S(string n) => LoadArtSprite("UI2/" + n, 1f, new Vector2(0.5f, 0.5f));
            return new Ui2Set
            {
                PanelPause = S("Panel_Pause"), PanelOptions = S("Panel_Options"), PanelGuide = S("Panel_Guide"),
                Headline = S("Headline"), Timer = S("Timer"), Sign = S("Sign"),
                BtnNormal = S("Button_Normal"), BtnHover = S("Button_Hover"),
                BtnPressed = S("Button_Pressed"), BtnDisabled = S("Button_Disabled"),
            };
        }

        /// <summary>Restyles one scene's UI with the second set; returns how many elements changed.</summary>
        private static int ApplyUi2(UnityEngine.SceneManagement.Scene scene, Ui2Set ui)
        {
            if (!ui.Valid) return 0;
            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects()) n += ApplyUi2To(root.transform, ui);
            return n;
        }

        private static int ApplyUi2To(Transform root, Ui2Set ui)
        {
            int n = 0;
            foreach (Image img in root.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue; // removed earlier in this loop
                Transform t = img.transform;
                string parent = t.parent != null ? t.parent.name : "";
                if (SceneOrganizer.Is(img, "Card") && t.parent != null && t.parent.GetComponent<Elevator.UI.PauseMenu>() != null)
                {
                    Panel(img, ui.PanelPause); n++;
                    float shift = img.rectTransform.sizeDelta.x * PauseInnerShift;
                    Headline(SceneOrganizer.Find(t, "Title") ?? SceneOrganizer.Find(t, "Headline/Title"), ui.Headline, shift); n++;
                    CenterStack(SceneOrganizer.Find(t, "Main"), img.rectTransform.sizeDelta.y, shift);
                }
                else if (SceneOrganizer.Is(img, "Plate") && SceneOrganizer.Is(t.parent, "OptionsPanel"))
                {
                    Panel(img, ui.PanelOptions); n++;
                    Headline(SceneOrganizer.Find(t, "Header") ?? SceneOrganizer.Find(t, "Headline/Header"), ui.Headline, img.rectTransform.sizeDelta.x * OptionsInnerShift); n++;
                    Transform rule = SceneOrganizer.Find(t, "Rule");
                    if (rule != null) rule.gameObject.SetActive(false);
                }
                else if (SceneOrganizer.Is(img, "Compendium_Panel"))
                {
                    Panel(img, ui.PanelGuide); n++;
                    Guide(t, ui); n++;
                }
                else if (SceneOrganizer.Is(img, "FloorTimer"))
                {
                    Timer(img, ui); n++;
                }
            }

            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                if (b.transform.parent != null && SceneOrganizer.Is(b.transform.parent, "Choices")) continue; // dialogue lines stay text-only
                if (b.GetComponent<Elevator.Menu.MenuButtonView>() != null) continue;             // main menu board buttons
                if (SceneOrganizer.Starts(b, "Card_") || SceneOrganizer.Is(b, "Card_Template")) continue;             // guide cards
                if (!(b.targetGraphic is Image) && b.GetComponentInParent<Elevator.UI.OptionsPanel>(true) == null) continue;
                Image img = b.GetComponent<Image>();
                if (img == null) continue;
                bool known = img.sprite != null && (img.sprite.name == "UI_Plate" || img.sprite.name.StartsWith("Button_") || img.sprite.name == "Timer");
                bool textOnly = b.GetComponent<Elevator.UI.TextButtonJuice>() != null;
                bool optionsText = b.GetComponentInParent<Elevator.UI.OptionsPanel>(true) != null; // options list (text buttons)
                if (!known && !textOnly && !optionsText) continue;
                var rt = (RectTransform)b.transform;
                if (SceneOrganizer.Is(b, "Key") || rt.sizeDelta.y < 46f) KeyCap(b, img, ui);
                else Btn(b, img, ui);
                n++;
            }

            foreach (Slider s in root.GetComponentsInChildren<Slider>(true)) { SliderSkin(s); n++; }
            return n;
        }

        // ------------------------------------------------------------------ pieces

        private static void Panel(Image img, Sprite sprite)
        {
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
            Transform frame = img.transform.Find(SkinChild);
            if (frame != null) Object.DestroyImmediate(frame.gameObject);
        }

        // The page's buttons as one evenly spaced column, centred between the ticket and the hint line.
        // Centre of each drawing's diamond interior relative to the image centre (fraction of its width).
        private const float PauseInnerShift = 0.0095f, OptionsInnerShift = -0.0107f, GuideInnerShift = -0.0055f;

        private static void CenterStack(Transform page, float cardHeight, float shiftX = 0f)
        {
            if (page == null) return;
            var buttons = new System.Collections.Generic.List<RectTransform>();
            foreach (Transform c in page)
                if (c.gameObject.activeSelf && c.GetComponent<Button>() != null) buttons.Add((RectTransform)c);
            if (buttons.Count == 0) return;
            const float top = 150f, bottom = 90f, step = 104f;
            float centre = -(top + (cardHeight - top - bottom) * 0.5f);
            float first = centre + (buttons.Count - 1) * step * 0.5f;
            for (int i = 0; i < buttons.Count; i++)
            {
                RectTransform b = buttons[i];
                b.anchorMin = b.anchorMax = new Vector2(0.5f, 1f);
                b.pivot = new Vector2(0.5f, 0.5f);
                b.anchoredPosition = new Vector2(shiftX, first - i * step);
            }
            // The hint line under the buttons follows the same centre.
            Transform hint = SceneOrganizer.Find(page, "Hint");
            if (hint is RectTransform hr) hr.anchoredPosition = new Vector2(shiftX, hr.anchoredPosition.y);
        }

        private static void Timer(Image img, Ui2Set ui)
        {
            Panel(img, ui.Timer);
            var rt = img.rectTransform;
            float w = rt.sizeDelta.x > 1f ? Mathf.Min(rt.sizeDelta.x, 240f) : 240f;
            rt.sizeDelta = new Vector2(w, w * ui.Timer.rect.height / ui.Timer.rect.width); // the drawing's own shape
            foreach (TMP_Text tx in img.GetComponentsInChildren<TMP_Text>(true))
            {
                tx.color = new Color(0.14f, 0.1f, 0.3f);
                tx.outlineWidth = 0f;
                bool title = SceneOrganizer.Is(tx, "Title");
                RectTransform r = tx.rectTransform;
                // Inside the pale face (the jagged rim takes ~12% around).
                r.anchorMin = new Vector2(0.16f, title ? 0.6f : 0.2f);
                r.anchorMax = new Vector2(0.84f, title ? 0.8f : 0.62f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.offsetMin = r.offsetMax = Vector2.zero;
                tx.alignment = TextAlignmentOptions.Center;
                tx.enableAutoSizing = true;
                tx.fontSizeMax = title ? 20f : 40f;
                tx.fontSizeMin = 10f;
                tx.margin = Vector4.zero;
            }
        }

        // The title sits on a ticket drawn whole: the ticket takes the title's place at the drawing's shape.
        private static void Headline(Transform titleT, Sprite ticket, float shiftX = 0f)
        {
            if (titleT == null || !(titleT is RectTransform title) || ticket == null) return;
            RectTransform rt;
            if (title.parent != null && SceneOrganizer.Is(title.parent, "Headline")) rt = (RectTransform)title.parent;
            else
            {
                var go = new GameObject("Headline", typeof(RectTransform));
                go.transform.SetParent(title.parent, false);
                go.transform.SetSiblingIndex(title.GetSiblingIndex());
                rt = (RectTransform)go.transform;
                rt.anchorMin = title.anchorMin;
                rt.anchorMax = title.anchorMax;
                rt.pivot = new Vector2(0.5f, 0.5f);
                // centre of the old title box
                rt.anchoredPosition = title.anchoredPosition + Vector2.Scale(new Vector2(0.5f, 0.5f) - title.pivot, title.sizeDelta);
                rt.sizeDelta = title.sizeDelta;
                go.AddComponent<Image>();
                title.SetParent(rt, false);
            }
            float aspect = ticket.rect.width / ticket.rect.height;
            // Centred over its panel, whatever corner the old title was anchored to.
            float y = rt.anchoredPosition.y;
            rt.anchorMin = new Vector2(0.5f, rt.anchorMin.y);
            rt.anchorMax = new Vector2(0.5f, rt.anchorMax.y);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(shiftX, y);
            if (Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x))
            {
                float w = Mathf.Clamp(rt.sizeDelta.x, 300f, 560f);
                rt.sizeDelta = new Vector2(w, w / aspect);
            }
            var img = rt.GetComponent<Image>();
            img.sprite = ticket;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            title.anchorMin = new Vector2(0.2f, 0.24f);
            title.anchorMax = new Vector2(0.8f, 0.8f);
            title.pivot = new Vector2(0.5f, 0.5f);
            title.offsetMin = title.offsetMax = Vector2.zero;
            if (title.TryGetComponent(out TMP_Text text))
            {
                text.color = new Color(0.3f, 0.09f, 0.2f); // plum ink on the tan ticket
                text.fontStyle &= ~FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.outlineWidth = 0f;
                float size = text.enableAutoSizing ? text.fontSizeMax : text.fontSize;
                text.enableAutoSizing = true;
                text.fontSizeMax = Mathf.Max(size, 30f);
                text.fontSizeMin = 14f;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
                text.characterSpacing = Mathf.Min(text.characterSpacing, 2f);
                text.margin = Vector4.zero;
            }
        }

        private static void Btn(Button b, Image img, Ui2Set ui)
        {
            img.sprite = ui.BtnNormal;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
            var rt = (RectTransform)b.transform;
            bool fixedSize = Mathf.Approximately(rt.anchorMin.x, rt.anchorMax.x) && Mathf.Approximately(rt.anchorMin.y, rt.anchorMax.y);
            float aspect = ui.BtnNormal.rect.width / ui.BtnNormal.rect.height;
            if (fixedSize && rt.sizeDelta.y > 1f)
            {
                // The drawing's shape, never taller than the space it had (so rows don't overlap).
                float h = Mathf.Clamp(rt.sizeDelta.y, 56f, 84f);
                float w = Mathf.Min(rt.sizeDelta.x, h * aspect * 1.15f);
                h = Mathf.Min(h, w / aspect * 1.15f);
                Vector2 c = rt.anchoredPosition + Vector2.Scale(new Vector2(0.5f, 0.5f) - rt.pivot, rt.sizeDelta);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = c - Vector2.Scale(new Vector2(0.5f, 0.5f) - rt.pivot, rt.sizeDelta);
            }
            b.targetGraphic = img;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                highlightedSprite = ui.BtnHover,
                selectedSprite = ui.BtnHover,
                pressedSprite = ui.BtnPressed,
                disabledSprite = ui.BtnDisabled
            };
            foreach (TMP_Text label in b.GetComponentsInChildren<TMP_Text>(true))
                LabelInside(label, rt, new Color(1f, 0.93f, 0.8f), 0.13f, 0.17f);
        }

        // Small key caps (controls page): the lilac timer box, dark ink.
        private static void KeyCap(Button b, Image img, Ui2Set ui)
        {
            img.sprite = ui.Timer;
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
            var rt = (RectTransform)b.transform;
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            ColorBlock c = ColorBlock.defaultColorBlock;
            c.highlightedColor = new Color(1f, 0.85f, 0.95f);
            c.pressedColor = new Color(0.8f, 0.7f, 0.85f);
            b.colors = c;
            foreach (TMP_Text label in b.GetComponentsInChildren<TMP_Text>(true))
                LabelInside(label, rt, new Color(0.14f, 0.1f, 0.3f), 0.1f, 0.12f);
        }

        private static void LabelInside(TMP_Text label, RectTransform button, Color color, float padX, float padY)
        {
            label.color = color;
            label.outlineWidth = 0f;
            RectTransform lt = label.rectTransform;
            lt.anchorMin = new Vector2(padX, padY);
            lt.anchorMax = new Vector2(1f - padX, 1f - padY);
            lt.pivot = new Vector2(0.5f, 0.5f);
            lt.offsetMin = lt.offsetMax = Vector2.zero;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.lineSpacing = -18f;
            float size = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMax = Mathf.Min(size, 34f);
            label.fontSizeMin = Mathf.Min(size, 14f);
            label.fontStyle &= ~FontStyles.Bold;
            label.margin = Vector4.zero;
            label.overflowMode = TextOverflowModes.Overflow;
        }

        private static void SliderSkin(Slider s)
        {
            var srt = (RectTransform)s.transform;
            if (srt.sizeDelta.x > 230f)
            {
                // Shorter, pulled in from the rim: the drawn panel's edge is thick.
                float cut = srt.sizeDelta.x - 220f;
                srt.sizeDelta = new Vector2(220f, srt.sizeDelta.y);
                srt.anchoredPosition -= new Vector2(cut * (1f - srt.pivot.x) + 20f, 0f);
            }
            Transform bg = SceneOrganizer.Find(s.transform, "Background");
            if (bg != null && bg.TryGetComponent(out Image bgi)) bgi.color = new Color(0.12f, 0.06f, 0.16f, 0.9f);
            if (s.fillRect != null && s.fillRect.TryGetComponent(out Image fill)) fill.color = new Color(0.9f, 0.4f, 0.65f);
            if (s.handleRect != null && s.handleRect.TryGetComponent(out Image h)) h.color = new Color(1f, 0.85f, 0.35f);
        }

        // Field manual: drawn tabs (pink = selected), diamond cards and frames, readable panels.
        private static void Guide(Transform panel, Ui2Set ui)
        {
            foreach (Transform c in panel)
            {
                if (SceneOrganizer.Starts(c, "Rivet_") || SceneOrganizer.Starts(c, "Chain_") || SceneOrganizer.Is(c, "Title_Rule")) c.gameObject.SetActive(false);
                if (SceneOrganizer.Is(c, "Inner") && c.TryGetComponent(out Image inner)) inner.color = new Color(0f, 0f, 0f, 0f);
            }
            Headline(SceneOrganizer.Find(panel, "Title") ?? SceneOrganizer.Find(panel, "Headline/Title"), ui.Headline,
                     ((RectTransform)panel).sizeDelta.x * GuideInnerShift);

            foreach (string name in new[] { "List_Panel", "Inspector_Panel" })
            {
                Transform p = panel.Find(name);
                if (p == null || !p.TryGetComponent(out Image img)) continue;
                Panel(img, ui.Sign);
                img.color = new Color(0.3f, 0.26f, 0.36f); // dimmed so the text on it reads
                // Everything on the panel shrinks a little toward its centre: clear of the jagged rim.
                foreach (Transform child in p)
                {
                    if (!(child is RectTransform cr)) continue;
                    if (child.name != "Scroll" && child.name != "Detail" && child.name != "Empty_Label") continue;
                    cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one;
                    cr.pivot = new Vector2(0.5f, 0.5f);
                    float inset = SceneOrganizer.Is(child, "Detail") ? 22f : 30f;
                    cr.offsetMin = new Vector2(inset, inset);
                    cr.offsetMax = new Vector2(-inset, -inset);
                    cr.localScale = Vector3.one;
                    if (child.name != "Detail") continue;
                    // Nothing on the inspector may run past its right edge.
                    float width = ((RectTransform)p).sizeDelta.x - 2f * inset;
                    foreach (Transform d in child)
                    {
                        var dr = d as RectTransform;
                        if (dr == null || dr.anchorMin != dr.anchorMax || dr.anchorMin != new Vector2(0f, 1f)) continue;
                        float left = dr.anchoredPosition.x - dr.pivot.x * dr.sizeDelta.x;
                        float over = left + dr.sizeDelta.x - (width - 12f);
                        if (over > 0f) { dr.sizeDelta -= new Vector2(over, 0f); dr.anchoredPosition -= new Vector2(over * dr.pivot.x, 0f); }
                    }
                }
                var grid = p.GetComponentInChildren<GridLayoutGroup>(true);
                if (grid != null)
                {
                    grid.cellSize = new Vector2(132f, 160f);
                    grid.spacing = new Vector2(10f, 12f);
                    grid.padding = new RectOffset(4, 4, 4, 4);
                }
            }

            var comp = panel.GetComponent<Elevator.Menu.Compendium.CompendiumPanel>() ?? panel.GetComponentInParent<Elevator.Menu.Compendium.CompendiumPanel>(true);
            if (comp == null) comp = panel.parent != null ? panel.parent.GetComponentInChildren<Elevator.Menu.Compendium.CompendiumPanel>(true) : null;
            if (comp != null)
            {
                Set(comp, "tabIdleSprite", ui.BtnNormal);
                Set(comp, "tabSelectedSprite", ui.BtnHover);
                Set(comp, "tabSelected", Color.white);
                Set(comp, "tabIdle", Color.white);
            }

            foreach (Transform t in panel.GetComponentsInChildren<Transform>(true))
            {
                if (SceneOrganizer.Is(t, "Card_Template") && t.TryGetComponent(out Image outline))
                {
                    Panel(outline, ui.PanelOptions);
                    Transform innerT = SceneOrganizer.Find(t, "Inner");
                    if (innerT != null && innerT.TryGetComponent(out Image ii)) ii.color = new Color(1f, 1f, 1f, 0f);
                    Transform bg = SceneOrganizer.Find(t, "Icon_Bg");
                    if (bg != null && bg.TryGetComponent(out Image bi)) bi.color = new Color(0.06f, 0.03f, 0.09f, 0.55f);
                    void Top(Transform x, float size, float down)
                    {
                        if (!(x is RectTransform r)) return;
                        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                        r.pivot = new Vector2(0.5f, 1f);
                        r.anchoredPosition = new Vector2(0f, -down);
                        r.sizeDelta = new Vector2(size, size);
                    }
                    Top(bg, 92f, 16f);
                    Top(SceneOrganizer.Find(t, "Icon"), 74f, 25f);
                    Transform lab = SceneOrganizer.Find(t, "Label");
                    if (lab != null && lab.TryGetComponent(out TMP_Text lt))
                    {
                        // Name strip under the icon, large enough to read, dark plum behind it.
                        RectTransform lr = lt.rectTransform;
                        lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 0f);
                        lr.pivot = new Vector2(0.5f, 0f);
                        lr.anchoredPosition = new Vector2(0f, 12f);
                        lr.sizeDelta = new Vector2(-28f, 40f);
                        lt.enableAutoSizing = true; lt.fontSizeMin = 15f; lt.fontSizeMax = 20f;
                        lt.fontStyle = FontStyles.Normal;
                        lt.alignment = TextAlignmentOptions.Center;
                        lt.textWrappingMode = TextWrappingModes.Normal;
                        lt.color = new Color(1f, 0.94f, 0.82f);
                        lt.outlineWidth = 0.25f;
                        lt.outlineColor = new Color32(30, 10, 40, 255);
                    }
                    if (t.TryGetComponent(out Elevator.Menu.Compendium.CompendiumCardView view))
                    {
                        Set(view, "outlineIdle", new Color(0.8f, 0.78f, 0.85f));
                        Set(view, "outlineHover", Color.white);
                        Set(view, "outlineSelected", new Color(1f, 0.7f, 0.9f));
                    }
                }
                else if (SceneOrganizer.Is(t, "Icon_Frame") && t.TryGetComponent(out Image frame))
                {
                    Panel(frame, ui.PanelOptions);
                    Transform bg = SceneOrganizer.Find(t, "Icon_Bg");
                    if (bg != null && bg.TryGetComponent(out Image bi)) bi.color = new Color(0.06f, 0.03f, 0.09f, 0.55f);
                    // Breathing room inside the frame's jagged rim.
                    if (bg is RectTransform bgr) { bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.offsetMin = Vector2.one * 20f; bgr.offsetMax = -Vector2.one * 20f; }
                    if (SceneOrganizer.Find(t, "Icon") is RectTransform ir) { ir.anchorMin = Vector2.zero; ir.anchorMax = Vector2.one; ir.offsetMin = Vector2.one * 34f; ir.offsetMax = -Vector2.one * 34f; }
                }
            }
        }

        private static void FixMenuWanderers(UnityEngine.SceneManagement.Scene menu)
        {
            Transform root = null;
            foreach (GameObject g in menu.GetRootGameObjects())
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                    if (SceneOrganizer.Is(t, "Menu_Wanderers")) root = t;
            if (root == null) return;
            Sprite screwArms = LoadArtSprite("Screwball_Menu", 1f, new Vector2(0.5f, 0.5f));
            Transform template = null;
            bool hasGhost = false;
            foreach (Transform w in root)
            {
                var img = w.GetComponent<Image>();
                if (img == null) continue;
                if (SceneOrganizer.Starts(w, "Screwball") && screwArms != null)
                {
                    img.sprite = screwArms;
                    Set(w.GetComponent<Elevator.Menu.MenuWanderer>(), "side", screwArms);
                }
                if (SceneOrganizer.Starts(w, "Bigshot"))
                {
                    var rt = (RectTransform)w;
                    float h = 190f; // strings and all, as tall as the others read
                    rt.sizeDelta = new Vector2(h * img.sprite.rect.width / img.sprite.rect.height, h);
                }
                if (SceneOrganizer.Starts(w, "GhostSpawn")) hasGhost = true;
                if (template == null && SceneOrganizer.Starts(w, "Bigshot")) template = w;
            }
            var ghostDef = Load<Elevator.Enemies.EnemyDefinitionSO>(DataEnemies + "/Enemy_GhostSpawn.asset");
            if (!hasGhost && template != null && ghostDef != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    var go = Object.Instantiate(template.gameObject, root);
                    go.name = "GhostSpawn_" + i;
                    var img = go.GetComponent<Image>();
                    img.sprite = ghostDef.Sprite;
                    var rt = (RectTransform)go.transform;
                    float h = 120f;
                    rt.sizeDelta = new Vector2(h * ghostDef.Sprite.rect.width / ghostDef.Sprite.rect.height, h);
                    var w = go.GetComponent<Elevator.Menu.MenuWanderer>();
                    Set(w, "side", ghostDef.Sprite);
                    Set(w, "startCorner", i == 0 ? 1 : 2);
                    Set(w, "hops", false);
                    Set(w, "speedRange", new Vector2(90f, 150f));
                }
            }
        }

        // ------------------------------------------------------------------ hand-tuned scenes

        /// <summary>
        /// Brings the second UI set to the main menu (options + field manual only) and the hub
        /// (its UI canvases; the mirror is removed) without rebuilding them, so hand edits stay.
        /// </summary>
        [MenuItem("Elevator/Setup/Reskin Menu And Hub UI")]
        internal static void ReskinHandTunedScenes()
        {
            Ui2Set ui = LoadUi2();
            if (!ui.Valid) return;

            var menu = EditorSceneManager.OpenScene(ScenesDir + "/MainMenu.unity", OpenSceneMode.Single);
            foreach (GameObject root in menu.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t != null && (SceneOrganizer.Is(t, "OptionsPanel") || SceneOrganizer.Is(t, "Compendium_Panel"))) ApplyUi2To(t, ui);
            FixMenuWanderers(menu);
            SceneOrganizer.Organize(menu);
            EditorSceneManager.MarkSceneDirty(menu);
            EditorSceneManager.SaveScene(menu);

            var hub = EditorSceneManager.OpenScene(ScenesDir + "/ElevatorHub.unity", OpenSceneMode.Single);
            foreach (GameObject root in hub.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null) continue;
                    if (SceneOrganizer.Is(t, "Mirror") && t.GetComponent<Elevator.Hub.MirrorPortal>() != null)
                    {
                        foreach (var c in Object.FindObjectsByType<Elevator.Hub.ElevatorHubController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                            Set(c, "mirror", null);
                        Object.DestroyImmediate(t.gameObject);
                    }
                }
                if (SceneOrganizer.Is(root, "--- UI")) ApplyUi2To(root.transform, ui);
            }
            SceneOrganizer.Organize(hub);
            EditorSceneManager.MarkSceneDirty(hub);
            EditorSceneManager.SaveScene(hub);
            Debug.Log("[Elevator] Menu and hub UI reskinned in place.");
        }
    }
}
