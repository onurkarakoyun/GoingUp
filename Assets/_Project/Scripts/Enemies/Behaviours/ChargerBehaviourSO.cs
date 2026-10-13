using DG.Tweening;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Stalks, telegraphs, then dashes in a straight line. Hitting a wall stuns it,
    /// which is the player's window to punish.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Charger", fileName = "Behaviour_Charger")]
    public sealed class ChargerBehaviourSO : EnemyBehaviourSO
    {
        [Header("Stalk")]
        [Range(0f, 1f)] public float StalkSpeedScale = 0.5f;
        [Min(0f)] public float TriggerRange = 6f;

        [Header("Charge")]
        [Min(0f)] public float TelegraphSeconds = 0.6f;
        [Min(0f)] public float DashSpeed = 12f;
        [Min(0.05f)] public float MaxDashSeconds = 0.9f;
        [Min(0f)] public float RecoverSeconds = 0.8f;
        [Min(0f)] public float WallStunSeconds = 1.4f;
        public Color TelegraphColor = new Color(1f, 0.35f, 0.25f);

        [Header("Feedback")]
        public CameraShakeChannelSO WallImpactShake;
        public CameraShakeRequest WallImpactShakeRequest = new CameraShakeRequest(0.15f, 0.2f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Stalk, Telegraph, Dash, Recover }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly ChargerBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private Phase _phase = Phase.Stalk;
            private float _phaseEnds;
            private Vector2 _dashDirection;

            public Runtime(ChargerBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
            }

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                switch (_phase)
                {
                    case Phase.Stalk:
                        if (target == null) { _owner.Motor.Stop(); return; }
                        _owner.Motor.MoveToward(target.position, _cfg.StalkSpeedScale);
                        float distance = Vector2.Distance(_owner.Motor.Position, target.position);
                        if (distance <= _cfg.TriggerRange && _owner.Motor.HasLineOfSight(target.position))
                        {
                            BeginTelegraph(target.position);
                        }
                        break;

                    case Phase.Telegraph:
                        _owner.Motor.Stop();
                        if (target != null) _dashDirection = ((Vector2)target.position - _owner.Motor.Position).normalized;
                        if (Time.time >= _phaseEnds) BeginDash();
                        break;

                    case Phase.Dash:
                        if (Time.time >= _phaseEnds) EndDash(Phase.Recover, _cfg.RecoverSeconds);
                        break;

                    case Phase.Recover:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) _phase = Phase.Stalk;
                        break;
                }
            }

            private void BeginTelegraph(Vector2 targetPosition)
            {
                _phase = Phase.Telegraph;
                _phaseEnds = Time.time + _cfg.TelegraphSeconds;
                _dashDirection = (targetPosition - _owner.Motor.Position).normalized;

                SpriteRenderer body = _owner.Body;
                if (body == null) return;
                Color baseColor = _owner.Definition.Tint;
                body.transform.DOComplete();
                body.transform.DOShakePosition(_cfg.TelegraphSeconds, 0.08f, 30, 90f, false, true)
                    .SetLink(_owner.gameObject);
                DOTween.To(() => body.color, c => body.color = c, _cfg.TelegraphColor, _cfg.TelegraphSeconds * 0.5f)
                    .SetLoops(2, LoopType.Yoyo).SetTarget(body).SetLink(_owner.gameObject)
                    .OnKill(() => { if (body != null) body.color = baseColor; });
            }

            private void BeginDash()
            {
                _phase = Phase.Dash;
                _phaseEnds = Time.time + _cfg.MaxDashSeconds;
                _owner.Motor.BeginDash(_dashDirection * _cfg.DashSpeed);
            }

            private void EndDash(Phase next, float seconds)
            {
                _owner.Motor.EndDash();
                _phase = next;
                _phaseEnds = Time.time + seconds;
            }

            public void OnStunned()
            {
                _phase = Phase.Recover;
                _phaseEnds = Time.time;
            }

            public void OnCollision(Collision2D collision)
            {
                if (_phase != Phase.Dash) return;

                bool hitWall = (_owner.Motor.ObstacleMask.value & (1 << collision.gameObject.layer)) != 0;
                if (!hitWall) return;

                EndDash(Phase.Recover, 0f);
                _owner.Stun(_cfg.WallStunSeconds);
                if (_cfg.WallImpactShake != null) _cfg.WallImpactShake.Raise(_cfg.WallImpactShakeRequest);
            }
        }
    }
}
