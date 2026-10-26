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

            var shot = Load<ProjectileDataSO>(DataCombat + "/EnemyShotData.asset");
            shot.Damage = 8f;
            shot.Speed = 5.5f;
            EditorUtility.SetDirty(shot);


            // ---------------------------------------------------------- spawning
            Table("SpawnTable_F1_Room1", 3, new Vector2(2.4f, 3.4f));
            Table("SpawnTable_F1_Room2", 3, new Vector2(2.6f, 3.6f));
            Table("SpawnTable_F1_Room3", 3, new Vector2(2.6f, 3.6f));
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
