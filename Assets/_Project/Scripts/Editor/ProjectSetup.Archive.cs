using System.Collections.Generic;
using System.IO;
using Elevator.Core.Audio;
using Elevator.Enemies;
using Elevator.Items;
using Elevator.Menu.Compendium;
using Elevator.Skills;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Archive / Compendium: data assets, generated console icons and the menu panel.</summary>
    public static partial class ProjectSetup
    {
        private const string DataCompendium = Root + "/Data/Compendium";

        // =============================================================== data

        private static CompendiumDatabaseSO CreateCompendiumAssets()
        {
            EnsureFolder(DataCompendium);
            var db = GetOrCreate<CompendiumDatabaseSO>(DataCompendium, "CompendiumDatabase");

            // Skills: every SkillData asset in the project.
            db.Skills = new List<SkillData>(); // skills are out of the game; the tab is hidden
            foreach (string guid in new string[0])
            {
                var skill = AssetDatabase.LoadAssetAtPath<SkillData>(AssetDatabase.GUIDToAssetPath(guid));
                if (skill != null) db.Skills.Add(skill);
            }
            db.Skills.Sort((x, y) => x.Slot.CompareTo(y.Slot));

            // Weapons
            db.Weapons = new List<Elevator.Player.WeaponDataSO>(Load<Elevator.Player.WeaponDatabaseSO>(WeaponSetup.DatabasePath).Weapons);

            // Items: the design list, nothing else (dash is built in, so it is not an item).
            // Passive ones change stats or carry an effect; the active ones hand over their skill
            // (bound to its key) when picked up.
            var none = new StatModifier[0];
            var working = new List<ItemData>
            {
                Ability("ice", "Ice", "Frost burst around you: the first hit freezes enemies, the second shatters them.",
                        SkillIcon("Skill_IceNova"), none, ItemEffect.None, "Skill_IceNova"),
                Ability("shield", "Mirror Shield", "A shield that sends incoming bullets back at their shooters.",
                        SkillIcon("Skill_ReflectShield"), none, ItemEffect.None, "Skill_ReflectShield"),
                Ability("multishot", "Multishot", "Ranged weapons fire two extra side shots.", ItemIcon("Item_JugglersGloves"),
                        none, ItemEffect.ExtraProjectiles),
                Ability("speed", "Speed", "Move faster.", ItemIcon("Item_OiledBoots"),
                        new[] { new StatModifier { Stat = StatType.MoveSpeed, Type = (ModifierType)1, Value = 20f } }, ItemEffect.None),
                Ability("slow_time", "Slow Time", "The world slows to a crawl for a few seconds; you keep full speed.",
                        SkillIcon("Skill_SlowTime"), none, ItemEffect.None, "Skill_SlowTime"),
                Ability("traps", "Snap Traps", "Set traps that catch and stun the first enemy to step on them.",
                        SkillIcon("Skill_SnapTrap"), none, ItemEffect.None, "Skill_SnapTrap"),
                Ability("double_rewards", "Double Rewards", "Enemies drop candy hearts twice as often.",
                        ItemIcon("Item_GoldenTicket"), none, ItemEffect.DoubleDrops),
                Ability("bell", "Brass Bell", "Toss a ringing bell: enemies chase the noise instead of you.",
                        SkillIcon("Skill_BellLure"), none, ItemEffect.None, "Skill_BellLure"),
                Ability("vanish", "Vanish", "Taking damage turns you invisible for a moment.", ItemIcon("Item_VanishingAct"),
                        none, ItemEffect.VanishOnHit),
            };
            var abilityDb = GetOrCreate<ItemDatabaseSO>(DataAbilities, "AbilityDatabase");
            abilityDb.Items = new List<ItemData>(working);
            EditorUtility.SetDirty(abilityDb);
            // The run's item pool is exactly this list: the older items are out of the game.
            var runItems = Load<ItemDatabaseSO>(DataItems + "/ItemDatabase.asset");
            runItems.Items = new List<ItemData>(working);
            EditorUtility.SetDirty(runItems);
            EditorUtility.SetDirty(runItems);
            db.Items = new List<ItemData>(runItems.Items);

            // Repair parts: one per floor button that needs one.
            db.RepairParts = new List<RepairPartInfoSO>();
            foreach (var f in FloorTable)
            {
                if (string.IsNullOrEmpty(f.repair)) continue;
                var part = GetOrCreate<RepairPartInfoSO>(DataCompendium, "Repair_" + f.repair);
                part.Id = f.repair;
                part.FloorNumber = f.floor;
                part.Icon = PaintIcon(f.floor == 5 ? "Icon_Repair_Red" : "Icon_Repair_Plate", c => PaintRepairPlate(c, f.floor == 5));
                EditorUtility.SetDirty(part);
                db.RepairParts.Add(part);
            }
            db.RepairParts.Sort((x, y) => x.FloorNumber.CompareTo(y.FloorNumber));

            // Mini-games: the floor's puzzle rooms (the consoles are gone).
            foreach (string old in new[] { "wire_match", "pressure_valve", "memory_relay", "fuse_panel", "pipe_flow", "lamp_grid" })
                AssetDatabase.DeleteAsset($"{DataCompendium}/MiniGame_{old}.asset");
            db.MiniGames = new List<MiniGameInfoSO>
            {
                MiniGameInfo("bedroom_lamps", PuzzleSprite("Bedroom/Shortlamp_lit")),
                MiniGameInfo("sleeping_king", PuzzleSprite("Chess/Chess_piece")),
                MiniGameInfo("shell_game", PuzzleSprite("Cup/Cup"))
            };

            // Threats
            db.Threats = new List<ThreatInfoSO>
            {
                Threat("blingo", ThreatTier.Enemy, "Enemy_Blingo"),
                Threat("screwball", ThreatTier.Enemy, "Enemy_Screwball"),
                Threat("bigshot", ThreatTier.Enemy, "Enemy_Bigshot"),
                Threat("ghostspawn", ThreatTier.Enemy, "Enemy_GhostSpawn"),
                Threat("miniboss_circus", ThreatTier.MiniBoss, "Enemy_MiniBoss_Circus"),
                Threat("endboss_velour", ThreatTier.FloorBoss, "Enemy_EndBoss_Velour"),
                Threat("final_operator", ThreatTier.FinalBoss, null, PaintIcon("Icon_Threat_Operator", PaintOperatorSilhouette))
            };

            EditorUtility.SetDirty(db);
            return db;
        }

        private const string DataAbilities = Root + "/Data/Abilities";
        internal const string AbilityDatabasePath = DataAbilities + "/AbilityDatabase.asset";

        private static Sprite SkillIcon(string asset) => Load<SkillData>($"{DataSkills}/{asset}.asset")?.Icon;
        private static Sprite ItemIcon(string asset) => Load<ItemData>($"{DataItems}/{asset}.asset")?.Icon;

        /// <summary>A planned ability shown in the manual's items tab (not in the item pool).</summary>
        // Neither stats nor a known effect: picking it up would change nothing.
        private static bool DoesNothing(ItemData i)
        {
            bool stats = i.Modifiers != null && i.Modifiers.Length > 0;
            bool effect = (i.Effects & (ItemEffect.ExtraProjectiles | ItemEffect.VanishOnHit | ItemEffect.DoubleDrops)) != 0;
            return !stats && !effect && i.GrantsSkill == null;
        }

        private static ItemData Ability(string id, string name, string description, Sprite icon,
                                        StatModifier[] modifiers, ItemEffect effects, string skillAsset = null)
        {
            EnsureFolder(DataAbilities);
            var a = GetOrCreate<ItemData>(DataAbilities, "Ability_" + id);
            a.Id = "ability_" + id;
            a.ItemName = name;
            a.Description = description;
            a.Icon = icon;
            a.Modifiers = modifiers;
            a.Effects = effects;
            a.GrantsSkill = skillAsset != null ? Load<SkillData>($"{DataSkills}/{skillAsset}.asset") : null;
            EditorUtility.SetDirty(a);
            return a;
        }

        private static MiniGameInfoSO MiniGameInfo(string id, Sprite icon)
        {
            var info = GetOrCreate<MiniGameInfoSO>(DataCompendium, "MiniGame_" + id);
            info.Id = id;
            info.Icon = icon;
            EditorUtility.SetDirty(info);
            return info;
        }

        private static ThreatInfoSO Threat(string id, ThreatTier tier, string definitionAsset, Sprite iconOverride = null)
        {
            var info = GetOrCreate<ThreatInfoSO>(DataCompendium, "Threat_" + id);
            info.Id = id;
            info.Tier = tier;
            info.Definition = definitionAsset != null ? Load<EnemyDefinitionSO>($"{DataEnemies}/{definitionAsset}.asset") : null;
            info.Redacted = info.Definition == null;
            info.Icon = iconOverride != null ? iconOverride : info.Definition != null ? info.Definition.Sprite : null;
            info.IconTint = info.Definition != null ? info.Definition.Tint : Color.white;
            EditorUtility.SetDirty(info);
            return info;
        }

        // =============================================================== generated icons

        internal sealed class IconCanvas
        {
            public readonly int W, H;
            public readonly Color[] Px;

            public IconCanvas(int w = 128, int h = 128)
            {
                W = w;
                H = h;
                Px = new Color[w * h];
            }

            private void Blend(int x, int y, Color c, float coverage)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || coverage <= 0f) return;
                int i = y * W + x;
                float a = c.a * Mathf.Clamp01(coverage);
                Color d = Px[i];
                float outA = a + d.a * (1f - a);
                if (outA <= 0f) return;
                Color o = (c * a + d * d.a * (1f - a)) / outA;
                o.a = outA;
                Px[i] = o;
            }

            /// <summary>Signed-distance fill with 1px anti-aliasing.</summary>
            public void Fill(System.Func<float, float, float> sdf, Color c)
            {
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    Blend(x, y, c, 0.5f - sdf(x + 0.5f, y + 0.5f));
            }

            /// <summary>Fill with a dark ink outline of the given width (comic style).</summary>
            public void Inked(System.Func<float, float, float> sdf, Color c, float ink, Color inkColor)
            {
                if (ink > 0f) Fill((x, y) => sdf(x, y) - ink, inkColor);
                Fill(sdf, c);
            }

            public static System.Func<float, float, float> BoxSdf(float x0, float y0, float x1, float y1, float radius)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
                float hx = (x1 - x0) * 0.5f - radius, hy = (y1 - y0) * 0.5f - radius;
                return (x, y) =>
                {
                    float dx = Mathf.Max(Mathf.Abs(x - cx) - hx, 0f), dy = Mathf.Max(Mathf.Abs(y - cy) - hy, 0f);
                    return Mathf.Sqrt(dx * dx + dy * dy) - radius;
                };
            }

            public static System.Func<float, float, float> CircleSdf(float cx, float cy, float r) =>
                (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

            public static System.Func<float, float, float> LineSdf(float x0, float y0, float x1, float y1, float w) =>
                (x, y) =>
                {
                    float px = x - x0, py = y - y0, vx = x1 - x0, vy = y1 - y0;
                    float t = Mathf.Clamp01((px * vx + py * vy) / (vx * vx + vy * vy));
                    float dx = px - vx * t, dy = py - vy * t;
                    return Mathf.Sqrt(dx * dx + dy * dy) - w * 0.5f;
                };

            public void Circle(float cx, float cy, float r, Color c) =>
                Fill((x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, c);

            public void Ring(float cx, float cy, float r, float w, Color c) =>
                Fill((x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - w * 0.5f, c);

            public void Box(float x0, float y0, float x1, float y1, float radius, Color c)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
                float hx = (x1 - x0) * 0.5f - radius, hy = (y1 - y0) * 0.5f - radius;
                Fill((x, y) =>
                {
                    float dx = Mathf.Max(Mathf.Abs(x - cx) - hx, 0f), dy = Mathf.Max(Mathf.Abs(y - cy) - hy, 0f);
                    return Mathf.Sqrt(dx * dx + dy * dy) - radius;
                }, c);
            }

            public void Line(float x0, float y0, float x1, float y1, float w, Color c)
            {
                Fill((x, y) =>
                {
                    float px = x - x0, py = y - y0, vx = x1 - x0, vy = y1 - y0;
                    float t = Mathf.Clamp01((px * vx + py * vy) / (vx * vx + vy * vy));
                    float dx = px - vx * t, dy = py - vy * t;
                    return Mathf.Sqrt(dx * dx + dy * dy) - w * 0.5f;
                }, c);
            }
        }

        private static readonly Color IconPlate = new Color(0.24f, 0.19f, 0.15f);
        private static readonly Color IconPlateEdge = new Color(0.45f, 0.33f, 0.22f);
        private static readonly Color IconDark = new Color(0.08f, 0.065f, 0.055f);
        private static readonly Color IconWireBlue = new Color(0.3f, 0.6f, 1f);

        private static Sprite PaintIcon(string name, System.Action<IconCanvas> paint) =>
            PaintSprite(name, new IconCanvas(), paint, IconCanvas128Pivot);

        internal static Sprite PaintSprite(string name, IconCanvas canvas, System.Action<IconCanvas> paint, Vector2 pivot) =>
            PaintSprite(name, canvas, paint, pivot, canvas.H);

        private static readonly Vector2 IconCanvas128Pivot = new Vector2(0.5f, 0.5f);

        /// <summary>Paints a canvas to Art/Common/name.png and imports it as a sprite (PPU = canvas height).</summary>
        internal const string ArtRoot = Root + "/Art";

        // Old short folder names still used by the setup code, and where that art lives now.
        private static readonly Dictionary<string, string> ArtFolders = new Dictionary<string, string>
        {
            {"UI", "UI/Menu"}, {"UI2", "UI/Skin"}, {"Hub2", "Hub/Panel"}, {"Operator", "Hub/Conductor"},
            {"Mirror", "Hub/Mirror"}, {"Console", "Props/Console"}, {"Rooms", "Rooms/Painted"},
        };
        private static Dictionary<string, string> _artIndex;

        /// <summary>
        /// Path of a hand-drawn art file by name: "Player_Down_Walk0", "UI2/Panel_Pause", "Hub2/Elevator".
        /// Names without a folder are looked up anywhere under Art (except the code-painted Art/Common).
        /// The path may not exist (File.Exists tells).
        /// </summary>
        internal static string ArtPath(string name, string ext = ".png")
        {
            int slash = name.LastIndexOf('/');
            if (slash >= 0)
            {
                string folder = name.Substring(0, slash);
                if (ArtFolders.TryGetValue(folder, out string moved)) folder = moved;
                return $"{ArtRoot}/{folder}/{name.Substring(slash + 1)}{ext}";
            }
            string file = name + ext;
            if (_artIndex == null || !_artIndex.ContainsKey(file)) BuildArtIndex();
            return _artIndex.TryGetValue(file, out string path) ? path : $"{ArtRoot}/{name}{ext}";
        }

        private static void BuildArtIndex()
        {
            _artIndex = new Dictionary<string, string>();
            if (!Directory.Exists(ArtRoot)) return;
            var all = new List<string>(Directory.GetFiles(ArtRoot, "*", SearchOption.AllDirectories));
            all.Sort(System.StringComparer.Ordinal);
            foreach (string full in all)
            {
                string path = full.Replace(Path.DirectorySeparatorChar, '/');
                if (path.EndsWith(".meta") || path.StartsWith(Generated + "/") || path.Contains("/Rooms/Puzzle/")) continue;
                string file = Path.GetFileName(path);
                if (!_artIndex.ContainsKey(file)) _artIndex[file] = path;
            }
        }

        /// <summary>
        /// Imports Art/<name>.png as a sprite <paramref name="worldHeight"/> units tall with the
        /// given pivot; null when there is no such file.
        /// </summary>
        internal static Sprite LoadArtSprite(string name, float worldHeight, Vector2 pivot)
        {
            string path = ArtPath(name);
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.GetSourceTextureWidthAndHeight(out int _, out int h);
            float ppu = h / Mathf.Max(0.01f, worldHeight);
            if (imp.textureType != TextureImporterType.Sprite || !Mathf.Approximately(imp.spritePixelsPerUnit, ppu) || imp.spritePivot != pivot)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = pivot;
                imp.SetTextureSettings(st);
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Animation frames Art/<prefix>0.png, <prefix>1.png ... (empty when none).</summary>
        internal static Sprite[] LoadArtFrames(string prefix, float worldHeight, Vector2 pivot)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < 16; i++)
            {
                Sprite s = LoadArtSprite(prefix + i, worldHeight, pivot);
                if (s == null) break;
                list.Add(s);
            }
            return list.ToArray();
        }

        internal static Sprite PaintSprite(string name, IconCanvas canvas, System.Action<IconCanvas> paint, Vector2 pivot, float ppu)
        {
            // Art override: Art/<name>.png wins. It keeps the painted sprite's world height and pivot.
            Sprite ai = LoadArtSprite(name, canvas.H / ppu, pivot);
            if (ai != null) return ai;

            string path = $"{Generated}/{name}.png";
            paint(canvas);
            var tex = new Texture2D(canvas.W, canvas.H, TextureFormat.RGBA32, false);
            tex.SetPixels(canvas.Px);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            // Unchanged art is not rewritten: rewriting every build races the importer for the file
            // (Win32 error 1224) and forces needless reimports.
            if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(png, File.ReadAllBytes(path)))
            {
                File.WriteAllBytes(path, png);
                AssetDatabase.ImportAsset(path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, ppu) || importer.spritePivot != pivot)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void ConsolePlate(IconCanvas c)
        {
            c.Box(6, 6, 122, 122, 14, IconPlateEdge);
            c.Box(12, 12, 116, 116, 10, IconPlate);
            foreach (var (x, y) in new[] { (20f, 20f), (108f, 20f), (20f, 108f), (108f, 108f) }) c.Circle(x, y, 4f, IconPlateEdge);
        }

        private static void PaintWireConsole(IconCanvas c)
        {
            ConsolePlate(c);
            Color[] colors = { WarningRed, new Color(0.95f, 0.8f, 0.2f), IconWireBlue };
            float[] left = { 92f, 64f, 36f };
            float[] right = { 36f, 92f, 64f };
            for (int i = 0; i < 3; i++)
            {
                c.Line(34f, left[i], 94f, right[i], 6f, colors[i] * 0.9f);
            }
            for (int i = 0; i < 3; i++)
            {
                c.Circle(30f, left[i], 9f, colors[i]);
                c.Ring(98f, right[i], 8f, 4f, colors[i]);
                c.Circle(98f, right[i], 4f, IconDark);
            }
        }

        private static void PaintValveConsole(IconCanvas c)
        {
            ConsolePlate(c);
            // gauge bar with green zone and needle (bottom), valve wheel (top)
            c.Box(22, 26, 106, 44, 5, IconDark);
            c.Box(62, 28, 80, 42, 3, new Color(0.35f, 0.85f, 0.4f));
            c.Line(70, 22, 70, 50, 4, new Color(0.95f, 0.92f, 0.85f));
            c.Ring(64, 84, 26, 7, new Color(0.75f, 0.3f, 0.2f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 4f;
                c.Line(64 - Mathf.Cos(a) * 24, 84 - Mathf.Sin(a) * 24, 64 + Mathf.Cos(a) * 24, 84 + Mathf.Sin(a) * 24, 5, new Color(0.6f, 0.25f, 0.17f));
            }
            c.Circle(64, 84, 8, new Color(0.85f, 0.75f, 0.55f));
        }

        private static void PaintMemoryConsole(IconCanvas c)
        {
            ConsolePlate(c);
            Color[] colors = { WarningRed, new Color(0.95f, 0.8f, 0.2f), new Color(0.35f, 0.85f, 0.4f), IconWireBlue };
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 26f : 68f;
                float y = i < 2 ? 68f : 26f;
                c.Box(x, y, x + 34f, y + 34f, 6f, colors[i] * (i == 1 ? 1.15f : 0.6f));
            }
            c.Ring(85f, 85f, 22f, 3f, new Color(1f, 1f, 0.85f, 0.8f));
        }

        private static void PaintFuseConsoleIcon(IconCanvas c)
        {
            ConsolePlate(c);
            Color[] bands = { new Color(0.95f, 0.8f, 0.25f), WarningRed, IconWireBlue, new Color(0.35f, 0.85f, 0.4f) };
            for (int i = 0; i < 4; i++)
            {
                float x = 26f + i * 22f;
                c.Box(x - 8f, 62f, x + 8f, 100f, 3f, IconDark);
                if (i == 2) continue; // one empty socket
                float y = i == 1 ? 30f : 66f; // one fuse still in the tray
                c.Box(x - 6f, y, x + 6f, y + 30f, 3f, new Color(0.92f, 0.88f, 0.8f));
                c.Box(x - 6f, y + 12f, x + 6f, y + 18f, 1f, bands[i]);
            }
        }

        private static void PaintPipeConsoleIcon(IconCanvas c)
        {
            ConsolePlate(c);
            var water = new Color(0.35f, 0.8f, 1f);
            var dry = new Color(0.55f, 0.55f, 0.6f);
            c.Line(18, 64, 64, 64, 12, water);
            c.Line(64, 64, 64, 96, 12, water);
            c.Line(64, 96, 110, 96, 12, water);
            c.Line(30, 32, 98, 32, 12, dry);
            c.Circle(64, 64, 6, water);
            c.Circle(64, 96, 6, water);
        }

        private static void PaintRepairPlate(IconCanvas c, bool red)
        {
            c.Box(18, 30, 110, 98, 10, new Color(0.62f, 0.48f, 0.26f));
            c.Box(22, 34, 106, 94, 8, new Color(0.48f, 0.36f, 0.2f));
            foreach (var (x, y) in new[] { (30f, 42f), (98f, 42f), (30f, 86f), (98f, 86f) })
            {
                c.Circle(x, y, 4.5f, new Color(0.75f, 0.65f, 0.45f));
                c.Line(x - 3, y, x + 3, y, 1.5f, new Color(0.3f, 0.22f, 0.12f));
            }
            c.Circle(64, 64, 20, new Color(0.2f, 0.15f, 0.1f));
            c.Circle(64, 64, 16, red ? WarningRed : new Color(0.85f, 0.72f, 0.45f));
            c.Circle(59, 69, 5, new Color(1f, 1f, 1f, 0.35f));
        }

        private static void PaintOperatorSilhouette(IconCanvas c)
        {
            Color s = Color.white;
            c.Box(40, 8, 88, 70, 12, s);             // torso
            c.Circle(64, 84, 16, s);                 // head
            c.Box(42, 96, 86, 106, 3, s);            // cap
            c.Box(36, 94, 72, 98, 2, s);             // brim
            c.Line(44, 60, 22, 30, 9, s);            // arm to lever
            c.Line(20, 8, 26, 46, 4, s);             // lever
            c.Circle(26, 48, 6, s);
        }

        // =============================================================== UI

        private static void Localize(TMP_Text text, string key)
        {
            var loc = text.gameObject.AddComponent<LocalizedText>();
            Set(loc, "key", key);
            Set(loc, "fallback", text.text);
        }

        private static CompendiumPanel BuildArchivePanel(Transform canvas, CompendiumDatabaseSO db, Sprite uiSprite, Sprite knob)
        {
            var rootGo = new GameObject("Compendium_Panel", typeof(RectTransform));
            rootGo.transform.SetParent(canvas, false);
            var root = (RectTransform)rootGo.transform;
            Anchor(root, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1560f, 900f));
            var outer = rootGo.AddComponent<Image>();
            outer.sprite = uiSprite; outer.type = Image.Type.Sliced; outer.color = new Color(0.42f, 0.29f, 0.18f);
            Image inner = CreateImage(root, "Inner", uiSprite, new Color(0.12f, 0.1f, 0.085f), false);
            Stretch(inner.rectTransform, 14f);
            inner.raycastTarget = false;
            AddRivets(root, knob, 24f, new Color(0.55f, 0.42f, 0.3f));
            for (int i = 0; i < 2; i++)
            {
                Image chain = CreateImage(root, $"Chain_{i}", uiSprite, new Color(0.35f, 0.33f, 0.3f), false);
                Anchor(chain.rectTransform, new Vector2(i == 0 ? 0.08f : 0.92f, 1f), Vector2.zero, new Vector2(12f, 600f));
                chain.rectTransform.pivot = new Vector2(0.5f, 0f);
                chain.rectTransform.anchoredPosition = Vector2.zero;
                chain.transform.SetAsFirstSibling();
            }

            TextMeshProUGUI title = CreateUiText(root, "Title", "ELEVATOR FIELD MANUAL", 44f, Amber * 1.1f);
            TopLeft(title.rectTransform, new Vector2(0f, -28f), new Vector2(1560f, 60f));
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 6f;
            Localize(title, "ui.archive.title");
            Image rule = CreateImage(root, "Title_Rule", uiSprite, new Color(0.42f, 0.29f, 0.18f), false);
            TopLeft(rule.rectTransform, new Vector2(40f, -96f), new Vector2(1480f, 4f));

            // ---- tabs
            string[] tabKeys = { "ui.archive.tab.skills", "ui.archive.tab.weapons", "ui.archive.tab.items", "ui.archive.tab.minigames", "ui.archive.tab.threats" };
            string[] tabFallback = { "SKILLS", "WEAPONS", "ITEMS", "MINI-GAMES", "THREATS & BOSSES" };
            var tabs = new Button[tabKeys.Length];
            for (int i = 0; i < tabs.Length; i++)
            {
                Button tab = CreateUiButton(root, $"Tab_{i}", tabFallback[i], uiSprite, new Color(0.25f, 0.2f, 0.17f));
                TopLeft((RectTransform)tab.transform, new Vector2(120f + Mathf.Max(0, i - 1) * 340f, -110f), new Vector2(300f, 76f));
                if (i == 0) tab.gameObject.SetActive(false); // Skills
                TMP_Text label = tab.GetComponentInChildren<TMP_Text>();
                label.fontStyle = FontStyles.Bold;
                label.enableAutoSizing = true;
                label.fontSizeMin = 20f;
                label.fontSizeMax = 26f;
                label.margin = new Vector4(10f, 0f, 10f, 0f);
                label.color = new Color(0.95f, 0.88f, 0.75f);
                Localize(label, tabKeys[i]);
                tabs[i] = tab;
            }

            // ---- left: scrollable card grid
            Image listBg = CreateImage(root, "List_Panel", uiSprite, new Color(0.075f, 0.062f, 0.055f), false);
            TopLeft(listBg.rectTransform, new Vector2(40f, -200f), new Vector2(660f, 590f));
            var scrollGo = new GameObject("Scroll", typeof(RectTransform));
            scrollGo.transform.SetParent(listBg.transform, false);
            Stretch((RectTransform)scrollGo.transform, 10f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            var viewportGo = new GameObject("Viewport", typeof(RectTransform));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            Stretch((RectTransform)viewportGo.transform, 0f);
            viewportGo.AddComponent<RectMask2D>();
            var viewportImg = viewportGo.AddComponent<Image>();
            viewportImg.color = new Color(0f, 0f, 0f, 0f);
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var content = (RectTransform)contentGo.transform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var grid = contentGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(132f, 160f);
            grid.spacing = new Vector2(10f, 12f);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperLeft;
            contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = (RectTransform)viewportGo.transform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            CompendiumCardView card = BuildCardTemplate(content, uiSprite);

            // ---- right: inspector
            Image detailBg = CreateImage(root, "Inspector_Panel", uiSprite, new Color(0.095f, 0.08f, 0.068f), false);
            TopLeft(detailBg.rectTransform, new Vector2(720f, -200f), new Vector2(800f, 590f));

            TextMeshProUGUI empty = CreateUiText(detailBg.transform, "Empty_Label", "Select an entry.", 28f, new Color(0.55f, 0.5f, 0.44f));
            Stretch(empty.rectTransform, 40f);

            var detailGo = new GameObject("Detail", typeof(RectTransform));
            detailGo.transform.SetParent(detailBg.transform, false);
            Stretch((RectTransform)detailGo.transform, 0f);
            detailGo.AddComponent<CanvasGroup>();

            Image iconFrame = CreateImage(detailGo.transform, "Icon_Frame", uiSprite, new Color(0.42f, 0.29f, 0.18f), false);
            TopLeft(iconFrame.rectTransform, new Vector2(24f, -24f), new Vector2(180f, 180f));
            Image iconBg = CreateImage(iconFrame.transform, "Icon_Bg", uiSprite, new Color(0.05f, 0.04f, 0.035f), false);
            Stretch(iconBg.rectTransform, 6f);
            Image icon = CreateImage(iconFrame.transform, "Icon", null, Color.white, false);
            Stretch(icon.rectTransform, 22f);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;

            TextMeshProUGUI detailTitle = CreateUiText(detailGo.transform, "Title", "Title", 40f, new Color(1f, 0.9f, 0.75f));
            TopLeft(detailTitle.rectTransform, new Vector2(224f, -24f), new Vector2(552f, 60f));
            detailTitle.alignment = TextAlignmentOptions.MidlineLeft;
            detailTitle.fontStyle = FontStyles.Bold;
            detailTitle.enableAutoSizing = true;
            detailTitle.fontSizeMin = 24f;
            detailTitle.fontSizeMax = 40f;

            Image badgePlate = CreateImage(detailGo.transform, "Badge", uiSprite, new Color(0.55f, 0.16f, 0.14f), false);
            TopLeft(badgePlate.rectTransform, new Vector2(224f, -90f), new Vector2(300f, 38f));
            TextMeshProUGUI badge = CreateUiText(badgePlate.transform, "Label", "BADGE", 20f, new Color(1f, 0.88f, 0.8f));
            Stretch(badge.rectTransform, 2f);
            badge.fontStyle = FontStyles.Bold;
            badge.characterSpacing = 3f;

            TextMeshProUGUI stats = CreateUiText(detailGo.transform, "Stats", "", 22f, new Color(0.88f, 0.82f, 0.72f));
            TopLeft(stats.rectTransform, new Vector2(224f, -138f), new Vector2(552f, 118f));
            stats.alignment = TextAlignmentOptions.TopLeft;
            stats.enableAutoSizing = true;
            stats.fontSizeMin = 19f;
            stats.fontSizeMax = 26f;
            stats.lineSpacing = 4f;
            FontSetup.UseBody(stats); // small stat lines read better in the body serif

            Image bodyRule = CreateImage(detailGo.transform, "Body_Rule", uiSprite, new Color(0.3f, 0.22f, 0.15f), false);
            TopLeft(bodyRule.rectTransform, new Vector2(24f, -262f), new Vector2(752f, 3f));

            // body: scrollable text
            var bodyScrollGo = new GameObject("Body_Scroll", typeof(RectTransform));
            bodyScrollGo.transform.SetParent(detailGo.transform, false);
            TopLeft((RectTransform)bodyScrollGo.transform, new Vector2(24f, -276f), new Vector2(752f, 296f));
            var bodyScroll = bodyScrollGo.AddComponent<ScrollRect>();
            var bodyViewport = new GameObject("Viewport", typeof(RectTransform));
            bodyViewport.transform.SetParent(bodyScrollGo.transform, false);
            Stretch((RectTransform)bodyViewport.transform, 0f);
            bodyViewport.AddComponent<RectMask2D>();
            var bvImg = bodyViewport.AddComponent<Image>();
            bvImg.color = new Color(0f, 0f, 0f, 0f);
            TextMeshProUGUI body = CreateUiText(bodyViewport.transform, "Body", "", 27f, new Color(0.9f, 0.85f, 0.76f));
            FontSetup.UseBody(body);
            var bodyRt = body.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.sizeDelta = new Vector2(-12f, 0f);
            bodyRt.anchoredPosition = Vector2.zero;
            body.alignment = TextAlignmentOptions.TopLeft;
            body.lineSpacing = 6f;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bodyScroll.viewport = (RectTransform)bodyViewport.transform;
            bodyScroll.content = bodyRt;
            bodyScroll.horizontal = false;
            bodyScroll.movementType = ScrollRect.MovementType.Clamped;
            bodyScroll.scrollSensitivity = 30f;

            // ---- back
            Button back = CreateUiButton(root, "Back_Button", "BACK", uiSprite, new Color(0.45f, 0.14f, 0.12f));
            Anchor((RectTransform)back.transform, new Vector2(1f, 0f), new Vector2(-64f, 26f), new Vector2(260f, 64f));
            TMP_Text backLabel = back.GetComponentInChildren<TMP_Text>();
            backLabel.fontStyle = FontStyles.Bold;
            backLabel.fontSize = 28f;
            Localize(backLabel, "ui.common.back");

            // ---- controller
            var panel = rootGo.AddComponent<CompendiumPanel>();
            Set(panel, "database", db);
            Set(panel, "panel", root);
            var so = new SerializedObject(panel);
            so.FindProperty("shownPos").vector2Value = new Vector2(0f, -10f);
            so.FindProperty("hiddenPos").vector2Value = new Vector2(0f, -1150f);
            SerializedProperty tabArr = so.FindProperty("tabButtons");
            tabArr.arraySize = tabs.Length;
            for (int i = 0; i < tabs.Length; i++) tabArr.GetArrayElementAtIndex(i).objectReferenceValue = tabs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Set(panel, "scroll", scroll);
            Set(panel, "gridContent", content);
            Set(panel, "cardTemplate", card);
            Set(panel, "detailRoot", detailGo);
            Set(panel, "emptyLabel", empty);
            Set(panel, "detailIcon", icon);
            Set(panel, "detailTitle", detailTitle);
            Set(panel, "detailBadge", badge);
            Set(panel, "detailStats", stats);
            Set(panel, "detailBody", body);
            Set(panel, "detailScroll", bodyScroll);
            Set(panel, "backButton", back);
            AudioSetup.SetCue(panel, "openSound", SoundId.GrateDoor);
            AudioSetup.SetCue(panel, "closeSound", SoundId.UiClick);
            AudioSetup.SetCue(panel, "tabSound", SoundId.UiClick);
            AudioSetup.SetCue(panel, "cardSound", SoundId.MiniGameClick);
            return panel;
        }

        private static CompendiumCardView BuildCardTemplate(Transform parent, Sprite uiSprite)
        {
            var go = new GameObject("Card_Template", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var outline = go.AddComponent<Image>();
            outline.sprite = uiSprite; outline.type = Image.Type.Sliced; outline.color = new Color(0.36f, 0.27f, 0.19f);
            Image inner = CreateImage(go.transform, "Inner", uiSprite, new Color(0.16f, 0.13f, 0.11f), false);
            Stretch(inner.rectTransform, 4f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = inner;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.15f, 1.05f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.7f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;

            Image iconBg = CreateImage(go.transform, "Icon_Bg", uiSprite, new Color(0.07f, 0.06f, 0.05f), false);
            TopLeft(iconBg.rectTransform, new Vector2(14f, -12f), new Vector2(112f, 104f));
            iconBg.raycastTarget = false;
            Image icon = CreateImage(go.transform, "Icon", null, Color.white, false);
            TopLeft(icon.rectTransform, new Vector2(22f, -16f), new Vector2(96f, 96f));
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TextMeshProUGUI label = CreateUiText(go.transform, "Label", "Entry", 17f, new Color(0.9f, 0.84f, 0.74f));
            TopLeft(label.rectTransform, new Vector2(4f, -116f), new Vector2(132f, 50f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 15f;
            label.fontSizeMax = 20f;
            label.fontStyle = FontStyles.Normal;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            FontSetup.UseBody(label);

            var view = go.AddComponent<CompendiumCardView>();
            Set(view, "icon", icon);
            Set(view, "outline", outline);
            Set(view, "label", label);
            AudioSetup.SetCue(view, "hoverSound", SoundId.UiHover);
            return view;
        }

        private static void TopLeft(RectTransform rt, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }
    }
}
