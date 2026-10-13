using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ElevatorGame.Editor
{
    public static class GameSpriteGenerator
    {
        [MenuItem("Tools/Elevator Game/Generate All Sprites")]
        public static void GenerateAllSprites()
        {
            if (!Directory.Exists("Assets/Sprites"))
            {
                Directory.CreateDirectory("Assets/Sprites");
            }

            // 1. Heart Full (64x64)
            SaveSprite("heart_full", 64, 64, (x, y) =>
            {
                float nx = (x - 32f) / 28f;
                float ny = (y - 30f) / 28f;
                ny -= Mathf.Sqrt(Mathf.Abs(nx)) * 0.5f;
                float dist = nx * nx + ny * ny;
                if (dist <= 0.85f)
                {
                    if (dist > 0.72f) return new Color(0.35f, 0.05f, 0.08f, 1f);
                    if (nx < -0.2f && ny > 0.1f) return new Color(1f, 0.65f, 0.7f, 1f);
                    return new Color(0.92f, 0.15f, 0.22f, 1f);
                }
                return Color.clear;
            });

            // 2. Heart Empty (64x64)
            SaveSprite("heart_empty", 64, 64, (x, y) =>
            {
                float nx = (x - 32f) / 28f;
                float ny = (y - 30f) / 28f;
                ny -= Mathf.Sqrt(Mathf.Abs(nx)) * 0.5f;
                float dist = nx * nx + ny * ny;
                if (dist <= 0.85f)
                {
                    if (dist > 0.68f) return new Color(0.2f, 0.2f, 0.25f, 1f);
                    return new Color(0.08f, 0.08f, 0.1f, 0.75f);
                }
                return Color.clear;
            });

            // 3. Tear Projectile (32x32)
            SaveSprite("tear_projectile", 32, 32, (x, y) =>
            {
                float nx = (x - 16f) / 13f;
                float ny = (y - 14f) / 13f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r <= 0.9f)
                {
                    if (r > 0.75f) return new Color(0.1f, 0.35f, 0.8f, 1f);
                    if (nx < -0.15f && ny > 0.15f) return new Color(0.85f, 0.95f, 1f, 1f);
                    return new Color(0.25f, 0.7f, 1f, 0.95f);
                }
                return Color.clear;
            });

            // 4. Player (64x64) Isaac style
            SaveSprite("player", 64, 64, (x, y) =>
            {
                float nx = (x - 32f) / 26f;
                float ny = (y - 32f) / 26f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r <= 1f)
                {
                    if (r > 0.9f) return new Color(0.22f, 0.16f, 0.14f, 1f);
                    // Eyes
                    float eyeL = Mathf.Sqrt((nx + 0.35f) * (nx + 0.35f) + (ny - 0.1f) * (ny - 0.1f));
                    float eyeR = Mathf.Sqrt((nx - 0.35f) * (nx - 0.35f) + (ny - 0.1f) * (ny - 0.1f));
                    if (eyeL < 0.2f || eyeR < 0.2f)
                    {
                        if (eyeL < 0.06f || eyeR < 0.06f) return Color.white;
                        return new Color(0.08f, 0.08f, 0.1f, 1f);
                    }
                    // Blood/Tear tracks under eyes
                    if (ny < 0f && ((nx > -0.44f && nx < -0.26f) || (nx > 0.26f && nx < 0.44f)))
                    {
                        return new Color(0.3f, 0.65f, 0.95f, 0.9f);
                    }
                    if (Mathf.Abs(ny + 0.35f) < 0.06f && Mathf.Abs(nx) < 0.14f)
                    {
                        return new Color(0.35f, 0.15f, 0.15f, 1f);
                    }
                    return new Color(0.95f, 0.82f, 0.74f, 1f);
                }
                return Color.clear;
            });

            // 5. Enemy Floating Heart (64x64) - Anatomy Heart from Isaac screenshot
            SaveSprite("enemy_floating_heart", 64, 64, (x, y) =>
            {
                float nx = (x - 32f) / 25f;
                float ny = (y - 30f) / 25f;
                // Aorta top tubes
                if (y > 45 && Mathf.Abs(x - 30) < 10)
                {
                    if (x < 26) return new Color(0.25f, 0.4f, 0.8f, 1f); // Blue pulmonary artery
                    return new Color(0.7f, 0.12f, 0.15f, 1f); // Red aorta arch
                }
                // Heart shape
                ny -= Mathf.Sqrt(Mathf.Abs(nx)) * 0.4f;
                float r = nx * nx + ny * ny;
                if (r <= 0.95f)
                {
                    if (r > 0.8f) return new Color(0.2f, 0.03f, 0.05f, 1f); // Dark border
                    // Glistening highlight
                    if (nx < -0.1f && ny > 0.2f) return new Color(1f, 0.5f, 0.55f, 1f);
                    // Muscle texture & veins
                    float vein = Mathf.Sin((x * 2f + y * 3f) * 0.15f);
                    if (vein > 0.8f) return new Color(0.45f, 0.05f, 0.08f, 1f);
                    return new Color(0.75f, 0.12f, 0.18f, 1f);
                }
                return Color.clear;
            });

            // 6. Enemy Crying Mask (64x64) - From Isaac screenshot
            SaveSprite("enemy_crying_mask", 64, 64, (x, y) =>
            {
                float nx = (x - 32f) / 26f;
                float ny = (y - 32f) / 28f;
                float r = nx * nx + ny * ny;
                if (r <= 1f)
                {
                    if (r > 0.86f) return new Color(0.18f, 0.18f, 0.2f, 1f);
                    // Hollow dark eyes
                    float eyeL = Mathf.Sqrt((nx + 0.32f) * (nx + 0.32f) + (ny - 0.2f) * (ny - 0.2f));
                    float eyeR = Mathf.Sqrt((nx - 0.32f) * (nx - 0.32f) + (ny - 0.2f) * (ny - 0.2f));
                    if (eyeL < 0.22f || eyeR < 0.22f) return new Color(0.05f, 0.05f, 0.06f, 1f);

                    // Weeping blood streak from right eye
                    if (nx > 0.2f && nx < 0.42f && ny < 0.15f && ny > -0.7f)
                    {
                        return new Color(0.7f, 0.08f, 0.12f, 0.95f);
                    }
                    // Agonized hollow open mouth
                    float mouth = Mathf.Sqrt((nx * 1.6f) * (nx * 1.6f) + (ny + 0.35f) * (ny + 0.35f));
                    if (mouth < 0.32f) return new Color(0.04f, 0.04f, 0.05f, 1f);

                    // Stone mask texture
                    float shade = (1f - r) * 0.15f;
                    return new Color(0.82f + shade, 0.8f + shade, 0.8f + shade, 1f);
                }
                return Color.clear;
            });

            // 7. Blood Splatter Decal (64x64) - Matches screenshot blood pools
            SaveSprite("blood_splat", 64, 64, (x, y) =>
            {
                float nx = (x - 32f) / 24f;
                float ny = (y - 32f) / 24f;
                float noise = Mathf.PerlinNoise(x * 0.15f, y * 0.15f) * 1.5f;
                float dist = (nx * nx + ny * ny) * (1.2f + noise);
                if (dist < 1.0f)
                {
                    float alpha = Mathf.Clamp01(1.2f - dist);
                    float dark = dist > 0.7f ? 0.6f : 1.0f;
                    return new Color(0.55f * dark, 0.04f * dark, 0.06f * dark, alpha * 0.85f);
                }
                // Random satellite droplets
                if (((x * 17 + y * 23) % 43 == 0) && (nx * nx + ny * ny < 1.8f))
                {
                    return new Color(0.5f, 0.03f, 0.05f, 0.7f);
                }
                return Color.clear;
            });

            // 8. Isaac Dungeon Floor (256x256) - Dark gloomy stone basement floor
            SaveSprite("isaac_dungeon_floor", 256, 256, (x, y) =>
            {
                // Dark gloomy slate with subtle grid and stains
                int tx = x % 64;
                int ty = y % 64;
                float edge = (tx == 0 || ty == 0 || tx == 63 || ty == 63) ? -0.04f : 0f;
                float noise = (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 0.08f;
                float baseCol = 0.13f + noise + edge;
                return new Color(baseCol * 1.05f, baseCol, baseCol * 0.95f, 1f);
            });

            // 9. Isaac Dungeon Wall Tile (64x64) - Chunky rounded stone bricks with border shadows
            SaveSprite("isaac_dungeon_wall", 64, 64, (x, y) =>
            {
                int brickY = y / 20;
                int offsetX = (brickY % 2 == 0) ? 0 : 16;
                int brickX = (x + offsetX) % 32;

                bool isMortar = (y % 20 < 3) || (brickX < 3);
                if (isMortar) return new Color(0.04f, 0.04f, 0.05f, 1f); // Deep mortar shadow

                // Stone surface shading (beveled 3D look)
                float bx = (brickX - 16f) / 14f;
                float by = ((y % 20) - 10f) / 8f;
                float dist = Mathf.Max(Mathf.Abs(bx), Mathf.Abs(by));
                float shade = Mathf.Clamp01(1.1f - dist * 0.5f);
                float noise = (Mathf.PerlinNoise(x * 0.1f, y * 0.1f) - 0.5f) * 0.06f;

                float r = (0.24f + noise) * shade;
                float g = (0.25f + noise) * shade;
                float b = (0.27f + noise) * shade;
                return new Color(r, g, b, 1f);
            });

            // 10. Isaac Demon Door Gate (96x80) - Gargoyle / demon stone doorway
            SaveSprite("door_demon_gate", 96, 80, (x, y) =>
            {
                float nx = (x - 48f) / 44f;
                float ny = (y - 35f) / 35f;
                float r = nx * nx + ny * ny;

                // Demon stone horns on top
                if (y > 55 && (Mathf.Abs(x - 24) < 10 || Mathf.Abs(x - 72) < 10))
                {
                    return new Color(0.2f, 0.18f, 0.22f, 1f);
                }
                // Arch outline
                if (r <= 1.05f && r > 0.65f)
                {
                    return new Color(0.28f, 0.26f, 0.3f, 1f);
                }
                // Open black doorway
                if (r <= 0.65f && y > 10)
                {
                    return new Color(0.04f, 0.03f, 0.05f, 0.95f);
                }
                // Threshold floor
                if (y <= 10) return new Color(0.18f, 0.18f, 0.2f, 1f);
                return Color.clear;
            });

            // 11. Skull Icon (32x32) - for boss health bar
            SaveSprite("icon_skull", 32, 32, (x, y) =>
            {
                float nx = (x - 16f) / 12f;
                float ny = (y - 18f) / 12f;
                float r = nx * nx + ny * ny;
                if (r <= 1f)
                {
                    if (r > 0.85f) return new Color(0.15f, 0.12f, 0.1f, 1f);
                    // Eye sockets
                    if (Mathf.Sqrt((nx + 0.3f) * (nx + 0.3f) + (ny - 0.1f) * (ny - 0.1f)) < 0.24f ||
                        Mathf.Sqrt((nx - 0.3f) * (nx - 0.3f) + (ny - 0.1f) * (ny - 0.1f)) < 0.24f)
                    {
                        return new Color(0.1f, 0.08f, 0.08f, 1f);
                    }
                    return new Color(0.85f, 0.8f, 0.72f, 1f);
                }
                // Teeth
                if (y < 9 && Mathf.Abs(x - 16) < 8)
                {
                    if (x % 4 == 0) return Color.black;
                    return new Color(0.8f, 0.75f, 0.68f, 1f);
                }
                return Color.clear;
            });

            // 12. Fusebox Panel (64x64)
            SaveSprite("fusebox_panel", 64, 64, (x, y) =>
            {
                // Border
                if (x <= 2 || x >= 61 || y <= 2 || y >= 61) return new Color(0.12f, 0.12f, 0.14f, 1f);
                // Corner screws
                if ((x < 8 && y < 8) || (x > 55 && y < 8) || (x < 8 && y > 55) || (x > 55 && y > 55))
                {
                    if ((x == 4 && y == 4) || (x == 59 && y == 4) || (x == 4 && y == 59) || (x == 59 && y == 59)) return Color.black;
                    return new Color(0.6f, 0.6f, 0.65f, 1f);
                }
                // Danger diagonal stripes on upper plate
                if (y > 44 && ((x + y) % 12 < 5)) return new Color(0.85f, 0.7f, 0.15f, 1f);
                // Main metal body
                if (x > 6 && x < 57 && y > 6 && y < 44)
                {
                    if (x == 7 || x == 56 || y == 7 || y == 43) return new Color(0.15f, 0.16f, 0.18f, 1f);
                    return new Color(0.24f, 0.26f, 0.28f, 1f);
                }
                return new Color(0.35f, 0.38f, 0.4f, 1f);
            });

            // 13. Electric Hazard (64x64)
            SaveSprite("electric_hazard", 64, 64, (x, y) =>
            {
                if (x <= 1 || x >= 62 || y <= 1 || y >= 62) return new Color(0.8f, 0.1f, 0.1f, 1f);
                // Caution hazard stripes
                if ((x + y) % 14 < 6) return new Color(0.95f, 0.2f, 0.2f, 0.9f);
                return new Color(0.25f, 0.05f, 0.08f, 0.9f);
            });

            // 14. Key Floor (32x32)
            SaveSprite("key_floor", 32, 32, (x, y) =>
            {
                // Ring head
                float hx = (x - 10f) / 7f;
                float hy = (y - 20f) / 7f;
                float hr = hx * hx + hy * hy;
                if (hr <= 1.0f && hr >= 0.35f) return new Color(1f, 0.84f, 0f, 1f);
                // Shaft
                if (x >= 14 && x <= 27 && Mathf.Abs(y - 14) <= 2) return new Color(0.95f, 0.78f, 0f, 1f);
                // Teeth
                if ((x == 22 || x == 26) && y >= 8 && y <= 12) return new Color(0.95f, 0.78f, 0f, 1f);
                return Color.clear;
            });

            // 15. Skill Icon EMP (48x48)
            SaveSprite("skill_icon_emp", 48, 48, (x, y) =>
            {
                float dx = (x - 24f) / 20f;
                float dy = (y - 24f) / 20f;
                float d = dx * dx + dy * dy;
                if (d <= 1f)
                {
                    if (d > 0.85f) return new Color(0.2f, 0.6f, 0.9f, 1f);
                    // Lightning bolt
                    if ((Mathf.Abs(x - 24 + (y - 24) * 0.5f) < 4) || (Mathf.Abs(x - 24 - (y - 24) * 0.3f) < 4))
                    {
                        return new Color(0.85f, 0.95f, 1f, 1f);
                    }
                    return new Color(0.1f, 0.25f, 0.45f, 0.95f);
                }
                return Color.clear;
            });

            // 16. Skill Icon Hook (48x48)
            SaveSprite("skill_icon_hook", 48, 48, (x, y) =>
            {
                float dx = (x - 24f) / 20f;
                float dy = (y - 24f) / 20f;
                float d = dx * dx + dy * dy;
                if (d <= 1f)
                {
                    if (d > 0.85f) return new Color(0.6f, 0.65f, 0.7f, 1f);
                    // Harpoon tip / anchor
                    if (Mathf.Abs(x - 24) < 3 && y >= 10 && y <= 38) return Color.white;
                    if (y <= 16 && Mathf.Abs(x - 24) <= 10 && y >= 12) return new Color(0.8f, 0.85f, 0.9f, 1f);
                    return new Color(0.2f, 0.22f, 0.26f, 0.95f);
                }
                return Color.clear;
            });

            // 17. Skill Icon Dash (48x48)
            SaveSprite("skill_icon_dash", 48, 48, (x, y) =>
            {
                float dx = (x - 24f) / 20f;
                float dy = (y - 24f) / 20f;
                float d = dx * dx + dy * dy;
                if (d <= 1f)
                {
                    if (d > 0.85f) return new Color(0.4f, 0.9f, 0.7f, 1f);
                    // Ghost trail lines
                    if ((x + y) % 8 < 3 && Mathf.Abs(dx) < 0.6f && Mathf.Abs(dy) < 0.6f) return new Color(0.7f, 1f, 0.85f, 1f);
                    return new Color(0.12f, 0.35f, 0.28f, 0.95f);
                }
                return Color.clear;
            });

            AssetDatabase.Refresh();

            string[] spriteFiles = {
                "heart_full", "heart_empty", "tear_projectile", "player",
                "enemy_floating_heart", "enemy_crying_mask", "blood_splat",
                "isaac_dungeon_floor", "isaac_dungeon_wall", "door_demon_gate", "icon_skull",
                "fusebox_panel", "electric_hazard", "key_floor",
                "skill_icon_emp", "skill_icon_hook", "skill_icon_dash"
            };

            foreach (var f in spriteFiles)
            {
                string p = "Assets/Sprites/" + f + ".png";
                var importer = AssetImporter.GetAtPath(p) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spritePixelsPerUnit = 64;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;

                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);

                    importer.SaveAndReimport();
                }
            }

            Debug.Log("[GameSpriteGenerator] All Isaac-style dungeon sprites generated successfully!");
        }

        private static void SaveSprite(string name, int w, int h, Func<int, int, Color> pixelFunc)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, pixelFunc(x, y));
                }
            }
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            string path = "Assets/Sprites/" + name + ".png";
            File.WriteAllBytes(path, bytes);
        }
    }
}
