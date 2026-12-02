using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Cuts texture memory: sprites are packed into block-compressed (BC7) sprite atlases per art
    /// group, other pictures are compressed on their own, all capped at 2048 px. The atlas pages have
    /// block-friendly sizes, so sprites whose own size is not a multiple of 4 (which can't be
    /// compressed on their own) get compressed too. Source PNGs are never changed.
    /// Safe to run again after adding art.
    /// </summary>
    public static class TextureOptimizer
    {
        private const string Art = "Assets/_Project/Art";
        private const string AtlasFolder = Art + "/Atlases";

        /// <summary>Atlas name → folders packed into it.</summary>
        private static readonly Dictionary<string, string[]> Groups = new Dictionary<string, string[]>
        {
            { "Atlas_Player", new[] { "Characters/Player" } },
            { "Atlas_Enemies", new[] { "Characters/Enemies" } },
            { "Atlas_Weapons", new[] { "Weapons" } },
            { "Atlas_UI", new[] { "UI/Hud", "UI/Menu", "UI/Skin", "Icons" } },
            { "Atlas_Hub", new[] { "Hub/Conductor", "Hub/Mirror", "Hub/Panel" } },
            { "Atlas_Rooms", new[] { "Rooms/Painted", "Rooms/Puzzle" } },
            { "Atlas_Props", new[] { "Props", "Common" } },
        };

        [MenuItem("Elevator/Setup/Görselleri Optimize Et")]
        public static void Run()
        {
            int changed = CompressAll();
            var atlases = new List<SpriteAtlas>();
            foreach (var kv in Groups) atlases.Add(MakeAtlas(kv.Key, kv.Value));
            SpriteAtlasUtility.PackAtlases(atlases.ToArray(), EditorUserBuildSettings.activeBuildTarget);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TextureOptimizer] {changed} textures recompressed, {atlases.Count} atlases packed.");
        }

        /// <summary>Compresses every texture under Art except font atlases; returns how many changed.</summary>
        private static int CompressAll()
        {
            // Change settings first and import everything in one batch: importing textures one by
            // one makes Unity repack (and recompress) their whole atlas after every single image.
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith(Art + "/Fonts/")) continue;
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                // Sprites packed into an atlas stay lossless as sources: the atlas page is what
                // gets compressed (and what ships), so compressing both would lose detail twice.
                var want = imp.textureType == TextureImporterType.Sprite && InAtlas(path)
                    ? TextureImporterCompression.Uncompressed
                    : TextureImporterCompression.CompressedHQ;
                bool dirty = false;
                if (imp.textureCompression != want)
                {
                    imp.textureCompression = want;
                    dirty = true;
                }
                if (imp.crunchedCompression) { imp.crunchedCompression = false; dirty = true; }
                if (imp.maxTextureSize > 2048) { imp.maxTextureSize = 2048; dirty = true; }
                if (imp.textureType == TextureImporterType.Sprite && imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (!dirty) continue;
                EditorUtility.SetDirty(imp);
                AssetDatabase.WriteImportSettingsIfDirty(path);
                paths.Add(path);
            }
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string p in paths) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return paths.Count;
        }

        private static bool InAtlas(string path)
        {
            foreach (string[] folders in Groups.Values)
                foreach (string f in folders)
                    if (path.StartsWith($"{Art}/{f}/")) return true;
            return false;
        }

        private static SpriteAtlas MakeAtlas(string name, string[] folders)
        {
            if (!AssetDatabase.IsValidFolder(AtlasFolder)) AssetDatabase.CreateFolder(Art, "Atlases");
            string path = $"{AtlasFolder}/{name}.spriteatlasv2";
            if (!File.Exists(path))
            {
                var asset = new SpriteAtlasAsset();
                var entries = new List<Object>();
                foreach (string f in folders)
                {
                    var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>($"{Art}/{f}");
                    if (folder != null) entries.Add(folder);
                }
                asset.Add(entries.ToArray());
                SpriteAtlasAsset.Save(asset, path);
                AssetDatabase.ImportAsset(path);
            }

            var imp = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            // Tight packing and rotation stay off: sprites keep their full rectangles, so
            // pivots, colliders and UI 9-slicing behave exactly as before.
            imp.packingSettings = new SpriteAtlasPackingSettings
            {
                enableTightPacking = false, enableRotation = false, padding = 4,
                blockOffset = 1, enableAlphaDilation = true,
            };
            imp.textureSettings = new SpriteAtlasTextureSettings
            {
                filterMode = FilterMode.Bilinear, generateMipMaps = false, sRGB = true,
                readable = false, anisoLevel = 1,
            };
            TextureImporterPlatformSettings ps = imp.GetPlatformSettings("DefaultTexturePlatform");
            ps.maxTextureSize = 4096;
            ps.textureCompression = TextureImporterCompression.CompressedHQ;
            ps.crunchedCompression = false;
            imp.SetPlatformSettings(ps);
            imp.includeInBuild = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
        }
    }
}
