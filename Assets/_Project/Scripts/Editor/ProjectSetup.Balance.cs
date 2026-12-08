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
            // ---------------------------------------------------------- player
            var player = Load<PlayerStatsSO>(DataPlayer + "/PlayerStats.asset");
            player.MaxHealth = 120f;               // was 140
            player.InvulnerabilitySeconds = 1.0f;  // was 1.2
            player.MoveSpeed = 6.3f;
            player.AttackRate = 3.3f;
            player.DamageMultiplier = 1.2f;        // was 1.3
            EditorUtility.SetDirty(player);

            // ---------------------------------------------------------- enemies

            // Floor 1. The dash got shorter with a longer cooldown (harder to dodge on reflex), and
            // every rush now shows a danger line: the heaviest hits come down a little and the fastest
            // wind-ups get a beat longer to read.
            Enemy("Enemy_Blingo", hp: 46f, speed: 2.6f, contact: 14f);         // was 18 contact
            Enemy("Enemy_Screwball", hp: 70f, speed: 0f, contact: 10f);        // was 70 hp
            Enemy("Enemy_GhostSpawn", hp: 22f, speed: 2.9f, contact: 8f);
            Enemy("Enemy_Bigshot", hp: 42f, speed: 2f, contact: 8f);
            Enemy("Enemy_MiniBoss_Circus", hp: 560f, speed: 2.4f, contact: 16f); // was 18 contact
            Enemy("Enemy_EndBoss_Velour", hp: 1400f, speed: 0f, contact: 0f);   // was 1400: first boss of the run

            var blingo = Load<ChargerBehaviourSO>(DataEnemies + "/Behaviour_Blingo.asset");
            if (blingo != null)
            {
                blingo.TelegraphSeconds = 0.65f; // was 0.55
                EditorUtility.SetDirty(blingo);
            }
            var lobber = Load<LobberBehaviourSO>(DataEnemies + "/Behaviour_Lobber.asset");
            if (lobber != null)
            {
                lobber.ImpactDamage = 12f; // was 15
                lobber.HorseDamage = 16f;  // was 18
                EditorUtility.SetDirty(lobber);
            }
            var velour = Load<VelourBehaviourSO>(DataEnemies + "/Behaviour_Velour.asset");
            if (velour != null)
            {
                velour.WallStunSeconds = 1f;          // was 1.3: the goo that follows could chain too long
                velour.WallSlamDamage = 14f;          // was 16
                velour.EnragedRecoverSeconds = 0.75f; // was 0.6
                EditorUtility.SetDirty(velour);
            }

            var shot = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            shot.Damage = 8f;
            shot.Speed = 5.5f;
            EditorUtility.SetDirty(shot);


            // ---------------------------------------------------------- spawning
            Table("SpawnTable_F1_Room1", 4, new Vector2(2.0f, 3.0f));
            Table("SpawnTable_F1_Room2", 4, new Vector2(2.2f, 3.2f));
            Table("SpawnTable_F1_Room3", 4, new Vector2(2.2f, 3.0f));
            // The way back after the boss: more, faster, and ghosts join in (see Circus).
            Table("SpawnTable_F1_Escape", 6, new Vector2(0.8f, 1.3f));
            Table("SpawnTable_F1_ChessGhosts", 2, new Vector2(6f, 9f));

            EliteSettingsSO elites = Elites;
            elites.BaseChance = 0.06f;
            elites.ChancePerFloor = 0.04f;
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
