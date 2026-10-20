using System.Collections;
using Elevator.Core.Targeting;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Practice targets: keeps one enemy of the given definition on every point and brings it
    /// back a moment after it dies.
    /// </summary>
    public sealed class DummyRespawner : MonoBehaviour
    {
        [SerializeField] private EnemyBase enemyPrefab;
        [SerializeField] private EnemyDefinitionSO definition;
        [SerializeField] private TargetRegistrySO targets;
        [SerializeField] private Transform[] points = new Transform[0];
        [SerializeField, Min(0f)] private float respawnDelay = 1.5f;

        private void Start()
        {
            for (int i = 0; i < points.Length; i++) Spawn(i);
        }

        private void Spawn(int index)
        {
            if (enemyPrefab == null || definition == null || points[index] == null) return;
            EnemyBase enemy = Instantiate(enemyPrefab, points[index].position, Quaternion.identity, transform);
            enemy.Initialize(definition, targets);
            enemy.Died += _ => StartCoroutine(RespawnLater(index));
        }

        private IEnumerator RespawnLater(int index)
        {
            yield return new WaitForSeconds(respawnDelay);
            Spawn(index);
        }
    }
}
