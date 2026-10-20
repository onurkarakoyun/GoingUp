using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Enemies;
using Elevator.MiniGames;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// The Shatterling mini-boss (edge-to-edge teleporter that throws its own cubes) and the
    /// bullet-lock console (a lock that only enemy bullets can open).
    /// </summary>
    public static partial class ProjectSetup
    {
        // =============================================================== Shatterling

        private static void CreateShatterBossAssets()
        {
            Sprite bossSprite = PaintSprite("Enemy_Shatterling", new IconCanvas(128, 128), PaintShatterling, new Vector2(0.5f, 0.5f), 128f);
            Sprite shardSprite = PaintSprite("Shard_Cube", new IconCanvas(32, 32), PaintShardCube, new Vector2(0.5f, 0.5f), 32f);

            var shardData = GetOrCreate<ProjectileDataSO>(DataCombat, "ShatterShardData");
            shardData.Speed = 8.5f;
            shardData.Damage = 12f;
            shardData.Lifetime = 3f;
            shardData.KnockbackForce = 4f;
            shardData.ObstacleMask = LayerMask.GetMask("Default", ObstaclesLayer);
            EditorUtility.SetDirty(shardData);
            Projectile shard = CreateShardPrefab(PrefabsDir + "/ShatterShard.prefab", shardSprite);

            var b = GetOrCreate<ShatterBossBehaviourSO>(DataEnemies, "Behaviour_ShatterBoss");
            b.ShardPrefab = shard;
            b.ShardData = shardData;
            b.CameraShake = Load<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");
            EditorUtility.SetDirty(b);

            var shot = Load<GameObject>(PrefabsDir + "/EnemyShot.prefab").GetComponent<Projectile>();
            var shotData = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            Define("Enemy_MiniBoss_Shatter", "miniboss_shatter", $"{Generated}/Enemy_Shatterling.png", new Color(0.72f, 0.88f, 1f),
                   1.9f, 0.5f, hp: 480f, speed: 0.5f, accel: 10f, resist: 1f, contact: 18f, knock: 12f, b, shot, shotData);
            _ = bossSprite;
        }

        private static Projectile CreateShardPrefab(string path, Sprite sprite)
        {
            var go = new GameObject("ShatterShard");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = new Color(0.8f, 0.93f, 1f);
                sr.sortingOrder = 20;
                go.transform.localScale = Vector3.one * 0.6f;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;
                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(0.75f, 0.75f);
                go.AddComponent<Projectile>();
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Projectile>();
        }

        /// <summary>A loose cluster of pale cubes held together around one cold eye.</summary>
        private static void PaintShatterling(IconCanvas c)
        {
            var ink = new Color(0.06f, 0.07f, 0.1f);
            var light = new Color(0.92f, 0.96f, 1f);
            var mid = new Color(0.68f, 0.76f, 0.88f);
            var dark = new Color(0.42f, 0.5f, 0.64f);
            var rng = new System.Random(5);
            // cubes on a jittered 4x4 grid, corners dropped so it reads as a rough sphere
            for (int gy = 0; gy < 4; gy++)
            for (int gx = 0; gx < 4; gx++)
            {
                bool corner = (gx == 0 || gx == 3) && (gy == 0 || gy == 3);
                if (corner) continue;
                float x = 22 + gx * 22 + (float)rng.NextDouble() * 6 - 3;
                float y = 22 + gy * 22 + (float)rng.NextDouble() * 6 - 3;
                float s = 10 + (float)rng.NextDouble() * 3;
                c.Inked(IconCanvas.BoxSdf(x - s, y - s, x + s, y + s, 2.5f), mid, 2.5f, ink);
                c.Box(x - s, y + s * 0.2f, x + s, y + s, 2.5f, light);     // lit top face
                c.Box(x + s * 0.35f, y - s, x + s, y + s * 0.2f, 2f, dark); // shaded side
            }
            // floating loose bits
            c.Inked(IconCanvas.BoxSdf(6, 60, 14, 68, 1.5f), mid, 2f, ink);
            c.Inked(IconCanvas.BoxSdf(112, 52, 121, 61, 1.5f), mid, 2f, ink);
            c.Inked(IconCanvas.BoxSdf(58, 112, 66, 120, 1.5f), mid, 2f, ink);
            // eye
            c.Inked(IconCanvas.CircleSdf(64, 64, 15), new Color(0.1f, 0.12f, 0.18f), 2.5f, ink);
            c.Circle(64, 64, 9, new Color(0.45f, 0.9f, 1f));
            c.Circle(64, 64, 4, new Color(0.05f, 0.08f, 0.12f));
            c.Circle(60, 68, 2.2f, Color.white);
        }

        private static void PaintShardCube(IconCanvas c)
        {
            var ink = new Color(0.06f, 0.07f, 0.1f);
            c.Inked(IconCanvas.BoxSdf(5, 5, 27, 27, 3f), new Color(0.75f, 0.84f, 0.95f), 2.5f, ink);
            c.Box(6, 16, 26, 26, 2.5f, new Color(0.95f, 0.98f, 1f));
            c.Box(18, 6, 26, 16, 2f, new Color(0.5f, 0.58f, 0.72f));
        }

        // =============================================================== Bullet lock console

        private static WorldMiniGameBase BuildBulletLockConsole(Transform slot, Vector2 position, FloorAssets f)
        {
            GameObject root = BuildConsoleShell(slot, "Console_BulletLock", position, new Vector2(3.4f, 1.6f), "BULLET LOCK", out SpriteRenderer light);
            var game = root.AddComponent<BulletLockMiniGame>();
            Sprite white = GetWhiteSprite();
            Sprite circle = GetCircleSprite();

            SpriteRenderer Quad(string name, Transform parent, Vector2 local, Vector2 size, Color color, int order, Sprite sprite = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = local;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite != null ? sprite : white;
                sr.color = color;
                sr.sortingOrder = order;
                return sr;
            }

            // Three lamps on the console face.
            var lamps = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++) lamps[i] = Quad($"Lamp_{i}", root.transform, new Vector2(-0.7f + i * 0.7f, 0f), Vector2.one * 0.34f,
                                                           new Color(0.25f, 0.22f, 0.2f), 6, circle);

            // The rail and the sliding lock plate below the console.
            const float railY = -2.1f;
            Quad("Rail", root.transform, new Vector2(0f, railY), new Vector2(4.2f, 0.12f), new Color(0.3f, 0.27f, 0.24f), 3);
            Quad("RailEnd_L", root.transform, new Vector2(-2.1f, railY), new Vector2(0.16f, 0.4f), new Color(0.45f, 0.36f, 0.25f), 3);
            Quad("RailEnd_R", root.transform, new Vector2(2.1f, railY), new Vector2(0.16f, 0.4f), new Color(0.45f, 0.36f, 0.25f), 3);
            Sprite lockSprite = PaintSprite("Console_LockPlate", new IconCanvas(64, 64), PaintLockPlate, new Vector2(0.5f, 0.5f), 64f);
            var plate = new GameObject("LockPlate") { layer = LayerMask.NameToLayer(InteractableLayer) };
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector2(0f, railY);
            plate.transform.localScale = Vector3.one * 1.1f;
            var plateSr = plate.AddComponent<SpriteRenderer>();
            plateSr.sprite = lockSprite;
            plateSr.sortingOrder = 7;
            var plateCol = plate.AddComponent<BoxCollider2D>();
            plateCol.isTrigger = true;
            plateCol.size = new Vector2(0.85f, 0.95f);
            var target = plate.AddComponent<BulletLockTarget>();
            Set(target, "game", game);

            // Shooters appear in the far corners of the room.
            Vector2 roomCenter = slot.parent != null ? (Vector2)slot.parent.position : position;
            Vector2[] corners =
            {
                roomCenter + new Vector2(-RoomW / 2f + 2f, RoomH / 2f - 1.8f),
                roomCenter + new Vector2(RoomW / 2f - 2f, RoomH / 2f - 1.8f)
            };
            var points = new Transform[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                var p = new GameObject($"ShooterSpawn_{i}").transform;
                p.SetParent(root.transform, false);
                p.position = corners[i];
                points[i] = p;
            }

            Set(game, "lockPlate", plate.transform);
            SetArray(game, "lamps", lamps);
            Set(game, "railHalfWidth", 1.7f);
            Set(game, "enemyPrefab", f.EnemyPrefab);
            Set(game, "shooter", Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Shooter.asset"));
            Set(game, "targets", f.A.TargetRegistry);
            SetArray(game, "spawnPoints", points);
            FinishConsole(root, game, "bullet_lock", light, new MiniGamePart[0], f);
            return game;
        }

        private static void PaintLockPlate(IconCanvas c)
        {
            var ink = new Color(0.07f, 0.06f, 0.05f);
            var brass = new Color(0.82f, 0.64f, 0.3f);
            c.Ring(32, 40, 13, 6, ink);
            c.Ring(32, 40, 13, 3.2f, new Color(0.6f, 0.62f, 0.66f));
            c.Inked(IconCanvas.BoxSdf(12, 6, 52, 40, 5f), brass, 3f, ink);
            c.Box(14, 28, 50, 38, 4f, new Color(0.95f, 0.8f, 0.45f));
            c.Circle(32, 22, 5, ink);
            c.Box(30, 10, 34, 22, 1f, ink);
        }

        private static void PaintBulletLockIcon(IconCanvas c)
        {
            ConsolePlate(c);
            var ink = new Color(0.07f, 0.06f, 0.05f);
            c.Ring(64, 72, 18, 7, new Color(0.6f, 0.62f, 0.66f));
            c.Inked(IconCanvas.BoxSdf(38, 30, 90, 74, 6f), new Color(0.82f, 0.64f, 0.3f), 3f, ink);
            c.Circle(64, 52, 6, ink);
            // incoming bullets
            c.Circle(104, 100, 7, new Color(0.75f, 0.3f, 1f));
            c.Line(104, 100, 116, 112, 4, new Color(0.75f, 0.3f, 1f, 0.5f));
            c.Circle(24, 100, 7, new Color(0.75f, 0.3f, 1f));
            c.Line(24, 100, 12, 112, 4, new Color(0.75f, 0.3f, 1f, 0.5f));
        }
    }
}
