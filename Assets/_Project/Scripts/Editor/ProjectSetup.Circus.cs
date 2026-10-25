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
            EditorUtility.SetDirty(bigshot);
            Define("Enemy_Bigshot", "bigshot", baseSprite, Color.white, 1.4f, 0.36f,
                   hp: 35f, speed: 2f, accel: 16f, resist: 0f, contact: 8f, knock: 5f, bigshot, null, null);
        }
    }
}
