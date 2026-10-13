using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Enemies
{
    [Serializable]
    public struct SpawnEntry
    {
        public EnemyDefinitionSO Enemy;
        [Min(0f)] public float Weight;
    }

    /// <summary>What a ContinuousSpawner streams, and how fast.</summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Spawn Table", fileName = "SpawnTable_")]
    public sealed class SpawnTableSO : ScriptableObject
    {
        public List<SpawnEntry> Entries = new List<SpawnEntry>();

        [Header("Pacing")]
        [Min(1)] public int MaxAlive = 6;
        [Min(0f)] public float InitialDelay = 1f;
        [Tooltip("Random seconds between spawns (x = min, y = max).")]
        public Vector2 IntervalRange = new Vector2(1.5f, 3f);
        [Tooltip("Spawn marker time before the enemy appears.")]
        [Min(0f)] public float TelegraphSeconds = 0.7f;

        public EnemyDefinitionSO PickRandom()
        {
            float total = 0f;
            foreach (SpawnEntry e in Entries) if (e.Enemy != null) total += e.Weight;
            if (total <= 0f) return null;

            float roll = UnityEngine.Random.value * total;
            foreach (SpawnEntry e in Entries)
            {
                if (e.Enemy == null) continue;
                roll -= e.Weight;
                if (roll <= 0f) return e.Enemy;
            }
            return Entries[Entries.Count - 1].Enemy;
        }
    }
}
