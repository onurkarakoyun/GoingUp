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
    /// lamp-board console (flip bulbs and their neighbours until all are lit).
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

        // =============================================================== Lamp board console

        /// <summary>3x3 bulbs; a click flips a bulb and its neighbours. Light them all.</summary>
        private static WorldMiniGameBase BuildLampConsole(Transform slot, Vector2 position, FloorAssets f)
        {
            GameObject root = BuildConsoleShell(slot, "Console_Lamps", position, new Vector2(3.1f, 3.0f), "LAMP BOARD", out SpriteRenderer light);
            var game = root.AddComponent<LampGridMiniGame>();
            Sprite on = LoadArtSprite("Console/Lamp_On", 0.82f, new Vector2(0.5f, 0.5f));
            Sprite off = LoadArtSprite("Console/Lamp_Off", 0.82f, new Vector2(0.5f, 0.5f));
            Sprite fallback = GetCircleSprite();
            Sprite glowSprite = GetSoftDiscSprite();
            const int size = 3;
            const float step = 0.88f;
            var parts = new MiniGamePart[size * size];
            var glows = new SpriteRenderer[size * size];
            for (int i = 0; i < parts.Length; i++)
            {
                int x = i % size, y = i / size;
                var local = new Vector2((x - 1) * step, (1 - y) * step - 0.05f);
                Vector2 partSize = on != null ? Vector2.one : Vector2.one * 0.5f;
                MiniGamePart part = CreatePart(root.transform, i, local, partSize, off != null ? off : fallback, Color.white, $"Lamp_{i}");
                part.GetComponent<CircleCollider2D>().radius = on != null ? 0.36f : 0.7f;

                var glowGo = new GameObject($"Glow_{i}");
                glowGo.transform.SetParent(root.transform, false);
                glowGo.transform.localPosition = local;
                glowGo.transform.localScale = Vector3.one * (0.95f / Mathf.Max(0.01f, glowSprite.bounds.size.x));
                var glow = glowGo.AddComponent<SpriteRenderer>();
                glow.sprite = glowSprite;
                glow.color = new Color(1f, 0.72f, 0.3f, 0f);
                glow.sortingOrder = 5;
                glows[i] = glow;
                parts[i] = part;
            }
            Set(game, "litSprite", on);
            Set(game, "unlitSprite", off);
            SetArray(game, "glows", glows);
            FinishConsole(root, game, "lamp_grid", light, parts, f);
            return game;
        }

        private static void PaintLampConsoleIcon(IconCanvas c)
        {
            ConsolePlate(c);
            var ink = new Color(0.07f, 0.06f, 0.05f);
            for (int i = 0; i < 9; i++)
            {
                float x = 36 + (i % 3) * 28, y = 36 + (i / 3) * 28;
                bool lit = i % 2 == 0;
                c.Circle(x, y, 10, ink);
                c.Circle(x, y, 8, lit ? new Color(1f, 0.78f, 0.35f) : new Color(0.25f, 0.23f, 0.22f));
            }
        }
    }
}
