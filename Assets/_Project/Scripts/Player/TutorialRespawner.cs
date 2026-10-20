using System;
using System.Collections;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Map;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Tutorial: dying is not the end. The last room the player entered is the checkpoint;
    /// a moment after death the player reappears there with full health and a few seconds of
    /// invulnerability. The player's Health must not raise the global PlayerDied channel here.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class TutorialRespawner : MonoBehaviour
    {
        [Serializable]
        public struct Checkpoint
        {
            public Vector2Int Cell;
            public Vector2 Point;
        }

        [SerializeField] private MapEventChannelSO mapEvents;
        [SerializeField] private Checkpoint[] checkpoints = new Checkpoint[0];
        [SerializeField, Min(0f)] private float respawnDelay = 1.2f;
        [SerializeField, Min(0f)] private float invulnerableSeconds = 2.5f;
        [SerializeField] private Transform visual;

        private Health _health;
        private PlayerDeathHandler _death;
        private InvulnerabilityWindow _iFrames;
        private Rigidbody2D _body;
        private Vector2 _spawn;

        public event Action Respawned;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _death = GetComponent<PlayerDeathHandler>();
            _iFrames = GetComponent<InvulnerabilityWindow>();
            _body = GetComponent<Rigidbody2D>();
            _spawn = transform.position;
        }

        private void OnEnable()
        {
            _health.Died += OnDied;
            if (mapEvents != null) mapEvents.Raised += OnMapEvent;
        }

        private void OnDisable()
        {
            _health.Died -= OnDied;
            if (mapEvents != null) mapEvents.Raised -= OnMapEvent;
        }

        private void OnMapEvent(MapEvent e)
        {
            if (e.Type != MapEventType.Entered) return;
            foreach (Checkpoint c in checkpoints)
            {
                if (c.Cell == e.Cell)
                {
                    _spawn = c.Point;
                    return;
                }
            }
        }

        private void OnDied() => StartCoroutine(Respawn());

        private IEnumerator Respawn()
        {
            yield return new WaitForSecondsRealtime(respawnDelay);
            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
                _body.position = _spawn;
            }
            transform.position = _spawn;
            _health.Initialize(_health.Max, _health.Max);
            if (_death != null) _death.Revive();
            if (_iFrames != null) _iFrames.Activate(invulnerableSeconds);
            if (visual != null)
            {
                visual.localScale = Vector3.zero;
                visual.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack).SetLink(gameObject);
            }
            Respawned?.Invoke();
        }
    }
}
