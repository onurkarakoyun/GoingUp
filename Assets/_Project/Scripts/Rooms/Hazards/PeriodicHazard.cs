using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Sparking wires / electric floor: cycles Off → Warning flicker → Live.
    /// While live, damages anything standing in it (neutral source: hurts player and enemies).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class PeriodicHazard : MonoBehaviour
    {
        private enum Phase { Off, Warning, Live }

        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private float offSeconds = 1.8f;
        [SerializeField] private float warningSeconds = 0.6f;
        [SerializeField] private float liveSeconds = 1.2f;
        [SerializeField] private float damage = 10f;
        [SerializeField] private float knockback = 4f;
        [Tooltip("Minimum time between hits on the same target.")]
        [SerializeField] private float perTargetInterval = 0.5f;
        [SerializeField] private Color offColor = new Color(0.3f, 0.35f, 0.5f, 0.35f);
        [SerializeField] private Color warnColor = new Color(1f, 0.9f, 0.3f, 0.7f);
        [SerializeField] private Color liveColor = new Color(0.5f, 0.85f, 1f, 1f);
        [SerializeField] private bool activeOnStart = true;

        private readonly Dictionary<IDamageable, float> _nextHit = new Dictionary<IDamageable, float>();
        private float _cycleTime;
        private bool _running;
        private Phase _phase = Phase.Live; // forces the first Enter(Off)
        private Tween _flicker;

        private void Start()
        {
            GetComponent<Collider2D>().isTrigger = true;
            _cycleTime = Random.Range(0f, offSeconds);
            SetRunning(activeOnStart);
        }

        public void SetRunning(bool running)
        {
            _running = running;
            if (!running) Enter(Phase.Off);
        }

        private void Update()
        {
            if (!_running) return;
            float total = offSeconds + warningSeconds + liveSeconds;
            _cycleTime = (_cycleTime + Time.deltaTime) % total;

            if (_cycleTime < offSeconds) Enter(Phase.Off);
            else if (_cycleTime < offSeconds + warningSeconds) Enter(Phase.Warning);
            else Enter(Phase.Live);
        }

        private void Enter(Phase phase)
        {
            if (_phase == phase) return;
            _phase = phase;
            _flicker?.Kill();
            _flicker = null;
            if (visual == null) return;

            switch (phase)
            {
                case Phase.Off:
                    visual.color = offColor;
                    break;
                case Phase.Warning:
                    visual.color = warnColor;
                    _flicker = DOTween.To(() => visual.color.a, a => { Color c = visual.color; c.a = a; visual.color = c; }, 0.15f, 0.08f)
                        .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                    break;
                case Phase.Live:
                    visual.color = liveColor;
                    break;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_phase != Phase.Live || other.isTrigger) return;
            IDamageable target = null;
            if (other.attachedRigidbody != null) other.attachedRigidbody.TryGetComponent(out target);
            if (target == null) other.TryGetComponent(out target);
            if (target == null || !target.IsAlive) return;

            if (_nextHit.TryGetValue(target, out float next) && Time.time < next) return;
            _nextHit[target] = Time.time + perTargetInterval;

            Vector2 away = (Vector2)(other.transform.position - transform.position);
            target.TakeDamage(new DamageInfo(damage, away, knockback, other.transform.position, Faction.Neutral, gameObject));
        }
    }
}
