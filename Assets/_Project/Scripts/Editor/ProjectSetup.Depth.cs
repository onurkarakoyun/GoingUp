using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Save;
using Elevator.Enemies;
using Elevator.Hub;
using Elevator.Items;
using Elevator.Player;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Run depth and feel: hit sparks, elites, item-tag synergies, scrap + permanent cabin
    /// upgrades, and the 3/4 top-down look (wall faces, soft shadows, Y sorting).
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string HitSparkPath = PrefabsVfx + "/HitSpark.prefab";
        private const float WallFaceHeight = 0.9f;

        private static SynergyDatabaseSO SynergyDb => GetOrCreate<SynergyDatabaseSO>(DataItems, "SynergyDatabase");
        private static SynergyChannelSO SynergyChannel => GetOrCreate<SynergyChannelSO>(DataEvents, "SynergyActivated");
        private static EliteSettingsSO Elites => GetOrCreate<EliteSettingsSO>(DataEnemies, "EliteSettings");

        // =============================================================== assets

        /// <summary>Runs before the enemy prefab and the player are built.</summary>
        private static void CreateDepthAssets()
        {
            EnsureFolder(PrefabsItems);
            CreateHitSparkPrefab();
            _ = SynergyChannel;
            CreateSynergies();

            EliteSettingsSO e = Elites;
            e.RunState = Load<RunStateSO>(DataRun + "/RunState.asset");
            e.AuraSprite = PaintSprite("Elite_Aura", new IconCanvas(64, 64), PaintSoftGlowDisc, new Vector2(0.5f, 0.5f), 64f);
            EditorUtility.SetDirty(e);

            ConfigureYSorting();
        }

        /// <summary>Called once the enemy shot exists.</summary>
        private static void ConfigureElites(Projectile shot, ProjectileDataSO shotData)
        {
            EliteSettingsSO e = Elites;
            e.ExplosionShot = shot;
            e.ExplosionShotData = shotData;
            EditorUtility.SetDirty(e);
        }

        private static GameObject CreateHitSparkPrefab()
        {
            var go = new GameObject("HitSpark");
            try
            {
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = 0.2f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 0.85f), new Color(1f, 0.7f, 0.3f));
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.playOnAwake = true;
                main.stopAction = ParticleSystemStopAction.Destroy;

                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 9) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 38f;
                shape.radius = 0.02f;
                shape.rotation = new Vector3(0f, 90f, 0f); // cone axis (Z) -> +X, the hit direction

                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.035f;
                renderer.lengthScale = 1.5f;
                renderer.sortingOrder = 30;

                PrefabUtility.SaveAsPrefabAsset(go, HitSparkPath);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(HitSparkPath);
        }

        // ---------------------------------------------------------------- synergies

        private static void CreateSynergies()
        {
            ItemSynergySO Syn(string id, ItemTag tag, Color color, SynergySpecial special, System.Action<IconCanvas> paint, params StatModifier[] bonus)
            {
                var s = GetOrCreate<ItemSynergySO>(DataItems, "Synergy_" + id);
                s.Id = id;
                s.Tag = tag;
                s.Required = 2;
                s.Color = color;
                s.Special = special;
                s.Bonus = bonus;
                s.Icon = PaintIcon("Icon_Synergy_" + id, paint);
                EditorUtility.SetDirty(s);
                return s;
            }
            SynergyDatabaseSO db = SynergyDb;
            db.Synergies = new List<ItemSynergySO>
            {
                Syn("short_circuit", ItemTag.Electric, new Color(0.45f, 0.8f, 1f), SynergySpecial.ChainSpark, PaintSynergyBolt,
                    new StatModifier(StatType.AttackRate, ModifierType.Percentage, 10f)),
                Syn("heavy_metal", ItemTag.Metal, new Color(0.85f, 0.6f, 0.4f), SynergySpecial.HeavyBlows, PaintSynergyAnvil,
                    new StatModifier(StatType.AttackDamage, ModifierType.Percentage, 10f)),
                Syn("tailwind", ItemTag.Swift, new Color(0.5f, 1f, 0.6f), SynergySpecial.None, PaintSynergyWind,
                    new StatModifier(StatType.MoveSpeed, ModifierType.Percentage, 10f),
                    new StatModifier(StatType.AttackRate, ModifierType.Percentage, 10f)),
                Syn("second_wind", ItemTag.Guard, new Color(1f, 0.85f, 0.45f), SynergySpecial.SecondWind, PaintSynergyShield,
                    new StatModifier(StatType.DefenseInvulnerability, ModifierType.Percentage, 15f))
            };
            EditorUtility.SetDirty(db);
        }

        /// <summary>Item families (runs after every item asset exists).</summary>
        private static void ApplyItemTags()
        {
            var tags = new Dictionary<string, ItemTag>
            {
                { "overcharged_battery", ItemTag.Electric },
                { "fuse_box", ItemTag.Electric | ItemTag.Metal },
                { "rusty_gear", ItemTag.Metal },
                { "broken_watch", ItemTag.Metal | ItemTag.Guard },
                { "magic_cloak", ItemTag.Swift },
                { "oiled_boots", ItemTag.Swift },
                { "thick_coat", ItemTag.Guard }
            };
            var db = Load<ItemDatabaseSO>(DataItems + "/ItemDatabase.asset");
            foreach (ItemData item in db.Items)
            {
                if (item == null) continue;
                item.Tags = tags.TryGetValue(item.Id, out ItemTag t) ? t : ItemTag.None;
                EditorUtility.SetDirty(item);
            }
        }

        // ---------------------------------------------------------------- scrap + meta

        /// <summary>Which enemies can roll elite (runs after every definition exists).</summary>
        private static void ConfigureEnemyRewards()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinitionSO", new[] { DataEnemies }))
            {
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (d == null) continue;
                bool boss = d.Id.Contains("boss");
                bool dummy = d.Id.Contains("dummy") || d.Id.Contains("practice");
                d.CanBeElite = !boss && !dummy;
                EditorUtility.SetDirty(d);
            }
        }

        // =============================================================== prefab / scene decoration

        /// <summary>Small candy heart enemies rarely drop (heals 15).</summary>
        private static GameObject CreateHealDropPrefab()
        {
            string path = PrefabsItems + "/HealDrop.prefab";
            var go = new GameObject("HealDrop");
            try
            {
                var visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                visual.transform.localScale = Vector3.one * 0.7f;
                var sr = visual.AddComponent<SpriteRenderer>();
                // The painted candy-apple heart; the old flat heart only if it is missing.
                sr.sprite = LoadArtSprite("Props/HealDrop_CandyHeart", 1f, new Vector2(0.5f, 0.5f))
                            ?? LoadSprite("Assets/_Project/Art/Basic/heart_full.png");
                sr.sortingOrder = 8;
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.35f;
                var pickup = go.AddComponent<Elevator.Items.HealthPickup>();
                Set(pickup, "visual", visual.transform);
                Set(pickup, "healAmount", 15f);
                EnsureFolder(PrefabsItems);
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Enemy prefab: soft shadow, Y-sorted group, elite settings.</summary>
        private static void DecorateEnemyPrefab(GameObject go, SpriteRenderer body)
        {
            SpriteRenderer shadow = AddShadow(go.transform, new Vector3(0f, -0.38f, 0f), new Vector3(1f, 0.36f, 1f), body.sortingOrder - 3);
            AddSortingGroup(go);
            var enemy = go.GetComponent<EnemyBase>();
            Set(enemy, "shadow", shadow);
            Set(enemy, "elites", Elites);
            Set(enemy, "healDrop", CreateHealDropPrefab());
        }

        /// <summary>Player: shadow, Y-sorted group, sparks and synergies.</summary>
        internal static void DecoratePlayer(GameObject player, PlayerWeapon sword, SpriteRenderer body, Assets a)
        {
            bool aiBody = System.IO.File.Exists(ArtPath("Player_Down"));
            AddShadow(player.transform, new Vector3(0f, aiBody ? -0.24f : -0.06f, 0f) * PlayerScale,
                new Vector3(aiBody ? 0.8f : 0.7f, 0.26f, 1f) * PlayerScale, body.sortingOrder - 3);
            AddSortingGroup(player);

            Set(sword, "hitSparkPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(HitSparkPath));
            Set(sword, "chainSparkMaterial", GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture));

            var stats = player.GetComponent<PlayerStatManager>();
            Set(stats, "synergies", SynergyDb);
            Set(stats, "synergyChannel", SynergyChannel);

            var effects = player.AddComponent<PlayerSynergyEffects>();
            Set(effects, "enemyDied", a.EnemyDied);
            player.AddComponent<PlayerItemEffects>(); // Golden Ticket, Vanishing Act
        }

        private static SpriteRenderer AddShadow(Transform parent, Vector3 localPos, Vector3 localScale, int order)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShadowSprite();
            sr.sortingOrder = order;
            return sr;
        }

        private static void AddSortingGroup(GameObject go)
        {
            var group = go.AddComponent<SortingGroup>();
            group.sortingOrder = 10;
        }

        private static Sprite ShadowSprite() =>
            PaintSprite("Shadow_Soft", new IconCanvas(64, 64), PaintShadowDisc, new Vector2(0.5f, 0.5f), 64f);

        // =============================================================== 3/4 view

        /// <summary>
        /// Y sorting: renderers (and sorting groups) on the same order draw by height, so a
        /// character lower on screen stands in front of one above it.
        /// </summary>
        private static void ConfigureYSorting()
        {
            Object renderer = AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Renderer2D.asset");
            if (renderer == null) return;
            var so = new SerializedObject(renderer);
            SerializedProperty mode = so.FindProperty("m_TransparencySortMode");
            SerializedProperty axis = so.FindProperty("m_TransparencySortAxis");
            if (mode == null || axis == null) return;
            mode.enumValueIndex = (int)TransparencySortMode.CustomAxis;
            axis.vector3Value = new Vector3(0f, 1f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }

        /// <summary>
        /// The visible front face of a north wall segment (3/4 view): bricks hanging down from the
        /// wall top, solid, with a soft shadow on the floor below it.
        /// </summary>
        private static void AddWallFace(Transform parent, string name, Vector2 wallCenter, float width, int layer)
        {
            float top = wallCenter.y - WallT / 2f;
            var face = new GameObject(name) { layer = layer };
            face.transform.SetParent(parent, false);
            face.transform.position = new Vector2(wallCenter.x, top - WallFaceHeight / 2f);
            var sr = face.AddComponent<SpriteRenderer>();
            sr.sprite = WallFaceSprite();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, WallFaceHeight);
            sr.color = new Color(0.62f, 0.56f, 0.5f);
            sr.sortingOrder = -62;
            var col = face.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, WallFaceHeight);

            var shade = new GameObject(name + "_Shade");
            shade.transform.SetParent(parent, false);
            shade.transform.position = new Vector2(wallCenter.x, top - WallFaceHeight - 0.25f);
            var ssr = shade.AddComponent<SpriteRenderer>();
            ssr.sprite = PaintSprite("Wall_FloorShade", new IconCanvas(8, 32), PaintVerticalShade, new Vector2(0.5f, 0.5f), 64f);
            shade.transform.localScale = new Vector3(width / 0.125f, 1f, 1f); // sprite is 0.125 x 0.5 units
            ssr.sortingOrder = -98;
        }

        private static Sprite WallFaceSprite()
        {
            Sprite s = PaintSprite("Wall_FaceBricks", new IconCanvas(128, 58), PaintWallBricks, new Vector2(0.5f, 0.5f), 64f);
            string path = AssetDatabase.GetAssetPath(s);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect || importer.wrapMode != TextureWrapMode.Repeat || importer.filterMode != FilterMode.Point)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
                s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return s;
        }

        // =============================================================== painters

        private static void PaintShadowDisc(IconCanvas c)
        {
            for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float dx = (x + 0.5f - c.W / 2f) / (c.W / 2f), dy = (y + 0.5f - c.H / 2f) / (c.H / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                c.Px[y * c.W + x] = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, a) * 0.42f);
            }
        }

        private static void PaintSoftGlowDisc(IconCanvas c)
        {
            for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float dx = (x + 0.5f - c.W / 2f) / (c.W / 2f), dy = (y + 0.5f - c.H / 2f) / (c.H / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                c.Px[y * c.W + x] = new Color(1f, 1f, 1f, a * a);
            }
        }

        private static void PaintVerticalShade(IconCanvas c)
        {
            for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                c.Px[y * c.W + x] = new Color(0f, 0f, 0f, 0.45f * (y / (float)(c.H - 1)) * (y / (float)(c.H - 1)));
        }

        /// <summary>Running-bond bricks with a lit top lip; 2 x ~0.9 units, tiles horizontally.</summary>
        private static void PaintWallBricks(IconCanvas c)
        {
            var rng = new System.Random(11);
            var mortar = new Color(0.22f, 0.19f, 0.17f);
            for (int i = 0; i < c.Px.Length; i++) c.Px[i] = mortar;
            const int rowH = 12, brickW = 32;
            for (int row = 0; row * rowH < c.H - 6; row++)
            {
                int y0 = row * rowH + 1, y1 = Mathf.Min(c.H - 7, y0 + rowH - 2);
                int offset = row % 2 == 0 ? 0 : brickW / 2;
                for (int bx = -brickW; bx < c.W + brickW; bx += brickW)
                {
                    int x0 = bx + offset + 1, x1 = bx + offset + brickW - 1;
                    float tone = 0.8f + (float)rng.NextDouble() * 0.25f;
                    for (int y = y0; y < y1; y++)
                    for (int x = Mathf.Max(0, x0); x < Mathf.Min(c.W, x1); x++)
                    {
                        float k = tone * (y == y1 - 1 ? 1.12f : y == y0 ? 0.82f : 1f);
                        c.Px[y * c.W + x] = new Color(0.58f * k, 0.5f * k, 0.44f * k, 1f);
                    }
                }
            }
            // Lit top lip, darker bottom where the wall meets the floor.
            for (int x = 0; x < c.W; x++)
            {
                for (int y = c.H - 6; y < c.H; y++) c.Px[y * c.W + x] = new Color(0.78f, 0.72f, 0.64f, 1f);
                c.Px[x] = new Color(0.12f, 0.1f, 0.09f, 1f);
            }
        }

        private static void PaintSynergyBolt(IconCanvas c)
        {
            ConsolePlate(c);
            var ink = new Color(0.07f, 0.06f, 0.05f);
            var col = new Color(0.45f, 0.8f, 1f);
            c.Line(70, 108, 48, 62, 16, ink); c.Line(48, 62, 80, 66, 16, ink); c.Line(80, 66, 58, 20, 16, ink);
            c.Line(70, 108, 48, 62, 9, col); c.Line(48, 62, 80, 66, 9, col); c.Line(80, 66, 58, 20, 9, col);
        }

        private static void PaintSynergyAnvil(IconCanvas c)
        {
            ConsolePlate(c);
            var ink = new Color(0.07f, 0.06f, 0.05f);
            var metal = new Color(0.85f, 0.6f, 0.4f);
            c.Inked(IconCanvas.BoxSdf(28, 70, 100, 90, 4), metal, 3f, ink);
            c.Inked(IconCanvas.BoxSdf(52, 40, 76, 72, 3), metal, 3f, ink);
            c.Inked(IconCanvas.BoxSdf(38, 26, 90, 42, 4), metal, 3f, ink);
        }

        private static void PaintSynergyWind(IconCanvas c)
        {
            ConsolePlate(c);
            var col = new Color(0.5f, 1f, 0.6f);
            c.Line(24, 84, 92, 84, 9, col); c.Ring(92, 94, 10, 7, col);
            c.Line(32, 62, 104, 62, 9, col);
            c.Line(24, 40, 84, 40, 9, col); c.Ring(84, 30, 10, 7, col);
        }

        private static void PaintSynergyShield(IconCanvas c)
        {
            ConsolePlate(c);
            var ink = new Color(0.07f, 0.06f, 0.05f);
            var gold = new Color(1f, 0.85f, 0.45f);
            c.Inked((x, y) =>
            {
                float dx = Mathf.Abs(x - 64f);
                if (y > 60f) return Mathf.Max(dx - 34f, y - 104f);
                float w = 34f * (y - 20f) / 40f;
                return Mathf.Max(dx - w, 20f - y);
            }, gold, 4f, ink);
            c.Line(64, 34, 64, 92, 6, ink);
        }
    }
}
