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
            Sprite cube = PaintSprite("Shard_Cube", new IconCanvas(32, 32), PaintShardCube, new Vector2(0.5f, 0.5f), 32f);
            Sprite eye = PaintSprite("Shard_CubeEye", new IconCanvas(32, 32), PaintShardEye, new Vector2(0.5f, 0.5f), 32f);
            PaintSprite("Enemy_Shatterling", new IconCanvas(128, 128), PaintShatterling, new Vector2(0.5f, 0.5f), 128f);

            var b = GetOrCreate<ShatterBossBehaviourSO>(DataEnemies, "Behaviour_ShatterBoss");
            b.CubeSprite = cube;
            b.EyeSprite = eye;
            b.Shape = (string[])ShatterShape.Clone();
            b.CellSize = 0.5f;
            b.EdgeOffset = 7f;
            b.LaneHalfHeight = 2.6f;
            b.CubeTravelSeconds = 1.25f;
            b.CubeStagger = 0.07f;
            b.ArcHeight = 2.2f;
            b.CubeDamage = 12f;
            b.PathMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);
            b.CameraShake = Load<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");
            EditorUtility.SetDirty(b);

            var shot = Load<GameObject>(PrefabsDir + "/EnemyShot.prefab").GetComponent<Projectile>();
            var shotData = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            // Sprite = archive icon only; in play the body is built from cubes by the behaviour.
            Define("Enemy_MiniBoss_Shatter", "miniboss_shatter", $"{Generated}/Enemy_Shatterling.png", Color.white,
                   1f, 0.6f, hp: 480f, speed: 0.5f, accel: 10f, resist: 1f, contact: 18f, knock: 12f, b, shot, shotData);
        }

        private static readonly string[] ShatterShape = { "####", ".o##", "..##", "..##", ".###", ".###" };

        /// <summary>Archive icon: the cube body, as in play.</summary>
        private static void PaintShatterling(IconCanvas c)
        {
            const float cell = 19f;
            float ox = 64f - cell * 2f, oy = 64f + cell * 3f;
            for (int y = 0; y < ShatterShape.Length; y++)
            for (int x = 0; x < ShatterShape[y].Length; x++)
            {
                char ch = ShatterShape[y][x];
                if (ch == '.') continue;
                float x0 = ox + x * cell, y1 = oy - y * cell;
                PaintCubeAt(c, x0 + 1, y1 - cell + 1, x0 + cell - 1, y1 - 1, ch == 'o');
            }
        }

        private static void PaintCubeAt(IconCanvas c, float x0, float y0, float x1, float y1, bool eye)
        {
            var ink = new Color(0.06f, 0.07f, 0.1f);
            float w = x1 - x0, h = y1 - y0;
            c.Inked(IconCanvas.BoxSdf(x0, y0, x1, y1, w * 0.1f), new Color(0.75f, 0.84f, 0.95f), w * 0.08f, ink);
            c.Box(x0 + w * 0.05f, y0 + h * 0.5f, x1 - w * 0.05f, y1 - h * 0.05f, w * 0.08f, new Color(0.95f, 0.98f, 1f));
            c.Box(x0 + w * 0.6f, y0 + h * 0.05f, x1 - w * 0.05f, y0 + h * 0.5f, w * 0.06f, new Color(0.5f, 0.58f, 0.72f));
            if (!eye) return;
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            c.Circle(cx, cy, w * 0.36f, ink);
            c.Circle(cx, cy, w * 0.26f, new Color(0.45f, 0.9f, 1f));
            c.Circle(cx - w * 0.06f, cy, w * 0.11f, new Color(0.05f, 0.08f, 0.12f));
            c.Circle(cx - w * 0.12f, cy + w * 0.1f, w * 0.05f, Color.white);
        }

        private static void PaintShardCube(IconCanvas c) => PaintCubeAt(c, 2, 2, 30, 30, false);
        private static void PaintShardEye(IconCanvas c) => PaintCubeAt(c, 2, 2, 30, 30, true);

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
            Set(game, "shooter", Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset"));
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
