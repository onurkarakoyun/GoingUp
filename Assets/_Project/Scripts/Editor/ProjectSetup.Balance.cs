using Elevator.Combat;
using Elevator.Enemies;
using Elevator.Player;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// One place for the difficulty numbers. Runs after every asset is defined and overrides
    /// the values set where each asset is created, so tuning only ever happens here.
    /// </summary>
    public static partial class ProjectSetup
    {
        private static void ApplyBalance()
        {
            // Tuned for a run of about 15-20 minutes, then eased ~15% (Dec 2026 playtest: too hard):
            // more health and mercy frames, softer enemies, fewer at once, fewer elites.
            // ---------------------------------------------------------- player
            var player = Load<PlayerStatsSO>(DataPlayer + "/PlayerStats.asset");
            player.MaxHealth = 115f;               // was 100
            player.InvulnerabilitySeconds = 0.95f; // was 0.85
            player.MoveSpeed = 6.3f;
            player.AttackRate = 3.3f;
            player.DamageMultiplier = 1.15f;       // was 1.1
            EditorUtility.SetDirty(player);

            // ---------------------------------------------------------- enemies
            Enemy("Enemy_Blingo", hp: 50f, speed: 2.7f, contact: 14f);          // was 58 / 2.8 / 16
            Enemy("Enemy_Screwball", hp: 76f, speed: 0f, contact: 10f);         // was 88 / 12
            Enemy("Enemy_GhostSpawn", hp: 24f, speed: 3f, contact: 8f);         // was 28 / 3.1 / 10
            Enemy("Enemy_Bigshot", hp: 47f, speed: 2.1f, contact: 8f);          // was 54 / 10
            Enemy("Enemy_MiniBoss_Circus", hp: 1200f, speed: 2.6f, contact: 18f); // was 630 / 2.5 / 16: died too fast
            Enemy("Enemy_EndBoss_Velour", hp: 2800f, speed: 0f, contact: 0f);   // was 1650: died too fast

            var blingo = Load<ChargerBehaviourSO>(DataEnemies + "/Behaviour_Blingo.asset");
            if (blingo != null)
            {
                blingo.TelegraphSeconds = 0.55f; // was 0.65
                EditorUtility.SetDirty(blingo);
            }
            var lobber = Load<LobberBehaviourSO>(DataEnemies + "/Behaviour_Lobber.asset");
            if (lobber != null)
            {
                lobber.ImpactDamage = 15f; // was 12
                lobber.HorseDamage = 19f;  // was 16
                EditorUtility.SetDirty(lobber);
            }
            var velour = Load<VelourBehaviourSO>(DataEnemies + "/Behaviour_Velour.asset");
            if (velour != null)
            {
                velour.RecoverSeconds = 0.85f;        // was 1.1
                velour.EnragedRecoverSeconds = 0.5f;  // was 0.75
                velour.EnrageHealthFraction = 0.6f;   // was 0.5: the angry half comes sooner
                velour.WallStunSeconds = 1f;
                velour.WallSlamDamage = 18f;          // was 14
                velour.LandDamage = 16f;              // was 14
                velour.DragTelegraph = 0.85f;         // was 0.95
                velour.EnragedDragTelegraph = 0.6f;   // was 0.7
                velour.ClapDamage = 18f;              // was 16
                velour.ClapTelegraph = 0.75f;         // was 0.85
                velour.EnragedClapTelegraph = 0.55f;  // was 0.6
                velour.EnragedClaps = 3;              // was 2
                // The goo: more of it, and the puddles burn for as long as they lie there.
                velour.GooShots = 2;                  // was 1
                velour.EnragedGooShots = 4;           // was 3
                velour.GooDamage = 14f;               // was 12
                velour.PuddleSeconds = 7f;            // was 5
                velour.PuddleRadius = 1.3f;           // was 1.15
                velour.PuddleBurnDamage = 5f;
                velour.PuddleBurnTick = 0.5f;
                EditorUtility.SetDirty(velour);
            }

            var shot = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            shot.Damage = 8f;   // was 10
            shot.Speed = 5.8f;  // was 6.2
            EditorUtility.SetDirty(shot);


            // ---------------------------------------------------------- spawning
            Table("SpawnTable_F1_Room1", 4, new Vector2(1.9f, 2.8f)); // was 5, 1.7-2.6
            Table("SpawnTable_F1_Room2", 4, new Vector2(2f, 2.9f));   // was 5, 1.8-2.7
            Table("SpawnTable_F1_Room3", 4, new Vector2(2f, 2.8f));   // was 5, 1.8-2.6
            // The way back after the boss: more, faster, and ghosts join in (see Circus).
            Table("SpawnTable_F1_Escape", 6, new Vector2(0.8f, 1.3f)); // was 7, 0.7-1.1
            Table("SpawnTable_F1_ChessGhosts", 3, new Vector2(5f, 7.5f));

            EliteSettingsSO elites = Elites;
            elites.BaseChance = 0.07f;     // was 0.1
            elites.ChancePerFloor = 0.04f; // was 0.05
            elites.HealthMultiplier = 1.8f;
            EditorUtility.SetDirty(elites);
        }

        private static void Enemy(string asset, float hp, float speed, float contact)
        {
            var d = Load<EnemyDefinitionSO>($"{DataEnemies}/{asset}.asset");
            if (d == null) return;
            d.MaxHealth = hp;
            d.MoveSpeed = speed;
            d.ContactDamage = contact;
            EditorUtility.SetDirty(d);
        }

        private static void Table(string asset, int maxAlive, Vector2 interval)
        {
            var t = Load<SpawnTableSO>($"{DataEnemies}/{asset}.asset");
            if (t == null) return;
            t.MaxAlive = maxAlive;
            t.IntervalRange = interval;
            EditorUtility.SetDirty(t);
        }
    }
}
