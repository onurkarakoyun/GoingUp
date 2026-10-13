using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Combat;
using ElevatorGame.Core;
using UnityEngine;

namespace ElevatorGame.MiniGame
{
    /// <summary>
    /// Continuously spawns enemies while the in-world mini-game is active.
    /// Halts immediately once the mini-game is solved.
    /// </summary>
    public class ContinuousSpawner : MonoBehaviour
    {
        [Header("Mini-Game Reference")]
        [SerializeField] private WorldMiniGameBase miniGame;

        [Header("Spawn Configuration")]
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private float spawnInterval = 4.0f;
        [SerializeField] private int maxConcurrentSpawned = 5;
        [SerializeField] private Transform[] spawnPoints;

        [Header("Spawn Boundaries")]
        [SerializeField] private Vector2 spawnAreaMin = new Vector2(-6f, -3.5f);
        [SerializeField] private Vector2 spawnAreaMax = new Vector2(6f, 3.5f);

        private readonly List<GameObject> _activeSpawnedEnemies = new List<GameObject>();
        private Coroutine _spawnRoutine;
        private bool _isSpawning;

        private void Awake()
        {
            if (miniGame == null) miniGame = GetComponentInParent<WorldMiniGameBase>();
            if (miniGame == null) miniGame = FindFirstObjectByType<WorldMiniGameBase>();
        }

        private void OnEnable()
        {
            if (miniGame != null)
            {
                miniGame.OnMiniGameCompleted += OnMiniGameSolved;
            }
        }

        private void OnDisable()
        {
            if (miniGame != null)
            {
                miniGame.OnMiniGameCompleted -= OnMiniGameSolved;
            }
        }

        private void Start()
        {
            if (miniGame != null && !miniGame.IsCompleted)
            {
                StartSpawning();
            }
        }

        public void StartSpawning()
        {
            if (_isSpawning) return;
            _isSpawning = true;
            _spawnRoutine = StartCoroutine(SpawnLoop());
        }

        public void StopSpawning()
        {
            _isSpawning = false;
            if (_spawnRoutine != null)
            {
                StopCoroutine(_spawnRoutine);
                _spawnRoutine = null;
            }
        }

        private void OnMiniGameSolved()
        {
            StopSpawning();
            Debug.Log("[ContinuousSpawner] Mini-game solved! Spawning stopped.");
        }

        private IEnumerator SpawnLoop()
        {
            // Initial breathing room delay
            yield return new WaitForSeconds(2.0f);

            while (_isSpawning && (miniGame == null || !miniGame.IsCompleted))
            {
                CleanDeadEnemies();

                if (_activeSpawnedEnemies.Count < maxConcurrentSpawned)
                {
                    SpawnSingleEnemy();
                }

                yield return new WaitForSeconds(spawnInterval);
            }
        }

        private void CleanDeadEnemies()
        {
            _activeSpawnedEnemies.RemoveAll(e => e == null);
        }

        private void SpawnSingleEnemy()
        {
            Vector3 spawnPos = GetRandomSpawnPosition();

            GameObject enemyObj;
            if (enemyPrefab != null)
            {
                enemyObj = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                // Procedural Chaser Enemy fallback
                enemyObj = new GameObject("Spawned_Chaser");
                enemyObj.transform.position = spawnPos;

                var sr = enemyObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;
                sr.color = new Color(0.9f, 0.25f, 0.25f, 1f);

                var rb = enemyObj.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.freezeRotation = true;

                var col = enemyObj.AddComponent<CircleCollider2D>();
                col.radius = 0.4f;

                var ec = enemyObj.AddComponent<EnemyController2D>();
            }

            // Juice: spawn pop animation
            enemyObj.transform.localScale = Vector3.zero;
            enemyObj.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);

            _activeSpawnedEnemies.Add(enemyObj);
        }

        private Vector3 GetRandomSpawnPosition()
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                return spawnPoints[Random.Range(0, spawnPoints.Length)].position;
            }

            float x = Random.Range(spawnAreaMin.x, spawnAreaMax.x);
            float y = Random.Range(spawnAreaMin.y, spawnAreaMax.y);
            return new Vector3(x, y, 0f);
        }
    }
}
