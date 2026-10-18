using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Player;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Weapon assets (sword, spear, hammer, daggers, crossbow) and the weapon database.</summary>
    internal static class WeaponSetup
    {
        internal const string DataWeapons = Root + "/Data/Weapons";
        internal const string DatabasePath = DataWeapons + "/WeaponDatabase.asset";

        internal static WeaponDatabaseSO Ensure()
        {
            AudioSetup.EnsureFolderPath(DataWeapons);
            PlayerArt.Sprites art = PlayerArt.Create();
            Projectile bolt = CreateBoltPrefab(art.Bolt, out ProjectileDataSO boltData);

            WeaponDataSO sword = Weapon("Weapon_Sword", "sword", "Sword", art.Sword, art.Sword, new Vector2(0.14f, 0f), 0.85f, -115f,
                new Color(1f, 0.96f, 0.88f, 0.55f), 0.35f, true,
                new MeleeStrike { Name = "Slash", Damage = 10f, Range = 1.35f, ArcDegrees = 110f, Knockback = 1.5f, SwingFrom = 75f, SwingTo = -75f },
                new MeleeStrike { Name = "Back Slash", Damage = 10f, Range = 1.35f, ArcDegrees = 110f, Knockback = 1.5f, SwingFrom = -75f, SwingTo = 75f },
                new MeleeStrike
                {
                    Name = "Thrust", Damage = 18f, Range = 1.75f, ArcDegrees = 40f, Knockback = 7f,
                    Windup = 0.09f, Active = 0.12f, Recovery = 0.22f, SwingFrom = 0f, SwingTo = 0f,
                    Thrust = true, ThrustReach = 0.55f, LungeSpeed = 9f, LungeSeconds = 0.08f, MoveSpeedScale = 0.3f, ShakeOnHit = true
                });

            WeaponDataSO spear = Weapon("Weapon_Spear", "spear", "Spear", art.Spear, art.Spear, new Vector2(0.05f, 0f), 0.9f, -100f,
                new Color(0.85f, 0.95f, 1f, 0.5f), 0.4f, true,
                new MeleeStrike
                {
                    Name = "Jab", Damage = 13f, Range = 2.2f, ArcDegrees = 28f, Knockback = 2.5f,
                    Windup = 0.08f, Active = 0.1f, Recovery = 0.16f, SwingFrom = 0f, SwingTo = 0f,
                    Thrust = true, ThrustReach = 0.7f, MoveSpeedScale = 0.5f
                },
                new MeleeStrike
                {
                    Name = "Jab", Damage = 13f, Range = 2.2f, ArcDegrees = 28f, Knockback = 2.5f,
                    Windup = 0.08f, Active = 0.1f, Recovery = 0.16f, SwingFrom = 0f, SwingTo = 0f,
                    Thrust = true, ThrustReach = 0.7f, MoveSpeedScale = 0.5f
                },
                new MeleeStrike
                {
                    Name = "Lunge", Damage = 22f, Range = 2.6f, ArcDegrees = 32f, Knockback = 8f,
                    Windup = 0.14f, Active = 0.12f, Recovery = 0.28f, SwingFrom = 0f, SwingTo = 0f,
                    Thrust = true, ThrustReach = 0.9f, LungeSpeed = 11f, LungeSeconds = 0.1f, MoveSpeedScale = 0.25f, ShakeOnHit = true
                });

            WeaponDataSO hammer = Weapon("Weapon_Hammer", "hammer", "Sledgehammer", art.Hammer, art.Hammer, new Vector2(0.1f, 0f), 0.95f, -125f,
                new Color(1f, 0.75f, 0.45f, 0.6f), 0.45f, true,
                new MeleeStrike
                {
                    Name = "Wide Swing", Damage = 24f, Range = 1.6f, ArcDegrees = 170f, Knockback = 6f,
                    Windup = 0.2f, Active = 0.12f, Recovery = 0.25f, SwingFrom = 100f, SwingTo = -100f, MoveSpeedScale = 0.35f
                },
                new MeleeStrike
                {
                    Name = "Slam", Damage = 34f, Range = 1.85f, ArcDegrees = 220f, Knockback = 12f,
                    Windup = 0.32f, Active = 0.1f, Recovery = 0.4f, SwingFrom = -110f, SwingTo = 100f, MoveSpeedScale = 0.2f, ShakeOnHit = true
                });

            WeaponDataSO daggers = Weapon("Weapon_Daggers", "daggers", "Twin Daggers", art.Daggers, art.Daggers, new Vector2(0.12f, 0f), 0.8f, -110f,
                new Color(0.9f, 1f, 0.9f, 0.45f), 0.25f, true,
                Dagger("Cut", 6f, 50f, -50f), Dagger("Cut", 6f, -50f, 50f), Dagger("Cut", 6f, 50f, -50f),
                new MeleeStrike
                {
                    Name = "Stab", Damage = 10f, Range = 1.25f, ArcDegrees = 50f, Knockback = 4f,
                    Windup = 0.04f, Active = 0.07f, Recovery = 0.14f, SwingFrom = 0f, SwingTo = 0f,
                    Thrust = true, ThrustReach = 0.35f, LungeSpeed = 8f, LungeSeconds = 0.06f, MoveSpeedScale = 0.6f
                });

            WeaponDataSO crossbow = Weapon("Weapon_Crossbow", "crossbow", "Crossbow", art.Crossbow, art.Crossbow, new Vector2(0.18f, 0f), 0.85f, 0f,
                Color.clear, 0.3f, false);
            crossbow.Kind = WeaponKind.Ranged;
            crossbow.ProjectilePrefab = bolt;
            crossbow.ProjectileData = boltData;
            crossbow.ShotsPerSecond = 1.6f;
            crossbow.MoveSpeedScaleWhileFiring = 0.75f;
            EditorUtility.SetDirty(crossbow);

            var db = GetOrCreate<WeaponDatabaseSO>(DataWeapons, "WeaponDatabase");
            db.Default = sword;
            db.Weapons = new List<WeaponDataSO> { sword, spear, hammer, daggers, crossbow };
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        private static MeleeStrike Dagger(string name, float damage, float from, float to) => new MeleeStrike
        {
            Name = name, Damage = damage, Range = 1.05f, ArcDegrees = 100f, Knockback = 0.8f,
            Windup = 0.02f, Active = 0.06f, Recovery = 0.05f, SwingFrom = from, SwingTo = to, MoveSpeedScale = 0.75f
        };

        private static WeaponDataSO Weapon(string asset, string id, string name, Sprite icon, Sprite held, Vector2 offset, float scale,
                                           float restAngle, Color trail, float comboWindow, bool parry, params MeleeStrike[] strikes)
        {
            var w = GetOrCreate<WeaponDataSO>(DataWeapons, asset);
            w.Id = id;
            w.DisplayName = name;
            w.Icon = icon;
            w.HeldSprite = held;
            w.HeldOffset = offset;
            w.HeldScale = scale;
            w.RestAngle = restAngle;
            w.TrailColor = trail;
            w.Kind = WeaponKind.Melee;
            w.Strikes = strikes;
            w.ComboWindow = comboWindow;
            w.CanParry = parry;
            EditorUtility.SetDirty(w);
            return w;
        }

        private static Projectile CreateBoltPrefab(Sprite sprite, out ProjectileDataSO data)
        {
            data = GetOrCreate<ProjectileDataSO>(DataCombat, "BoltData");
            data.Speed = 15f;
            data.Damage = 15f;
            data.Lifetime = 1.2f;
            data.KnockbackForce = 3f;
            data.ObstacleMask = LayerMask.GetMask("Default", ObstaclesLayer);
            EditorUtility.SetDirty(data);

            string path = PrefabsDir + "/Bolt.prefab";
            var go = new GameObject("Bolt");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 20;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;
                var col = go.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.12f;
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
