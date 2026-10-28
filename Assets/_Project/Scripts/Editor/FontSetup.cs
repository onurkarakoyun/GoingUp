using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Game fonts: The Inquisition TR (display: titles, buttons, HUD, world labels) and
    /// Alegreya Medium (body: long descriptions, readable at small sizes). Builds the TMP font assets, the fallback
    /// chain and makes the display font the TMP default, so every builder text uses it.
    /// </summary>
    internal static class FontSetup
    {
        internal const string FontsDir = Root + "/Art/Fonts";
        private const string DisplayTtf = FontsDir + "/TheInquisitionTR.ttf";
        private const string BodyTtf = FontsDir + "/Alegreya-Medium.ttf";
        private const string DisplayAsset = FontsDir + "/TheInquisition SDF.asset";
        private const string BodyAsset = FontsDir + "/Alegreya SDF.asset";
        private const string LiberationAsset = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        /// <summary>Characters baked up front (dynamic atlas adds anything else on demand).</summary>
        private const string Prewarm =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÇçĞğİıÖöŞşÜü";

        internal static TMP_FontAsset Display { get; private set; }
        internal static TMP_FontAsset Body { get; private set; }

        [MenuItem("Elevator/Setup/Rebuild Font Assets")]
        private static void RebuildMenu()
        {
            AssetDatabase.DeleteAsset(DisplayAsset);
            AssetDatabase.DeleteAsset(BodyAsset);
            Ensure();
            Debug.Log("[Elevator] Font assets rebuilt.");
        }

        internal static void Ensure()
        {
            AudioSetup.EnsureFolderPath(FontsDir);
            Body = GetOrCreate(BodyTtf, BodyAsset, 72, 8);
            Display = GetOrCreate(DisplayTtf, DisplayAsset, 96, 10);
            var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationAsset);

            if (Body != null)
            {
                Body.fallbackFontAssetTable = liberation != null ? new List<TMP_FontAsset> { liberation } : new List<TMP_FontAsset>();
                EditorUtility.SetDirty(Body);
            }
            if (Display != null)
            {
                var chain = new List<TMP_FontAsset>();
                if (Body != null) chain.Add(Body);
                if (liberation != null) chain.Add(liberation);
                Display.fallbackFontAssetTable = chain;
                EditorUtility.SetDirty(Display);

                // Every TMP text created from now on (builders, runtime) uses the display font.
                var settings = new SerializedObject(TMP_Settings.instance);
                SerializedProperty def = settings.FindProperty("m_defaultFontAsset");
                if (def != null) def.objectReferenceValue = Display;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(TMP_Settings.instance);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Long, readable text (descriptions, archive pages).</summary>
        internal static void UseBody(TMP_Text text)
        {
            if (text != null && Body != null) text.font = Body;
        }

        private static TMP_FontAsset GetOrCreate(string ttfPath, string assetPath, int pointSize, int padding)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogError($"[Elevator] Font file missing: {ttfPath}");
                return null;
            }

            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, pointSize, padding, GlyphRenderMode.SDFAA, 2048, 2048,
                                                                AtlasPopulationMode.Dynamic, true);
            string name = Path.GetFileNameWithoutExtension(assetPath);
            asset.name = name;
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.TryAddCharacters(Prewarm, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.Log($"[Elevator] {name}: not in font (falls back): {missing}");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
