using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Core.Targeting;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Streams enemies while active (e.g. while the player works a mini-game console).
    /// Started/stopped by code or by channels; never references the mini-game system.
    /// </summary>
    public sealed class ContinuousSpawner : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private SpawnTableSO table;
        [SerializeField] private EnemyBase enemyPrefab;
        [SerializeField] private TargetRegistrySO targets;

        [Header("Placement")]
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Min(0f)] private float minDistanceFromTarget = 3f;
        [SerializeField] private Sprite telegraphSprite;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.2f, 0.2f, 0.8f);

        [Header("Control")]
        [SerializeField] private bool autoStart;
        [SerializeField] private VoidEventChannelSO startChannel;
        [SerializeField] private VoidEventChannelSO stopChannel;
        [Tooltip("Kill everything this spawner made when it stops.")]
        [SerializeField] private bool killAliveOnStop;

        private readonly List<EnemyBase> _alive = new List<EnemyBase>();
        private Coroutine _loop;
        private int _pendingSpawns;

        public bool IsSpawning => _loop != null;
        public int AliveCount => _alive.Count;
        public event Action<int> AliveCountChanged;

        private void OnEnable()
        {
            if (startChannel != null) startChannel.Raised += StartSpawning;
            if (stopChannel != null) stopChannel.Raised += OnStopRequested;
        }

        private void OnDisable()
        {
            if (startChannel != null) startChannel.Raised -= StartSpawning;
            if (stopChannel != null) stopChannel.Raised -= OnStopRequested;
            StopSpawning(false);
        }

        private void Start()
        {
            if (autoStart) StartSpawning();
        }

        public void StartSpawning()
        {
            if (_loop != null || table == null || enemyPrefab == null) return;
            _loop = StartCoroutine(SpawnLoop());
        }

        public void StopSpawning(bool killAlive)
        {
            if (_loop != null)
            {
                StopCoroutine(_loop);
                _loop = null;
            }
            if (!killAlive) return;

            foreach (EnemyBase enemy in _alive.ToArray())
            {
                if (enemy != null) enemy.Health.TakeDamage(new Combat.DamageInfo(
                    float.MaxValue, Vector2.zero, 0f, enemy.transform.position, Combat.Faction.Neutral, gameObject));
            }
        }

        private void OnStopRequested() => StopSpawning(killAliveOnStop);

        private IEnumerator SpawnLoop()
        {
            if (table.InitialDelay > 0f) yield return new WaitForSeconds(table.InitialDelay);

            while (true)
            {
                if (_alive.Count + _pendingSpawns < table.MaxAlive && TryPickPoint(out Vector2 point))
                {
                    EnemyDefinitionSO def = table.PickRandom();
                    if (def != null) StartCoroutine(SpawnWithTelegraph(def, point));
                }
                yield return new WaitForSeconds(UnityEngine.Random.Range(table.IntervalRange.x, table.IntervalRange.y));
            }
        }

        private IEnumerator SpawnWithTelegraph(EnemyDefinitionSO def, Vector2 point)
        {
            _pendingSpawns++;
            GameObject marker = CreateMarker(point);
            yield return new WaitForSeconds(table.TelegraphSeconds);
            if (marker != null) Destroy(marker);
            _pendingSpawns--;

            if (_loop == null) yield break; // stopped during telegraph
            Spawn(def, point);
        }

        public EnemyBase Spawn(EnemyDefinitionSO def, Vector2 position)
        {
            EnemyBase enemy = Instantiate(enemyPrefab, position, Quaternion.identity, transform);
            enemy.Initialize(def, targets);
            enemy.Died += OnEnemyDied;
            _alive.Add(enemy);
            AliveCountChanged?.Invoke(_alive.Count);

            Transform t = enemy.transform;
            Vector3 finalScale = t.localScale;
            t.localScale = Vector3.zero;
            t.DOScale(finalScale, 0.25f).SetEase(Ease.OutBack).SetLink(enemy.gameObject);
            return enemy;
        }

        private void OnEnemyDied(EnemyBase enemy)
        {
            enemy.Died -= OnEnemyDied;
            _alive.Remove(enemy);
            AliveCountChanged?.Invoke(_alive.Count);
        }

        private bool TryPickPoint(out Vector2 point)
        {
            point = default;
            if (spawnPoints == null || spawnPoints.Length == 0) return false;

            Transform target = targets != null ? targets.Current : null;
            int start = UnityEngine.Random.Range(0, spawnPoints.Length);
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform candidate = spawnPoints[(start + i) % spawnPoints.Length];
                if (candidate == null) continue;
                if (target != null && Vector2.Distance(candidate.position, target.position) < minDistanceFromTarget) continue;
                point = candidate.position;
                return true;
            }
            return false;
        }

        private GameObject CreateMarker(Vector2 point)
        {
            var marker = new GameObject("SpawnMarker");
            marker.transform.SetParent(transform, false);
            marker.transform.position = point;
            var sr = marker.AddComponent<SpriteRenderer>();
            sr.sprite = telegraphSprite;
            sr.color = telegraphColor;
            sr.sortingOrder = 1;
            marker.transform.localScale = Vector3.one * 0.4f;
            marker.transform.DOScale(1f, table.TelegraphSeconds * 0.5f).SetLoops(2, LoopType.Yoyo).SetLink(marker);
            return marker;
        }

        private void OnDrawGizmosSelected()
        {
            if (spawnPoints == null) return;
            Gizmos.color = Color.red;
            foreach (Transform p in spawnPoints) if (p != null) Gizmos.DrawWireSphere(p.position, 0.4f);
        }
    }
}
