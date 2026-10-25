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
    /// jack-in-the-box) and Dep. Bigshot (popgun lobber). Art: Art/AI/Enemy_&lt;id&gt;_0.png cut from the drawings.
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

        // GLSL-style smoothstep (Mathf.SmoothStep interpolates between its first two arguments instead).
        private static float Edge(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        private static void CreateCircusEnemies()
        {
            var shake = Load<CameraShakeChannelSO>(DataEvents + "/CameraShake.asset");
            const string baseSprite = "Assets/Sprites/enemy_chaser.png";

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
            Vector2 bSize = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Blingo.asset").Sprite.bounds.size;
            blingo.BalloonSprite = LoadAiSprite("Blingo_Balloon", bSize.y * 0.3f, new Vector2(0.5f, 0f));
            blingo.BalloonOffset = new Vector2(bSize.x * 0.33f, bSize.y * 0.2f); // top of the tail stick
            blingo.BalloonRestScale = 0.45f;
            blingo.BalloonFullScale = 1.25f;
            EditorUtility.SetDirty(blingo);

            // Screwball: stays put, punches a spring glove out and holds the player.
            var screw = GetOrCreate<GrabberBehaviourSO>(DataEnemies, "Behaviour_Grabber");
            Define("Enemy_Screwball", "screwball", baseSprite, Color.white, 1.6f, 0.5f,
                   hp: 70f, speed: 0f, accel: 0f, resist: 1f, contact: 10f, knock: 8f, screw, null, null);
            Vector2 sSize = Load<EnemyDefinitionSO>(DataEnemies + "/Enemy_Screwball.asset").Sprite.bounds.size * 1.6f;
            screw.GloveSprite = LoadAiSprite("Screwball_Glove", 1f, new Vector2(0.5f, 0.5f));
            screw.GloveHeight = sSize.y * 0.34f;
            screw.LeftRest = new Vector2(-sSize.x * 0.62f, sSize.y * 0.02f);
            screw.RightRest = new Vector2(sSize.x * 0.62f, -sSize.y * 0.18f);
            screw.SpringMaterial = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);
            screw.ReachRange = 3.4f;
            EditorUtility.SetDirty(screw);

            // Dep. Bigshot: popgun at the sky, corks land on a floor marker.
            var bigshot = GetOrCreate<LobberBehaviourSO>(DataEnemies, "Behaviour_Lobber");
            bigshot.CorkSprite = LoadSprite("Assets/Sprites/tear_projectile.png");
            bigshot.ImpactShake = shake;
            Sprite disc = GetSoftDiscSprite();
            Material unlit = GetUnlitMaterial("Mat_Backdrop", GetWhiteSprite().texture);
            bigshot.MarkerSprite = disc;
            bigshot.MarkerMaterial = unlit;
            bigshot.MarkerColor = new Color(1f, 0.2f, 0.1f, 0.6f);
            EditorUtility.SetDirty(bigshot);
            Define("Enemy_Bigshot", "bigshot", baseSprite, Color.white, 1.4f, 0.36f,
                   hp: 35f, speed: 2f, accel: 16f, resist: 0f, contact: 8f, knock: 5f, bigshot, null, null);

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

            // End boss: Amorphioso (slam, goo dive, show-off).
            var amor = GetOrCreate<AmorphiosoBehaviourSO>(DataEnemies, "Behaviour_Amorphioso");
            amor.CameraShake = shake;
            amor.MarkerSprite = disc;
            amor.MarkerMaterial = unlit;
            amor.SlamMarkerColor = new Color(1f, 0.2f, 0.1f, 0.6f);
            amor.PuddleColor = new Color(1f, 0.97f, 0.82f, 1f);
            EditorUtility.SetDirty(amor);
            Define("Enemy_EndBoss_Circus", "endboss_circus", baseSprite, Color.white, 3.6f, 0.45f,
                   hp: 1500f, speed: 1.8f, accel: 16f, resist: 1f, contact: 22f, knock: 14f, amor, shot, shotData);
        }
    }
}
