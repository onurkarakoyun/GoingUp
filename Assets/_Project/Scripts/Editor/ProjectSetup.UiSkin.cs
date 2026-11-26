using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Painted UI skin (Art/AI/UI_*.png): iron frames over panels, framed skill slots,
    /// a pipe frame around the health bar and brass plates on buttons. Runs on the built
    /// scenes as a last pass; without the art files nothing changes.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string SkinChild = "AiFrame";

        /// <summary>Imports Art/AI/name.png as a 9-sliced UI sprite (100 PPU); null when missing.</summary>
        internal static Sprite LoadUiSprite(string name, Vector4 border)
        {
            string path = $"{ArtOverrides}/{name}.png";
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType != TextureImporterType.Sprite || imp.spriteBorder != border || !Mathf.Approximately(imp.spritePixelsPerUnit, 100f))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 100f;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(st);
                imp.spriteBorder = border;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Tiled floor sprite (Art/AI/Floor_Tile.png, <paramref name="tileSize"/> units); null when missing.</summary>
        internal static Sprite LoadFloorTile(float tileSize)
        {
            string path = $"{ArtOverrides}/Floor_Tile.png";
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.GetSourceTextureWidthAndHeight(out int w, out int _);
            float ppu = w / tileSize;
            if (imp.textureType != TextureImporterType.Sprite || !Mathf.Approximately(imp.spritePixelsPerUnit, ppu) || imp.wrapMode != TextureWrapMode.Repeat)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.filterMode = FilterMode.Bilinear;
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(st);
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>AI icon Art/AI/name.png at the fallback icon's size, else the fallback.</summary>
        private static Sprite IconOrAi(string aiName, string fallbackPath)
        {
            Sprite fallback = LoadSprite(fallbackPath);
            float h = fallback != null ? fallback.bounds.size.y : 1f;
            return LoadAiSprite(aiName, h, new Vector2(0.5f, 0.5f)) ?? fallback;
        }

        private static void ApplyUiSkin(IEnumerable<string> scenes)
        {
            // Circus set (Gemini, after the hand-painted menu board): marquee-lit panel frame, gold slot
            // and bar frames, striped button plate.
            // UI_Frame and UI_Plate are compact 9-slices (corners + one repeat of each edge): drawn Tiled,
            // so the bulbs repeat along any length instead of smearing.
            Sprite frame = LoadUiSprite("UI_Frame", new Vector4(100, 100, 100, 100));
            Sprite slot = LoadUiSprite("UI_SlotFrame", new Vector4(70, 70, 70, 82));
            Sprite bar = LoadUiSprite("UI_BarFrame", new Vector4(60, 34, 60, 40));
            Sprite plate = LoadUiSprite("UI_Plate", new Vector4(70, 70, 70, 70));
            if (frame == null) return;
            Ui2Set ui2 = LoadUi2();
            Sprite builtin = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            foreach (string scenePath in scenes)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int count = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Image img in root.GetComponentsInChildren<Image>(true))
                    {
                        if (img.gameObject.name == SkinChild || img.transform.Find(SkinChild) != null) continue;
                        string n = img.gameObject.name;
                        var rt = img.rectTransform;

                        if (img.GetComponent<Button>() != null && img.sprite == builtin && plate != null)
                        {
                            img.sprite = plate;
                            img.type = Image.Type.Tiled;
                            img.pixelsPerUnitMultiplier = 2.6f;
                            Color c = img.color;
                            img.color = new Color(Mathf.Lerp(c.r, 1f, 0.7f), Mathf.Lerp(c.g, 1f, 0.7f), Mathf.Lerp(c.b, 1f, 0.7f), c.a);
                            count++;
                            continue;
                        }

                        if (img.sprite != builtin || img.type != Image.Type.Sliced) continue;
                        if (img.GetComponentInParent<Button>(true) != null) continue;
                        if (img.transform.parent != null && img.transform.parent.Find(SkinChild) != null) continue;
                        Rect r = rt.rect;
                        if (n == "Minimap_Panel")
                        {
                            // Thin brass rim: the full ornate frame swallowed the small map.
                            AddSkinOverlay(rt, frame, 5f, new Vector2(4f, 4f)); count++;
                        }
                        else if (n == "IconFrame")
                        {
                            AddSkinOverlay(rt, slot, 2.2f, new Vector2(6f, 6f)); count++;
                        }
                        else if (r.width >= 140f && r.height >= 70f && img.color.a > 0.3f && !HasSkinnedAncestor(rt))
                        {
                            AddSkinOverlay(rt, frame, 2.6f, new Vector2(10f, 10f)); count++;
                        }
                    }

                    foreach (var view in root.GetComponentsInChildren<Elevator.UI.SkillSlotView>(true))
                    {
                        // Diamond slots: frame the turned square, not the upright slot box.
                        var target = (RectTransform)(view.transform.Find("Diamond") ?? view.transform);
                        if (target.Find(SkinChild) == null && slot != null) { AddSkinOverlay(target, slot, 2.6f, new Vector2(5f, 5f)); count++; }
                    }

                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Bar" && t.parent != null && t.parent.name == "HealthBar" && t.Find(SkinChild) == null && bar != null)
                        {
                            AddSkinOverlay((RectTransform)t, bar, 2.5f, new Vector2(13f, 14f)); count++;
                        }
                }
                count += ApplyUi2(scene, ui2);
                count += MakeTextsFlexible(scene);
                if (count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                Debug.Log($"[Elevator] UI skin: {count} elements in {Path.GetFileNameWithoutExtension(scenePath)}.");
            }
        }

        private static bool HasSkinnedAncestor(Transform t)
        {
            for (Transform p = t.parent; p != null; p = p.parent)
                if (p.Find(SkinChild) != null) return true;
            return false;
        }

        private static void AddSkinOverlay(RectTransform target, Sprite sprite, float ppuMultiplier, Vector2 outset)
        {
            var go = new GameObject(SkinChild, typeof(RectTransform));
            go.transform.SetParent(target, false);
            go.transform.SetAsLastSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = -outset;
            rt.offsetMax = outset;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite.name == "UI_Frame" ? Image.Type.Tiled : Image.Type.Sliced;
            img.fillCenter = true;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.raycastTarget = false;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>
        /// Every UI label shrinks to fit its box instead of spilling out (long Turkish words, item
        /// descriptions, the clock). Max = the designed size, so nothing grows; only overflow shrinks.
        /// </summary>
        private static int MakeTextsFlexible(UnityEngine.SceneManagement.Scene scene)
        {
            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (TMPro.TextMeshProUGUI t in root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
            {
                if ((t.fontStyle & TMPro.FontStyles.Bold) != 0) { t.fontStyle &= ~TMPro.FontStyles.Bold; n++; }
                if (t.enableAutoSizing) continue;
                // Texts that drive their own box (content size fitters, scroll views) already grow.
                if (t.GetComponent<ContentSizeFitter>() != null || t.GetComponentInParent<ContentSizeFitter>(true) != null) continue;
                float size = t.fontSize;
                t.enableAutoSizing = true;
                t.fontSizeMax = size;
                t.fontSizeMin = Mathf.Max(10f, size * 0.5f);
                if (t.overflowMode == TMPro.TextOverflowModes.Overflow || t.overflowMode == TMPro.TextOverflowModes.Ellipsis)
                    t.overflowMode = t.font != null && t.font.HasCharacter('\u2026', true, true) ? TMPro.TextOverflowModes.Ellipsis : TMPro.TextOverflowModes.Overflow;
                n++;
            }
            return n;
        }
    }
}