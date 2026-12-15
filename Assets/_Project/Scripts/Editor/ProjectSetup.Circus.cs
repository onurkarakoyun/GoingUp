using System.Collections.Generic;
using System.IO;
using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Enemies;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Circus floor enemies from the concept sheets: Blingo (balloon charger), Screwball (grabbing
    /// jack-in-the-box) and Dep. Bigshot (popgun lobber). Art: Art/Enemy_&lt;id&gt;_0.png cut from the drawings.
    /// </summary>
    public static partial class ProjectSetup
    {
        /// <summary>White disc with a soft edge and a brighter rim: floor markers and shockwaves.</summary>
        private static Sprite GetSoftDiscSprite()
        {
            string path = $"{Generated}/Fx_SoftDisc.png";
            if (!System.IO.File.Exists(path))
            {
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    // Solid-ish fill, brighter rim, soft outer edge.
                    float a = d > 1f ? 0f : Mathf.Lerp(0.7f, 1f, Edge(0.55f, 0.9f, d)) * (1f - Edge(0.92f, 1f, d));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spritePixelsPerUnit = n;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Another view of an enemy (Art/name.png) at the same pixel density as its main sprite.</summary>
        private static Sprite SameDensity(string name, Sprite main)
        {
            string path = ArtPath(name);
            if (main == null || !File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            ((TextureImporter)AssetImporter.GetAtPath(path)).GetSourceTextureWidthAndHeight(out int _, out int h);
            return LoadArtSprite(name, h / main.pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        // GLSL-style smoothstep (Mathf.SmoothStep interpolates between its first two arguments instead).
        private static float Edge(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static void CreateCircusEnemies()
        {
            var shake = Load<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");
            const string baseSprite = "Assets/_Project/Art/Basic/enemy_chaser.png";

            // Blingo: charges at anything that moves; the tail balloon inflates on the wind-up and pops on impact.
            var blingo = GetOrCreate<ChargerBehaviourSO>(DataEnemies, "Behaviour_Blingo");
            blingo.StalkSpeedScale = 0.6f;
            blingo.TriggerRange = 7f;
            blingo.TelegraphSeconds = 0.55f;
            blingo.DashSpeed = 13f;
            blingo.MaxDashSeconds = 0.85f;
            blingo.RecoverSeconds = 0.7f;
            blingo.WallStunSeconds = 1.6f;
            blingo.WallImpactShake = shake;
            Define("Enemy_Blingo", "blingo", baseSprite, Color.white, 1.25f, 0.42f,
                   hp: 40f, speed: 2.6f, accel: 20f, resist: 0.5f, contact: 18f, knock: 12f, blingo, null, null);
            // The toy car is drawn from three sides, balloon tail included (no separate inflating balloon).
            var blingoDef = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            blingoDef.SpriteUp = SameDensity("Blingo_Up", blingoDef.Sprite);
            blingoDef.SpriteDown = SameDensity("Blingo_Down", blingoDef.Sprite);
            EditorUtility.SetDirty(blingoDef);
            blingo.BalloonSprite = null;
            EditorUtility.SetDirty(blingo);

            // Screwball: stays put, punches a spring glove out and holds the player.
            var screw = GetOrCreate<GrabberBehaviourSO>(DataEnemies, "Behaviour_Grabber");
            Define("Enemy_Screwball", "screwball", baseSprite, Color.white, 1.6f, 0.5f,
                   hp: 70f, speed: 0f, accel: 0f, resist: 1f, contact: 10f, knock: 8f, screw, null, null);
            Vector2 sSize = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset").Sprite.bounds.size * 1.6f;
            screw.GloveSprite = LoadArtSprite("Screwball_Glove", 1f, new Vector2(0.5f, 0.5f));
            screw.GloveHeight = sSize.y * 0.34f;
            screw.LeftRest = new Vector2(-sSize.x * 0.62f, sSize.y * 0.02f);
            screw.RightRest = new Vector2(sSize.x * 0.62f, -sSize.y * 0.18f);
            screw.SpringMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);
            screw.ReachRange = 3.4f;
            // Held until the player mashes E (Interact) to tear free.
            screw.Input = Load<Elevator.Input.InputReaderSO>(DataInput + "/InputReader.asset");
            screw.MashPresses = 6;
            EditorUtility.SetDirty(screw);

            // Dep. Bigshot: popgun at the sky, corks land on a floor marker.
            var bigshot = GetOrCreate<LobberBehaviourSO>(DataEnemies, "Behaviour_Lobber");
            bigshot.CorkSprite = LoadSprite("Assets/_Project/Art/Basic/tear_projectile.png");
            bigshot.ImpactShake = shake;
            Sprite disc = GetSoftDiscSprite();
            Material unlit = GetUnlitMaterial("Mat_Backdrop", GetWhiteSprite().texture);
            bigshot.MarkerSprite = disc;
            bigshot.MarkerMaterial = unlit;
            bigshot.MarkerColor = new Color(1f, 0.2f, 0.1f, 0.6f);
            EditorUtility.SetDirty(bigshot);
            // The marionette sheriff (strings and all, so drawn larger): stand / shoot / horse poses.
            Define("Enemy_Bigshot", "bigshot", baseSprite, Color.white, 2.8f, 0.36f,
                   hp: 35f, speed: 2f, accel: 16f, resist: 0f, contact: 8f, knock: 5f, bigshot, null, null);
            Sprite bigshotStand = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset").Sprite;
            bigshot.StandSprite = bigshotStand;
            bigshot.ShootSprite = SameDensity("Bigshot_Shoot", bigshotStand);
            bigshot.HorseSprite = SameDensity("Bigshot_Horse", bigshotStand);
            bigshot.ImpactShake = shake;
            EditorUtility.SetDirty(bigshot);

            // GhostSpawn: blobs gather into a ghost, then it flies straight at you.
            var ghost = GetOrCreate<GhostBehaviourSO>(DataEnemies, "Behaviour_Ghost");
            Define("Enemy_GhostSpawn", "ghostspawn", baseSprite, Color.white, 1.55f, 0.38f,
                   hp: 18f, speed: 2.6f, accel: 10f, resist: 0.2f, contact: 8f, knock: 4f, ghost, null, null);
            var ghostDef = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_GhostSpawn.asset");
            var spawnFrames = new List<Sprite>();
            for (int i = 1; i <= 6; i++)
            {
                Sprite fr = SameDensity("Ghost_Spawn" + i, ghostDef.Sprite);
                if (fr != null) spawnFrames.Add(fr);
            }
            ghost.SpawnFrames = spawnFrames.ToArray();
            EditorUtility.SetDirty(ghost);

            var shot = Load<GameObject>(PrefabsDir + "/EnemyShot.prefab").GetComponent<Projectile>();
            var shotData = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");

            // Mini-boss: Karl, Eurl & Hawnk (slide, juggle, honk).
            var trio = GetOrCreate<CircusTrioBehaviourSO>(DataEnemies, "Behaviour_CircusTrio");
            trio.CameraShake = shake;
            trio.MarkerSprite = disc;
            trio.MarkerMaterial = unlit;
            EditorUtility.SetDirty(trio);
            Define("Enemy_MiniBoss_Circus", "miniboss_circus", baseSprite, Color.white, 2.8f, 0.5f,
                   hp: 480f, speed: 2.4f, accel: 20f, resist: 0.9f, contact: 18f, knock: 12f, trio, shot, shotData);
            // Hawnk was cut out of the trio art so he can be shot off on his own (same pixel density).
            Sprite trioSprite = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_MiniBoss_Circus.asset").Sprite;
            if (trioSprite != null && File.Exists(ArtPath("Hawnk")))
            {
                AssetDatabase.ImportAsset(ArtPath("Hawnk"));
                ((TextureImporter)AssetImporter.GetAtPath(ArtPath("Hawnk"))).GetSourceTextureWidthAndHeight(out int _, out int hh);
                trio.HawnkSprite = LoadArtSprite("Hawnk", hh / trioSprite.pixelsPerUnit, new Vector2(0.5f, 0.5f));
            }
            trio.HawnkOffset = new Vector2(0.858f, 0.466f);
            trio.HawnkHealth = 60f;
            EditorUtility.SetDirty(trio);

            // End boss: Amorphioso (slam, goo dive, show-off).
            var amor = GetOrCreate<AmorphiosoBehaviourSO>(DataEnemies, "Behaviour_Amorphioso");
            amor.CameraShake = shake;
            amor.MarkerSprite = disc;
            amor.MarkerMaterial = unlit;
            amor.SlamMarkerColor = new Color(1f, 0.2f, 0.1f, 0.6f);
            amor.PuddleColor = new Color(1f, 0.97f, 0.82f, 1f);
            amor.SecondFormScale = 1.1f;
            EditorUtility.SetDirty(amor);
            Define("Enemy_EndBoss_Circus", "endboss_circus", baseSprite, Color.white, 3.6f, 0.45f,
                   hp: 1500f, speed: 1.8f, accel: 16f, resist: 1f, contact: 22f, knock: 14f, amor, shot, shotData);

            // Floor 1 end boss: Madam Velour (hand slams on a marked rectangle, sticky goo; red eyes when enraged).
            DefineVelour(disc, unlit, shake, shot, shotData);
            // Walkers face where they move (art faces left); the box and the blob stay as drawn.
            foreach (string id in new[] { "Enemy_Blingo", "Enemy_Bigshot", "Enemy_MiniBoss_Circus" })
            {
                var d = Load<EnemyDefinitionSO>(DataEnemies + "/" + id + ".asset");
                d.FlipWithMovement = true;
                EditorUtility.SetDirty(d);
            }

            // Room stream tables (console rooms) and the escape rush, by tier.
            var screwDef = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset");
            var bigshotDef = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");
            DefineTable("SpawnTable_F1_Room1", 4, new Vector2(1.6f, 2.6f), (blingoDef, 2f), (bigshotDef, 1f));
            DefineTable("SpawnTable_F1_Room2", 4, new Vector2(1.8f, 2.8f), (bigshotDef, 2f), (blingoDef, 1.5f));
            DefineTable("SpawnTable_F1_Room3", 5, new Vector2(1.6f, 2.6f), (blingoDef, 2f), (bigshotDef, 1.5f), (screwDef, 0.6f));
            DefineTable("SpawnTable_F1_Escape", 6, new Vector2(0.8f, 1.3f), (blingoDef, 3f), (bigshotDef, 1.3f), (ghostDef, 1.5f));
            // The chess room's haunting: a ghost now and then while you work the board.
            DefineTable("SpawnTable_F1_ChessGhosts", 2, new Vector2(6f, 9f), (ghostDef, 1f));
            var chessGhosts = Load<SpawnTableSO>(DataEnemies + "/SpawnTable_F1_ChessGhosts.asset");
            chessGhosts.InitialDelay = 4f;
            chessGhosts.TelegraphSeconds = 0.9f;
            EditorUtility.SetDirty(chessGhosts);
            var escape = Load<SpawnTableSO>(DataEnemies + "/SpawnTable_F1_Escape.asset");
            escape.InitialDelay = 0.2f;
            escape.TelegraphSeconds = 0.45f;
            EditorUtility.SetDirty(escape);

            // The first-generation roster is retired: remove its assets so nothing can pick them up.
            foreach (string old in new[] { "Enemy_Chaser", "Enemy_Shooter", "Enemy_Charger", "Enemy_Turret",
                                           "Enemy_MiniBoss_F1", "Enemy_MiniBoss_F1B", "Enemy_MiniBoss_Shatter", "Enemy_EndBoss_F1",
                                           "SpawnTable_Floor01", "SpawnTable_F2_Room1", "SpawnTable_F2_Room2", "SpawnTable_F2_Room3",
                                           "SpawnTable_F2_Escape", "Threat_chaser", "Threat_shooter", "Threat_charger", "Threat_turret",
                                           "Threat_miniboss_f1", "Threat_miniboss_shatter", "Threat_endboss_f1" })
            {
                AssetDatabase.DeleteAsset($"{DataEnemies}/{old}.asset");
                AssetDatabase.DeleteAsset($"{DataCompendium}/{old}.asset");
            }
        }

        private static List<Wave> CircusArenaWaves(int tier)
        {
            var blingo = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            var screw = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset");
            var bigshot = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");
            var ghost = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_GhostSpawn.asset");
            // Paced for about 45-60 s a room: three waves everywhere, each tier a bit heavier.
            switch (tier)
            {
                case 1:
                    return new List<Wave>
                    {
                        MakeWave(0.6f, (blingo, 2), (bigshot, 1), (ghost, 1)),
                        MakeWave(0.9f, (blingo, 2), (ghost, 2)),
                        MakeWave(1f, (bigshot, 2), (screw, 1), (blingo, 1))
                    };
                case 2:
                    return new List<Wave>
                    {
                        MakeWave(0.6f, (blingo, 2), (bigshot, 2), (screw, 1), (ghost, 2)),
                        MakeWave(0.9f, (blingo, 2), (bigshot, 1), (screw, 1)),
                        MakeWave(1f, (blingo, 2), (ghost, 3), (bigshot, 1))
                    };
                default:
                    return new List<Wave>
                    {
                        MakeWave(0.6f, (screw, 2), (bigshot, 2)),
                        MakeWave(1f, (blingo, 3), (bigshot, 1), (ghost, 3)),
                        MakeWave(1f, (blingo, 2), (screw, 1), (bigshot, 2), (ghost, 1))
                    };
            }
        }

        private static List<Wave> CircusChallengeWaves()
        {
            var blingo = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset");
            var screw = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset");
            var bigshot = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Bigshot.asset");
            return new List<Wave>
            {
                MakeWave(0.8f, (blingo, 5)),
                MakeWave(1.2f, (bigshot, 3), (screw, 2)),
                MakeWave(1.4f, (screw, 2), (bigshot, 3), (blingo, 4)),
                MakeWave(1.4f, (blingo, 4), (screw, 2), (bigshot, 2))
            };
        }

        private static void DefineVelour(Sprite disc, Material unlit, CameraShakeChannelSO shake, Projectile shot, ProjectileDataSO shotData)
        {
            const string art = PuzzleArt + "/Boss/";
            // Body and eye layers share the boss canvas pivot, so the eyes sit on the face at the body's origin.
            Sprite body = PuzzleSprite("Boss/Boss_Body", canvasPivot: true);
            var velour = GetOrCreate<VelourBehaviourSO>(DataEnemies, "Behaviour_Velour");
            velour.EyeLeftNormal = PuzzleSprite("Boss/Eye_Left_Normal", canvasPivot: true);
            velour.EyeLeftRed = PuzzleSprite("Boss/Eye_Left_Red", canvasPivot: true);
            velour.EyeRightRed = PuzzleSprite("Boss/Eye_Right_Red", canvasPivot: true);
            velour.GooSprite = PuzzleSprite("Boss/Goo");
            // Arms pivot on the palm; the reach is palm -> shoulder as painted (world units at scale 1).
            var leftPalm = new Vector2(0.51f, 0.1f);
            var rightPalm = new Vector2(0.2f, 0.1f);
            velour.LeftArmSprite = PuzzleSprite("Boss/Arm_Left", customPivot: leftPalm);
            velour.RightArmSprite = PuzzleSprite("Boss/Arm_Right", customPivot: rightPalm);
            RectInt la = ManifestBox("Boss/Arm_Left"), ra = ManifestBox("Boss/Arm_Right");
            velour.LeftArmReach = Vector2.Scale(new Vector2(0.80f, 0.94f) - leftPalm, new Vector2(la.width, la.height)) / CanvasPxPerUnit;
            velour.RightArmReach = Vector2.Scale(new Vector2(0.205f, 0.94f) - rightPalm, new Vector2(ra.width, ra.height)) / CanvasPxPerUnit;
            // Her own claws, cut from the arm paintings (the wrist fades out), float free: no arm to stretch.
            velour.LeftHandSprite = PuzzleSprite("Boss/Hand_Left");
            velour.RightHandSprite = PuzzleSprite("Boss/Hand_Right");
            velour.HandHeight = 2.8f;
            velour.ArmMinScale = 0.45f;
            velour.ArmMaxScale = 1.3f; // long enough to reach the far end of her room
            velour.FarMargin = 1.4f;  // lands clear of the cage over the south door
            velour.MarkerSprite = disc;
            velour.SquareSprite = GetWhiteSprite();
            velour.MarkerMaterial = unlit;
            velour.CameraShake = shake;
            EditorUtility.SetDirty(velour);

            Define("Enemy_EndBoss_Velour", "endboss_velour", art + "Boss_Body.png", Color.white, 0.6f, 4.5f,
                   hp: 1400f, speed: 0f, accel: 0f, resist: 1f, contact: 0f, knock: 0f, velour, shot, shotData);
            var d = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_EndBoss_Velour.asset");
            d.Sprite = body;
            d.CanBeElite = false;
            d.FlipWithMovement = false;
            EditorUtility.SetDirty(d);
        }
    }
}
