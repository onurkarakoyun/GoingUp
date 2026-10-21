using DG.Tweening;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>Blink elite: every few seconds fades out and reappears near its target.</summary>
    public sealed class EliteBlink : MonoBehaviour
    {
        private EnemyBase _enemy;
        private float _interval;
        private float _next;
        private bool _blinking;

        public void Setup(EnemyBase enemy, float interval)
        {
            _enemy = enemy;
            _interval = interval;
            _next = Time.time + interval * Random.Range(0.6f, 1.2f);
        }

        private void Update()
        {
            if (_enemy == null || _blinking || !_enemy.Health.IsAlive || _enemy.IsStunned || Time.time < _next) return;
            Transform target = _enemy.Target;
            if (target == null) return;
            _next = Time.time + _interval;

            // Pick a free spot 2.5-4 units from the target.
            for (int i = 0; i < 8; i++)
            {
                Vector2 p = (Vector2)target.position + Random.insideUnitCircle.normalized * Random.Range(2.5f, 4f);
                if (Physics2D.OverlapCircle(p, 0.4f, _enemy.Motor.ObstacleMask) != null) continue;
                Blink(p);
                return;
            }
        }

        private void Blink(Vector2 to)
        {
            _blinking = true;
            Transform t = _enemy.transform;
            Vector3 scale = t.localScale;
            DOTween.Sequence()
                .Append(t.DOScale(new Vector3(scale.x * 0.2f, scale.y * 1.6f, 1f), 0.12f))
                .AppendCallback(() =>
                {
                    var rb = _enemy.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.position = to;
                    t.position = to;
                })
                .Append(t.DOScale(scale, 0.18f).SetEase(Ease.OutBack))
                .OnKill(() => { if (t != null) t.localScale = scale; _blinking = false; })
                .SetLink(gameObject);
        }
    }
}
