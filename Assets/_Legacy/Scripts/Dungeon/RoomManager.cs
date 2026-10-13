using System;
using System.Collections.Generic;
using DG.Tweening;
using ElevatorGame.Combat;
using ElevatorGame.Core;
using UnityEngine;

namespace ElevatorGame.Dungeon
{
    /// <summary>
    /// Manages the Isaac-style dungeon room: handles 4-wall bounds, obstacles,
    /// enemy waves from spawn points, and unlocks/opens doors upon clearance.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        [Header("Room Setup")]
        [SerializeField] private List<EnemySpawnPoint> spawnPoints = new List<EnemySpawnPoint>();
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private List<GameObject> doorGates = new List<GameObject>();
        [SerializeField] private Transform playerSpawnPoint;

        [Header("Room State")]
        [SerializeField] private bool autoStartOnEnable = false;

        public event Action OnRoomClearedEvent;

        private readonly List<EnemyController2D> _activeEnemies = new List<EnemyController2D>();
        private bool _isRoomCleared;
        private bool _isRoomActive;

        public bool IsRoomCleared => _isRoomCleared;
        public bool IsRoomActive => _isRoomActive;
        public Transform PlayerSpawnPoint => playerSpawnPoint != null ? playerSpawnPoint : transform;

        private void Awake()
        {
            if (spawnPoints.Count == 0)
            {
                spawnPoints.AddRange(GetComponentsInChildren<EnemySpawnPoint>());
            }
        }

        private void OnEnable()
        {
            if (autoStartOnEnable)
            {
                StartRoom();
            }
        }

        /// <summary>
        /// Locks doors and spawns enemies.
        /// </summary>
        public void StartRoom()
        {
            _isRoomActive = true;
            _isRoomCleared = false;
            _activeEnemies.Clear();

            // Lock doors
            SetDoorsLocked(true);

            // Spawn enemies
            foreach (var sp in spawnPoints)
            {
                if (sp != null)
                {
                    var enemy = sp.SpawnEnemy(enemyPrefab);
                    if (enemy != null)
                    {
                        _activeEnemies.Add(enemy);
                        enemy.OnEnemyDied += OnEnemyDefeated;
                    }
                }
            }

            if (_activeEnemies.Count == 0)
            {
                ClearRoom();
            }
        }

        private void OnEnemyDefeated(EnemyController2D enemy)
        {
            if (_activeEnemies.Contains(enemy))
            {
                _activeEnemies.Remove(enemy);
            }

            if (_activeEnemies.Count == 0 && !_isRoomCleared)
            {
                ClearRoom();
            }
        }

        private void ClearRoom()
        {
            _isRoomCleared = true;
            _isRoomActive = false;

            // Open doors with juice
            SetDoorsLocked(false);

            // Screen Shake for room victory
            CombatJuice.ScreenShake(0.2f, 0.2f);

            OnRoomClearedEvent?.Invoke();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRoomCleared();
            }
        }

        private void SetDoorsLocked(bool locked)
        {
            foreach (var gate in doorGates)
            {
                if (gate == null) continue;

                var col = gate.GetComponent<Collider2D>();
                if (col != null) col.enabled = locked;

                var sr = gate.GetComponent<SpriteRenderer>();
                DOTween.Kill(gate.transform);

                if (locked)
                {
                    // Locked gate: fully visible, punch closed
                    if (sr != null) sr.DOFade(1f, 0.2f);
                    gate.transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0), 0.2f);
                }
                else
                {
                    // Unlocked gate: slides open or fades out with celebratory bounce
                    if (sr != null)
                    {
                        sr.DOFade(0.25f, 0.35f);
                    }
                    gate.transform.DOScale(new Vector3(0.1f, 1f, 1f), 0.3f).SetEase(Ease.InBack);
                }
            }
        }

        public void ResetRoom()
        {
            foreach (var enemy in _activeEnemies)
            {
                if (enemy != null)
                {
                    Destroy(enemy.gameObject);
                }
            }
            _activeEnemies.Clear();
            _isRoomCleared = false;
            _isRoomActive = false;

            foreach (var gate in doorGates)
            {
                if (gate != null)
                {
                    gate.transform.localScale = Vector3.one;
                    var col = gate.GetComponent<Collider2D>();
                    if (col != null) col.enabled = true;
                    var sr = gate.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.color = Color.white;
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var gate in doorGates)
            {
                if (gate != null) DOTween.Kill(gate.transform);
            }
        }
    }
}
