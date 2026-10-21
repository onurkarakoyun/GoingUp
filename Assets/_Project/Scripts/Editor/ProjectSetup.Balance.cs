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
            player.MaxHealth = 140f;
            player.InvulnerabilitySeconds = 1.2f;
            player.MoveSpeed = 6.3f;
            player.AttackRate = 3.3f;
            player.DamageMultiplier = 1.3f;
            EditorUtility.SetDirty(player);

            // ---------------------------------------------------------- enemies
            Enemy("Enemy_Chaser", hp: 25f, speed: 2.9f, contact: 8f);
            Enemy("Enemy_Shooter", hp: 28f, speed: 2.2f, contact: 8f);
            Enemy("Enemy_Charger", hp: 40f, speed: 2.5f, contact: 14f);
            Enemy("Enemy_Turret", hp: 45f, speed: 0f, contact: 8f);
            Enemy("Enemy_MiniBoss_F1", hp: 450f, speed: 2.1f, contact: 15f);
            Enemy("Enemy_MiniBoss_F1B", hp: 400f, speed: 2.5f, contact: 15f);
            Enemy("Enemy_MiniBoss_Shatter", hp: 380f, speed: 0.5f, contact: 14f);
            Enemy("Enemy_EndBoss_F1", hp: 1050f, speed: 2f, contact: 18f);

            var shot = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            shot.Damage = 8f;
            shot.Speed = 5.5f;
            EditorUtility.SetDirty(shot);

            var shatter = Load<ShatterBossBehaviourSO>(DataEnemies + "/Behaviour_ShatterBoss.asset");
            shatter.CubeDamage = 9f;
            shatter.CubeTravelSeconds = 1.4f;
            shatter.RestSeconds = 2.8f;
            EditorUtility.SetDirty(shatter);

            // ---------------------------------------------------------- spawning
            Table("SpawnTable_F1_Room1", 3, new Vector2(2.4f, 3.4f));
            Table("SpawnTable_F1_Room2", 3, new Vector2(2.6f, 3.6f));
            Table("SpawnTable_F1_Room3", 3, new Vector2(2.6f, 3.6f));
            Table("SpawnTable_Floor01", 4, new Vector2(2f, 3.2f));
            Table("SpawnTable_F1_Escape", 4, new Vector2(1.4f, 2.2f));

            EliteSettingsSO elites = Elites;
            elites.BaseChance = 0.03f;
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
