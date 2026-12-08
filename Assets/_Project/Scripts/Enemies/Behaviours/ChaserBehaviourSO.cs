using DG.Tweening;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Runs at the target; when close it stops, flashes (telegraph) and lunges. Only the lunge hurts
    /// (the body's contact damage is armed by the dash), so walking into a chaser is safe.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Chaser", fileName = "Behaviour_Chaser")]
    public sealed class ChaserBehaviourSO : EnemyBehaviourSO
    {
        [Tooltip("Small sideways weave so packs do not stack into one line.")]
        [Range(0f, 1f)] public float WeaveAmount = 0.25f;
        [Min(0.1f)] public float WeaveFrequency = 2f;

        [Header("Lunge")]
        [Min(0.2f)] public float LungeRange = 1.6f;
        [Min(0f)] public float LungeTelegraph = 0.35f;
        [Min(1f)] public float LungeSpeed = 9f;
        [Min(0.05f)] public float LungeSeconds = 0.22f;
        [Min(0f)] public float LungeRecover = 0.55f;
        public Color TelegraphColor = new Color(1f, 0.55f, 0.45f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Chase, Telegraph, Lunge, Recover }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly ChaserBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly float _phase;
            private Phase _state = Phase.Chase;
            private float _until;
            private Vector2 _dir;
            private Transform _line;

            public Runtime(ChaserBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _phase = Random.value * 10f;
            }

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                if (target == null)
                {
                    if (_state == Phase.Lunge) _owner.Motor.EndDash();
                    _state = Phase.Chase;
                    _owner.Motor.Stop();
                    return;
                }

                Vector2 toTarget = (Vector2)target.position - _owner.Motor.Position;
                switch (_state)
                {
                    case Phase.Chase:
                        if (toTarget.magnitude <= _cfg.LungeRange * _owner.Definition.Scale)
                        {
                            _state = Phase.Telegraph;
                            _until = Time.time + _cfg.LungeTelegraph;
                            _owner.Motor.Stop();
                            BossFx.Flash(_owner, _cfg.TelegraphColor, _cfg.LungeTelegraph);
                            AttackFx.Glint(_owner, _cfg.TelegraphColor, 0.8f);
                            _line = AttackFx.DangerLine(_owner, toTarget, _cfg.LungeSpeed * _cfg.LungeSeconds + 0.6f, 0.9f, _cfg.TelegraphColor, _cfg.LungeTelegraph);
                            if (_owner.Body != null)
                                _owner.Body.transform.DOPunchScale(new Vector3(0.18f, -0.15f, 0f), _cfg.LungeTelegraph, 2).SetLink(_owner.gameObject);
                            break;
                        }
                        Vector2 side = new Vector2(-toTarget.y, toTarget.x).normalized;
                        float weave = Mathf.Sin((Time.time + _phase) * _cfg.WeaveFrequency) * _cfg.WeaveAmount;
                        _owner.Motor.MoveInDirection(toTarget.normalized + side * weave);
                        break;

                    case Phase.Telegraph:
                        _owner.Motor.Stop();
                        AttackFx.Aim(_line, toTarget);
                        if (Time.time < _until) break;
                        AttackFx.EndDangerLine(_line);
                        _line = null;
                        _dir = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : Vector2.down;
                        _owner.Motor.BeginDash(_dir * _cfg.LungeSpeed);
                        _state = Phase.Lunge;
                        _until = Time.time + _cfg.LungeSeconds;
                        break;

                    case Phase.Lunge:
                        if (Time.time < _until) break;
                        _owner.Motor.EndDash();
                        _state = Phase.Recover;
                        _until = Time.time + _cfg.LungeRecover;
                        break;

                    case Phase.Recover:
                        _owner.Motor.MoveInDirection(toTarget.normalized, 0.35f);
                        if (Time.time >= _until) _state = Phase.Chase;
                        break;
                }
            }

            public void OnStunned()
            {
                AttackFx.EndDangerLine(_line);
                _line = null;
                if (_state == Phase.Lunge) _owner.Motor.EndDash();
                _state = Phase.Recover;
                _until = Time.time + _cfg.LungeRecover;
            }

            public void OnCollision(Collision2D collision)
            {
                if (_state != Phase.Lunge) return;
                Rigidbody2D rb = collision.collider.attachedRigidbody;
                if (rb != null && rb.CompareTag("Player")) return;
                _owner.Motor.EndDash(); // hit a wall
                if (collision.contactCount > 0) AttackFx.Slam(_owner, collision.GetContact(0).point, _cfg.TelegraphColor, 0.6f);
                _state = Phase.Recover;
                _until = Time.time + _cfg.LungeRecover;
            }
        }
    }
}
