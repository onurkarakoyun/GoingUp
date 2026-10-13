using DG.Tweening;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Floor mini-boss: alternates a telegraphed charge with radial projectile rings.
    /// Below the enrage threshold it telegraphs faster, dashes harder and fires denser rings.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Mini Boss", fileName = "Behaviour_MiniBoss")]
    public sealed class MiniBossBehaviourSO : EnemyBehaviourSO
    {
        [Header("Opening")]
        [Min(0f)] public float IntroDelay = 1.2f;

        [Header("Charge")]
        [Min(0f)] public float TelegraphSeconds = 0.8f;
        [Min(0f)] public float DashSpeed = 13f;
        [Min(0.05f)] public float MaxDashSeconds = 0.9f;
        [Min(0f)] public float WallStunSeconds = 0.9f;
        public Color TelegraphColor = new Color(1f, 0.3f, 0.2f);

        [Header("Projectile Burst")]
        [Min(1)] public int RingsPerBurst = 3;
        [Min(3)] public int BulletsPerRing = 12;
        [Min(0.05f)] public float RingInterval = 0.45f;

        [Header("Between Attacks")]
        [Min(0f)] public float RecoverSeconds = 0.8f;
        [Range(0f, 1f)] public float ChaseSpeedScale = 0.5f;

        [Header("Enrage")]
        [Range(0f, 1f)] public float EnrageHealthFraction = 0.5f;
        [Range(0.2f, 1f)] public float EnrageTelegraphScale = 0.65f;
        [Min(1f)] public float EnrageDashScale = 1.2f;
        [Min(0)] public int EnrageExtraRings = 1;
        [Min(0)] public int EnrageExtraBullets = 4;

        [Header("Feedback")]
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest WallShake = new CameraShakeRequest(0.25f, 0.35f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Intro, Telegraph, Dash, RecoverAfterDash, Burst, RecoverAfterBurst }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly MiniBossBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private Phase _phase = Phase.Intro;
            private float _phaseEnds;
            private Vector2 _dashDirection;
            private int _ringsFired;
            private float _nextRingAt;
            private bool _enraged;

            public Runtime(MiniBossBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _phaseEnds = Time.time + cfg.IntroDelay;
            }

            private bool Enraged
            {
                get
                {
                    if (_enraged) return true;
                    var health = _owner.Health;
                    _enraged = health != null && health.Current <= health.Max * _cfg.EnrageHealthFraction;
                    return _enraged;
                }
            }

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                switch (_phase)
                {
                    case Phase.Intro:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) BeginTelegraph(target);
                        break;

                    case Phase.Telegraph:
                        _owner.Motor.Stop();
                        if (target != null) _dashDirection = ((Vector2)target.position - _owner.Motor.Position).normalized;
                        if (Time.time >= _phaseEnds) BeginDash();
                        break;

                    case Phase.Dash:
                        if (Time.time >= _phaseEnds) EndDash(Phase.RecoverAfterDash, _cfg.RecoverSeconds);
                        break;

                    case Phase.RecoverAfterDash:
                        Chase(target);
                        if (Time.time >= _phaseEnds) BeginBurst();
                        break;

                    case Phase.Burst:
                        _owner.Motor.Stop();
                        int rings = _cfg.RingsPerBurst + (Enraged ? _cfg.EnrageExtraRings : 0);
                        if (_ringsFired < rings && Time.time >= _nextRingAt)
                        {
                            FireRing(_ringsFired);
                            _ringsFired++;
                            _nextRingAt = Time.time + _cfg.RingInterval;
                        }
                        if (_ringsFired >= rings && Time.time >= _nextRingAt)
                        {
                            _phase = Phase.RecoverAfterBurst;
                            _phaseEnds = Time.time + _cfg.RecoverSeconds;
                        }
                        break;

                    case Phase.RecoverAfterBurst:
                        Chase(target);
                        if (Time.time >= _phaseEnds) BeginTelegraph(target);
                        break;
                }
            }

            private void Chase(Transform target)
            {
                if (target == null) _owner.Motor.Stop();
                else _owner.Motor.MoveToward(target.position, _cfg.ChaseSpeedScale);
            }

            private void BeginTelegraph(Transform target)
            {
                _phase = Phase.Telegraph;
                float seconds = _cfg.TelegraphSeconds * (Enraged ? _cfg.EnrageTelegraphScale : 1f);
                _phaseEnds = Time.time + seconds;
                if (target != null) _dashDirection = ((Vector2)target.position - _owner.Motor.Position).normalized;

                SpriteRenderer body = _owner.Body;
                if (body == null) return;
                Color baseColor = _owner.Definition.Tint;
                body.transform.DOComplete();
                body.transform.DOShakePosition(seconds, 0.12f, 30, 90f, false, true).SetLink(_owner.gameObject);
                DOTween.To(() => body.color, c => body.color = c, _cfg.TelegraphColor, seconds * 0.5f)
                    .SetLoops(2, LoopType.Yoyo).SetTarget(body).SetLink(_owner.gameObject)
                    .OnKill(() => { if (body != null) body.color = baseColor; });
            }

            private void BeginDash()
            {
                _phase = Phase.Dash;
                _phaseEnds = Time.time + _cfg.MaxDashSeconds;
                float speed = _cfg.DashSpeed * (Enraged ? _cfg.EnrageDashScale : 1f);
                _owner.Motor.BeginDash(_dashDirection * speed);
            }

            private void EndDash(Phase next, float seconds)
            {
                _owner.Motor.EndDash();
                _phase = next;
                _phaseEnds = Time.time + seconds;
            }

            private void BeginBurst()
            {
                _phase = Phase.Burst;
                _ringsFired = 0;
                _nextRingAt = Time.time + 0.25f;
                if (_owner.Body != null)
                {
                    _owner.Body.transform.DOComplete();
                    _owner.Body.transform.DOPunchScale(new Vector3(0.3f, 0.3f, 0f), 0.25f, 4, 0.5f).SetLink(_owner.gameObject);
                }
            }

            private void FireRing(int ringIndex)
            {
                if (_owner.Launcher == null) return;
                int bullets = _cfg.BulletsPerRing + (Enraged ? _cfg.EnrageExtraBullets : 0);
                float step = 360f / bullets;
                float offset = (ringIndex % 2) * step * 0.5f; // alternate rings interleave
                for (int i = 0; i < bullets; i++)
                {
                    _owner.Launcher.Fire(Quaternion.Euler(0f, 0f, offset + i * step) * Vector2.right);
                }
            }

            public void OnStunned()
            {
                // Stun (EMP or wall) interrupts the current attack; resume with a burst.
                _phase = Phase.RecoverAfterDash;
                _phaseEnds = Time.time + 0.2f;
            }

            public void OnCollision(Collision2D collision)
            {
                if (_phase != Phase.Dash) return;
                bool hitWall = (_owner.Motor.ObstacleMask.value & (1 << collision.gameObject.layer)) != 0;
                if (!hitWall) return;

                EndDash(Phase.RecoverAfterDash, _cfg.RecoverSeconds);
                _owner.Stun(_cfg.WallStunSeconds);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.WallShake);
            }
        }
    }
}
