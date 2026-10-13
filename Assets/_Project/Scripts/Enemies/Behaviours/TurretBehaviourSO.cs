using DG.Tweening;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>Stationary. Fires a fixed 4- or 8-way pattern on a timer.</summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Turret", fileName = "Behaviour_Turret")]
    public sealed class TurretBehaviourSO : EnemyBehaviourSO
    {
        [Min(0.1f)] public float FireInterval = 1.8f;
        [Min(0f)] public float WindUp = 0.3f;
        [Tooltip("True: 8 directions. False: 4 directions.")]
        public bool EightDirections;
        [Tooltip("4-way only: alternate between + and x patterns each volley.")]
        public bool AlternateDiagonal = true;

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly TurretBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private float _nextVolley;
            private float _fireAt = -1f;
            private bool _diagonal;

            public Runtime(TurretBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _owner.Motor.SetImmovable(true);
                _nextVolley = Time.time + cfg.FireInterval * Random.Range(0.4f, 1f);
            }

            public void Tick(float dt)
            {
                _owner.Motor.Stop();
                if (_owner.Launcher == null) return;

                if (_fireAt > 0f)
                {
                    if (Time.time >= _fireAt)
                    {
                        _fireAt = -1f;
                        FireVolley();
                    }
                    return;
                }

                if (Time.time < _nextVolley) return;
                _nextVolley = Time.time + _cfg.FireInterval;
                _fireAt = Time.time + _cfg.WindUp;
                if (_owner.Body != null)
                {
                    _owner.Body.transform.DOComplete();
                    _owner.Body.transform.DOPunchScale(new Vector3(0.25f, 0.25f, 0f), _cfg.WindUp, 4, 0.5f)
                        .SetLink(_owner.gameObject);
                }
            }

            private void FireVolley()
            {
                if (_cfg.EightDirections)
                {
                    for (int i = 0; i < 8; i++) _owner.Launcher.Fire(Quaternion.Euler(0f, 0f, i * 45f) * Vector2.right);
                    return;
                }

                float offset = _diagonal ? 45f : 0f;
                for (int i = 0; i < 4; i++) _owner.Launcher.Fire(Quaternion.Euler(0f, 0f, offset + i * 90f) * Vector2.right);
                if (_cfg.AlternateDiagonal) _diagonal = !_diagonal;
            }

            public void OnStunned() => _fireAt = -1f;
            public void OnCollision(Collision2D collision) { }
        }
    }
}
