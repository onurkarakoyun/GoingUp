using DG.Tweening;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>Holds a preferred distance band, strafes, and fires when it has line of sight.</summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Shooter", fileName = "Behaviour_Shooter")]
    public sealed class ShooterBehaviourSO : EnemyBehaviourSO
    {
        [Header("Distance")]
        [Min(0f)] public float MinRange = 3.5f;
        [Min(0f)] public float MaxRange = 6.5f;
        [Range(0f, 1f)] public float StrafeSpeedScale = 0.6f;
        [Min(0.2f)] public float StrafeSwitchSeconds = 1.6f;

        [Header("Firing")]
        [Min(0.1f)] public float FireInterval = 1.6f;
        [Tooltip("Wind-up before each shot so the player can react.")]
        [Min(0f)] public float WindUp = 0.25f;
        [Min(1)] public int ShotsPerBurst = 1;
        [Min(0f)] public float SpreadDegrees = 0f;

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly ShooterBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private float _nextShot;
            private float _fireAt = -1f;
            private float _strafeSign = 1f;
            private float _nextStrafeSwitch;

            public Runtime(ShooterBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _nextShot = Time.time + cfg.FireInterval * Random.Range(0.5f, 1f);
            }

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                if (target == null)
                {
                    _owner.Motor.Stop();
                    return;
                }

                Vector2 self = _owner.Motor.Position;
                Vector2 toTarget = (Vector2)target.position - self;
                float distance = toTarget.magnitude;
                bool hasSight = _owner.Motor.HasLineOfSight(target.position);

                if (distance > _cfg.MaxRange || !hasSight) _owner.Motor.MoveToward(target.position);
                else if (distance < _cfg.MinRange) _owner.Motor.MoveInDirection(-toTarget);
                else Strafe(toTarget);

                HandleFiring(toTarget, hasSight);
            }

            private void Strafe(Vector2 toTarget)
            {
                if (Time.time >= _nextStrafeSwitch)
                {
                    _strafeSign = Random.value < 0.5f ? -1f : 1f;
                    _nextStrafeSwitch = Time.time + _cfg.StrafeSwitchSeconds;
                }
                Vector2 side = new Vector2(-toTarget.y, toTarget.x) * _strafeSign;
                _owner.Motor.MoveInDirection(side, _cfg.StrafeSpeedScale);
            }

            private void HandleFiring(Vector2 toTarget, bool hasSight)
            {
                if (_fireAt > 0f)
                {
                    if (Time.time < _fireAt) return;
                    _fireAt = -1f;
                    Fire(toTarget);
                    return;
                }

                if (!hasSight || Time.time < _nextShot || _owner.Launcher == null) return;

                _fireAt = Time.time + _cfg.WindUp;
                _nextShot = Time.time + _cfg.FireInterval;
                if (_owner.Body != null)
                {
                    _owner.Body.transform.DOComplete();
                    _owner.Body.transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0f), _cfg.WindUp, 4, 0.5f)
                        .SetLink(_owner.gameObject);
                }
            }

            private void Fire(Vector2 toTarget)
            {
                if (_owner.Launcher == null) return;
                int shots = Mathf.Max(1, _cfg.ShotsPerBurst);
                float start = -_cfg.SpreadDegrees * 0.5f;
                float step = shots > 1 ? _cfg.SpreadDegrees / (shots - 1) : 0f;
                for (int i = 0; i < shots; i++)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, start + step * i) * toTarget.normalized;
                    _owner.Launcher.Fire(dir);
                }
            }

            public void OnStunned() => _fireAt = -1f;
            public void OnCollision(Collision2D collision) { }
        }
    }
}
