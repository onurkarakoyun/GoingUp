using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Targeting;
using UnityEngine;

namespace Elevator.Enemies
{
    [Serializable]
    public struct WaveEntry
    {
        public EnemyDefinitionSO Enemy;
        [Min(1)] public int Count;
    }

    [Serializable]
    public sealed class Wave
    {
        public List<WaveEntry> Entries = new List<WaveEntry>();
        [Tooltip("Pause before this wave's spawn markers appear.")]
        [Min(0f)] public float Delay = 0.6f;
    }

    /// <summary>
    /// Fixed waves of enemies (arena rooms: 1 wave, challenge rooms: several). The next wave
    /// starts when the current one is dead; Completed fires after the last wave.
    /// </summary>
    public sealed class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private List<Wave> waves = new List<Wave>();
        [SerializeField] private EnemyBase enemyPrefab;
        [SerializeField] private TargetRegistrySO targets;
        [SerializeField] private Transform[] spawnPoints = new Transform[0];
        [SerializeField, Min(0f)] private float minDistanceFromTarget = 3f;
        [SerializeField, Min(0f)] private float telegraphSeconds = 0.7f;
        [SerializeField] private Sprite telegraphSprite;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.2f, 0.2f, 0.8f);

        private readonly List<EnemyBase> _alive = new List<EnemyBase>();
        private Coroutine _run;
        private int _pending;

        public int WaveCount => waves.Count;
        public int CurrentWave { get; private set; } = -1;
        public bool IsRunning => _run != null;

        public event Action<int> WaveStarted;
        public event Action Completed;

        public void Begin()
        {
            if (_run != null || waves.Count == 0 || enemyPrefab == null) return;
            _run = StartCoroutine(Run());
        }

        /// <summary>Stops and removes everything this spawner made (e.g. on reset).</summary>
        public void Abort()
        {
            if (_run != null) StopCoroutine(_run);
            _run = null;
            foreach (EnemyBase e in _alive.ToArray()) if (e != null) Destroy(e.gameObject);
            _alive.Clear();
        }

        private IEnumerator Run()
        {
            for (int w = 0; w < waves.Count; w++)
            {
                CurrentWave = w;
                Wave wave = waves[w];
                if (wave.Delay > 0f) yield return new WaitForSeconds(wave.Delay);
                WaveStarted?.Invoke(w);

                int pointIndex = UnityEngine.Random.Range(0, Mathf.Max(1, spawnPoints.Length));
                foreach (WaveEntry entry in wave.Entries)
                {
                    if (entry.Enemy == null) continue;
                    for (int i = 0; i < entry.Count; i++)
                    {
                        Vector2 point = PickPoint(ref pointIndex);
                        StartCoroutine(SpawnWithTelegraph(entry.Enemy, point));
                        yield return new WaitForSeconds(0.12f);
                    }
                }

                while (_pending > 0 || _alive.Count > 0) yield return null;
            }

            _run = null;
            Completed?.Invoke();
        }

        private Vector2 PickPoint(ref int index)
        {
            if (spawnPoints.Length == 0) return transform.position;
            Transform target = targets != null ? targets.Current : null;
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform p = spawnPoints[(index + i) % spawnPoints.Length];
                if (p == null) continue;
                if (target != null && Vector2.Distance(p.position, target.position) < minDistanceFromTarget) continue;
                index = (index + i + 1) % spawnPoints.Length;
                return (Vector2)p.position + UnityEngine.Random.insideUnitCircle * 0.4f;
            }
            index = (index + 1) % spawnPoints.Length;
            return spawnPoints[index].position;
        }

        private IEnumerator SpawnWithTelegraph(EnemyDefinitionSO def, Vector2 point)
        {
            _pending++;
            var marker = new GameObject("SpawnMarker");
            marker.transform.SetParent(transform, false);
            marker.transform.position = point;
            var sr = marker.AddComponent<SpriteRenderer>();
            sr.sprite = telegraphSprite;
            sr.color = telegraphColor;
            sr.sortingOrder = 1;
            marker.transform.localScale = Vector3.one * 0.4f;
            marker.transform.DOScale(1f, telegraphSeconds * 0.5f).SetLoops(2, LoopType.Yoyo).SetLink(marker);

            yield return new WaitForSeconds(telegraphSeconds);
            Destroy(marker);
            _pending--;
            if (_run == null) yield break;

            EnemyBase enemy = Instantiate(enemyPrefab, point, Quaternion.identity, transform);
            enemy.Initialize(def, targets);
            enemy.Died += OnDied;
            _alive.Add(enemy);
            Transform t = enemy.transform;
            Vector3 scale = t.localScale;
            t.localScale = Vector3.zero;
            t.DOScale(scale, 0.25f).SetEase(Ease.OutBack).SetLink(enemy.gameObject);
        }

        private void OnDied(EnemyBase enemy)
        {
            enemy.Died -= OnDied;
            _alive.Remove(enemy);
        }
    }
}
