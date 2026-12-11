using System.Collections.Generic;
using System.IO;
using Elevator.Combat;
using Elevator.Player;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// The six weapons from the design sheet (Art/Weapons): Tool of Justice (the starting blade),
    /// Demolition Hammer, Guardian's Blade, Cold Gun, Rockbuster and Optic Visor.
    /// </summary>
    internal static class WeaponSetup
    {
        internal const string DataWeapons = Root + "/Data/Weapons";
        internal const string DatabasePath = DataWeapons + "/WeaponDatabase.asset";
        private const string WeaponArt = Root + "/Art/Weapons";
        private const string GlowPath = Root + "/Art/Rooms/Puzzle/Generic/DoorGlow.png";

        internal static WeaponDatabaseSO Ensure()
        {
            AudioSetup.EnsureFolderPath(DataWeapons);
            PlayerArt.Sprites art = PlayerArt.Create();
            Sprite glow = ArtSprite(GlowPath, 256f);

            // ---- melee
            WeaponDataSO justice = Weapon("Weapon_Sword", "sword", "Tool of Justice", "tool_of_justice", new Vector2(0.14f, 0f), 0.95f, -115f,
                new Color(1f, 0.96f, 0.88f, 0.55f), 0.35f, true,
                new MeleeStrike { Name = "Slash", Damage = 10f, Range = 1.35f, ArcDegrees = 110f, Knockback = 1.5f, SwingFrom = 75f, SwingTo = -75f },
                new MeleeStrike { Name = "Back Slash", Damage = 10f, Range = 1.35f, ArcDegrees = 110f, Knockback = 1.5f, SwingFrom = -75f, SwingTo = 75f },
                new MeleeStrike
                {
                    Name = "Thrust", Damage = 18f, Range = 1.75f, ArcDegrees = 40f, Knockback = 7f,
                    Windup = 0.09f, Active = 0.12f, Recovery = 0.22f, SwingFrom = 0f, SwingTo = 0f,
                    Thrust = true, ThrustReach = 0.55f, LungeSpeed = 9f, LungeSeconds = 0.08f, MoveSpeedScale = 0.3f, ShakeOnHit = true
                });

            // Slow but significant damage.
            WeaponDataSO hammer = Weapon("Weapon_Hammer", "hammer", "Demolition Hammer", "demolition_hammer", new Vector2(0.1f, 0f), 1.05f, -125f,
                new Color(1f, 0.45f, 0.35f, 0.6f), 0.5f, true,
                new MeleeStrike
                {
                    Name = "Wide Swing", Damage = 30f, Range = 1.7f, ArcDegrees = 170f, Knockback = 7f,
                    Windup = 0.26f, Active = 0.12f, Recovery = 0.3f, SwingFrom = 100f, SwingTo = -100f, MoveSpeedScale = 0.3f
                },
                new MeleeStrike
                {
                    Name = "Slam", Damage = 46f, Range = 1.95f, ArcDegrees = 220f, Knockback = 14f,
                    Windup = 0.4f, Active = 0.1f, Recovery = 0.45f, SwingFrom = -110f, SwingTo = 100f, MoveSpeedScale = 0.15f, ShakeOnHit = true
                });

            // Every swing at full health also sends a golden beam.
            WeaponDataSO guardian = Weapon("Weapon_GuardiansBlade", "guardians_blade", "Guardian's Blade", "guardians_blade", new Vector2(0.14f, 0f), 1f, -115f,
                new Color(1f, 0.85f, 0.35f, 0.6f), 0.35f, true,
                new MeleeStrike { Name = "Slash", Damage = 11f, Range = 1.4f, ArcDegrees = 110f, Knockback = 2f, SwingFrom = 75f, SwingTo = -75f },
                new MeleeStrike { Name = "Back Slash", Damage = 11f, Range = 1.4f, ArcDegrees = 110f, Knockback = 2f, SwingFrom = -75f, SwingTo = 75f });
            guardian.BeamAtFullHealth = true;
            // Hand-drawn swings with the flaming blade (Art/Guardian_Atk*): same scale and feet as the body.
            guardian.AttackSide = ProjectSetup.LoadArtFrames("Guardian_AtkSide", 1.554f, new Vector2(0.5f, 0.105f));
            guardian.AttackUp = ProjectSetup.LoadArtFrames("Guardian_AtkUp", 1.554f, new Vector2(0.5f, 0.14f));
            guardian.AttackDown = ProjectSetup.LoadArtFrames("Guardian_AtkDown", 1.554f, new Vector2(0.5f, 0.14f));
            guardian.AttackSideFacesLeft = false; // wind-up behind, the flaming cut lands on the right
            guardian.ProjectilePrefab = Shot("GuardianBeam", glow, new Color(1f, 0.82f, 0.3f), new Vector2(1.1f, 0.38f), 0.3f,
                speed: 13f, damage: 12f, lifetime: 0.6f, knockback: 3f, pierce: true, out guardian.ProjectileData);
            DressFlame(guardian.ProjectilePrefab, 0.6f);
            EditorUtility.SetDirty(guardian);

            // ---- ranged
            // Slows enemies down. Suitable to use on bats and birds.
            WeaponDataSO cold = Ranged("Weapon_ColdGun", "cold_gun", "Cold Gun", "cold_gun", 2.2f, 0.8f,
                Shot("ColdShot", glow, new Color(0.55f, 0.85f, 1f), new Vector2(0.5f, 0.5f), 0.18f,
                    speed: 11f, damage: 8f, lifetime: 1.1f, knockback: 1f, pierce: false, out ProjectileDataSO coldData), coldData);
            coldData.SlowScale = 0.45f;
            coldData.SlowSeconds = 2.5f;
            EditorUtility.SetDirty(coldData);

            // A gun with infinite bullets. Rock and roll.
            WeaponDataSO rock = Ranged("Weapon_Rockbuster", "rockbuster", "Rockbuster", "rockbuster", 4.5f, 0.85f,
                Shot("RockShot", glow, new Color(1f, 0.92f, 0.35f), new Vector2(0.32f, 0.32f), 0.12f,
                    speed: 16f, damage: 5f, lifetime: 0.9f, knockback: 1.5f, pierce: false, out ProjectileDataSO rockData), rockData);

            // Laser beams that pierce through enemies.
            WeaponDataSO visor = Ranged("Weapon_OpticVisor", "optic_visor", "Optic Visor", "optic_visor", 1.1f, 0.7f,
                Shot("VisorLaser", art.Bolt != null ? art.Bolt : glow, new Color(1f, 0.3f, 0.25f), new Vector2(1.6f, 0.22f), 0.15f,
                    speed: 22f, damage: 14f, lifetime: 0.8f, knockback: 2f, pierce: true, out ProjectileDataSO visorData), visorData);

            var db = GetOrCreate<WeaponDatabaseSO>(DataWeapons, "WeaponDatabase");
            db.Default = justice;
            db.Weapons = new List<WeaponDataSO> { justice, hammer, guardian, cold, rock, visor };
            EditorUtility.SetDirty(db);

            // The old weapons are gone.
            foreach (string old in new[] { "Weapon_Spear", "Weapon_Daggers", "Weapon_Crossbow" })
                AssetDatabase.DeleteAsset($"{DataWeapons}/{old}.asset");
            AssetDatabase.SaveAssets();
            return db;
        }

        private static Sprite ArtSprite(string path, float ppu)
        {
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType != TextureImporterType.Sprite || !Mathf.Approximately(imp.spritePixelsPerUnit, ppu))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Weapon art drawn on the sheet, sized so its longest side is about one unit.</summary>
        private static Sprite WeaponSprite(string file)
        {
            string path = $"{WeaponArt}/{file}.png";
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.GetSourceTextureWidthAndHeight(out int w, out int h);
            return ArtSprite(path, Mathf.Max(w, h));
        }

        private static WeaponDataSO Weapon(string asset, string id, string name, string art, Vector2 offset, float scale,
                                           float restAngle, Color trail, float comboWindow, bool parry, params MeleeStrike[] strikes)
        {
            Sprite sprite = WeaponSprite(art);
            var w = GetOrCreate<WeaponDataSO>(DataWeapons, asset);
            w.Id = id;
            w.DisplayName = name;
            w.Icon = sprite;
            w.HeldSprite = sprite;
            w.HeldOffset = offset;
            w.HeldScale = scale;
            w.RestAngle = restAngle;
            w.TrailColor = trail;
            w.Kind = WeaponKind.Melee;
            w.Strikes = strikes;
            w.ComboWindow = comboWindow;
            w.CanParry = parry;
            w.BeamAtFullHealth = false;
            w.ProjectilePrefab = null;
            w.ProjectileData = null;
            EditorUtility.SetDirty(w);
            return w;
        }

        private static WeaponDataSO Ranged(string asset, string id, string name, string art, float shotsPerSecond, float moveScale,
                                           Projectile shot, ProjectileDataSO data)
        {
            WeaponDataSO w = Weapon(asset, id, name, art, new Vector2(0.18f, 0f), 0.75f, 0f, Color.clear, 0.3f, false);
            w.Kind = WeaponKind.Ranged;
            w.ProjectilePrefab = shot;
            w.ProjectileData = data;
            w.ShotsPerSecond = shotsPerSecond;
            w.MoveSpeedScaleWhileFiring = moveScale;
            EditorUtility.SetDirty(w);
            return w;
        }

        /// <summary>A tinted projectile prefab (sprite stretched to <paramref name="size"/> world units).</summary>
        /// <summary>
        /// Guardian's Blade's shot: the painted fire crescent (Art/Weapons/Guardian_Flame) with
        /// flicker, embers and afterimages instead of a stretched glow.
        /// </summary>
        private static void DressFlame(Projectile shot, float lifetime)
        {
            Sprite flame = ProjectSetup.LoadArtSprite("Weapons/Guardian_Flame", 1f, new Vector2(0.5f, 0.5f));
            if (shot == null || flame == null) return;
            string path = AssetDatabase.GetAssetPath(shot.gameObject);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var sr = root.transform.Find("Visual").GetComponent<SpriteRenderer>();
                sr.sprite = flame;
                sr.color = Color.white;
                Vector2 size = flame.bounds.size;
                sr.transform.localScale = new Vector3(2.1f / size.x, 1.45f / size.y, 1f);
                root.GetComponent<CircleCollider2D>().radius = 0.5f;
                // Fresh component so tuning in FlameSlashFx's defaults always lands.
                var old = root.GetComponent<FlameSlashFx>();
                if (old != null) Object.DestroyImmediate(old, true);
                var fx = root.AddComponent<FlameSlashFx>();
                Set(fx, "flame", sr);
                Set(fx, "lifetime", lifetime);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Projectile Shot(string name, Sprite sprite, Color color, Vector2 size, float radius,
                                       float speed, float damage, float lifetime, float knockback, bool pierce, out ProjectileDataSO data)
        {
            data = GetOrCreate<ProjectileDataSO>(DataCombat, name + "Data");
            data.Speed = speed;
            data.Damage = damage;
            data.Lifetime = lifetime;
            data.KnockbackForce = knockback;
            data.Pierce = pierce;
            data.SlowScale = 1f;
            data.SlowSeconds = 0f;
            data.ObstacleMask = LayerMask.GetMask("Default", ObstaclesLayer);
            EditorUtility.SetDirty(data);

            string path = PrefabsDir + "/" + name + ".prefab";
            var go = new GameObject(name);
            try
            {
                var visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                var sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = color;
                sr.sortingOrder = 20;
                if (sprite != null)
                    visual.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = radius;
                var projectile = go.AddComponent<Projectile>();
                Set(projectile, "alignToDirection", true);
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Projectile>();
        }
    }
}
