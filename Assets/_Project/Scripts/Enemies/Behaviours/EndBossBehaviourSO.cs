using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Floor end boss. Cycles three attacks: a rotating bullet spiral, a chain of telegraphed
    /// charges, and a minion summon. Below the enrage threshold everything gets faster and
    /// denser, and each charge chain ends with a bullet ring.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/End Boss", fileName = "Behaviour_EndBoss")]
    public sealed class EndBossBehaviourSO : EnemyBehaviourSO
    {
        [Header("Opening")]
        [Min(0f)] public float IntroDelay = 1.5f;
        [Min(0f)] public float RecoverSeconds = 0.9f;
        [Range(0f, 1f)] public float ChaseSpeedScale = 0.4f;

        [Header("Spiral")]
        [Min(0.1f)] public float SpiralSeconds = 2.4f;
        [Min(1f)] public float SpiralShotsPerSecond = 10f;
        public float SpiralDegreesPerShot = 23f;
        [Min(1)] public int SpiralArms = 2;

        [Header("Charge Chain")]
        [Min(1)] public int Charges = 3;
        [Min(0f)] public float TelegraphSeconds = 0.6f;
        [Min(0f)] public float DashSpeed = 14f;
        [Min(0.05f)] public float MaxDashSeconds = 0.8f;
        [Min(0f)] public float WallStunSeconds = 0.7f;
        public Color TelegraphColor = new Color(1f, 0.25f, 0.2f);

        [Header("Summon")]
        public EnemyBase MinionPrefab;
        public EnemyDefinitionSO MinionDefinition;
        [Min(0)] public int MinionsPerSummon = 3;
        [Min(0)] public int MaxMinions = 5;
        [Min(0.5f)] public float SummonRadius = 2.2f;

        [Header("Enrage")]
        [Range(0f, 1f)] public float EnrageHealthFraction = 0.5f;
        [Range(0.2f, 1f)] public float EnrageTimeScale = 0.75f;
        [Min(0)] public int EnrageExtraArms = 1;
        [Min(3)] public int EnrageRingBullets = 16;

        [Header("Feedback")]
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest WallShake = new CameraShakeRequest(0.3f, 0.4f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Intro, Spiral, Telegraph, Dash, Summon, Recover }
        private enum Attack { Spiral, Charge, Summon }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly EndBossBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly List<EnemyBase> _minions = new List<EnemyBase>();
            private Phase _phase = Phase.Intro;
            private Attack _next = Attack.Spiral;
            private float _phaseEnds;
            private float _nextShot;
            private float _spiralAngle;
            private int _chargesLeft;
            private Vector2 _dashDir;
            private bool _enraged;

            public Runtime(EndBossBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _phaseEnds = Time.time + cfg.IntroDelay;
                owner.Died += OnOwnerDied;
            }

            private bool Enraged
            {
                get
                {
                    if (_enraged) return true;
                    var h = _owner.Health;
                    _enraged = h != null && h.Current <= h.Max * _cfg.EnrageHealthFraction;
                    return _enraged;
                }
            }

            private float Scale => Enraged ? _cfg.EnrageTimeScale : 1f;

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                switch (_phase)
                {
                    case Phase.Intro:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) StartNextAttack(target);
                        break;

                    case Phase.Spiral:
                        _owner.Motor.Stop();
                        if (Time.time >= _nextShot)
                        {
                            FireSpiral();
                            _nextShot = Time.time + 1f / (_cfg.SpiralShotsPerSecond / Scale);
                        }
                        if (Time.time >= _phaseEnds) Recover();
                        break;

                    case Phase.Telegraph:
                        _owner.Motor.Stop();
                        if (target != null) _dashDir = ((Vector2)target.position - _owner.Motor.Position).normalized;
                        if (Time.time >= _phaseEnds) BeginDash();
                        break;

                    case Phase.Dash:
                        if (Time.time >= _phaseEnds) EndDash();
                        break;

                    case Phase.Summon:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) Recover();
                        break;

                    case Phase.Recover:
                        if (target != null) _owner.Motor.MoveToward(target.position, _cfg.ChaseSpeedScale);
                        else _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) StartNextAttack(target);
                        break;
                }
            }

            private void StartNextAttack(Transform target)
            {
                Attack attack = _next;
                _next = attack == Attack.Spiral ? Attack.Charge : attack == Attack.Charge ? Attack.Summon : Attack.Spiral;

                switch (attack)
                {
                    case Attack.Spiral:
                        _phase = Phase.Spiral;
                        _phaseEnds = Time.time + _cfg.SpiralSeconds;
                        _nextShot = Time.time + 0.3f;
                        Punch();
                        break;
                    case Attack.Charge:
                        _chargesLeft = _cfg.Charges;
                        BeginTelegraph(target);
                        break;
                    case Attack.Summon:
                        _phase = Phase.Summon;
                        _phaseEnds = Time.time + 0.9f * Scale;
                        Summon();
                        break;
                }
            }

            private void Recover()
            {
                _phase = Phase.Recover;
                _phaseEnds = Time.time + _cfg.RecoverSeconds * Scale;
            }

            // ---------------------------------------------------------- spiral

            private void FireSpiral()
            {
                if (_owner.Launcher == null) return;
                int arms = _cfg.SpiralArms + (Enraged ? _cfg.EnrageExtraArms : 0);
                for (int a = 0; a < arms; a++)
                {
                    float angle = _spiralAngle + a * 360f / arms;
                    _owner.Launcher.Fire(Quaternion.Euler(0f, 0f, angle) * Vector2.right);
                }
                _spiralAngle += _cfg.SpiralDegreesPerShot;
            }

            // ---------------------------------------------------------- charges

            private void BeginTelegraph(Transform target)
            {
                _phase = Phase.Telegraph;
                float seconds = _cfg.TelegraphSeconds * Scale;
                _phaseEnds = Time.time + seconds;
                if (target != null) _dashDir = ((Vector2)target.position - _owner.Motor.Position).normalized;

                SpriteRenderer body = _owner.Body;
                if (body == null) return;
                Color baseColor = _owner.Definition.Tint;
                body.transform.DOComplete();
                body.transform.DOShakePosition(seconds, 0.15f, 30, 90f, false, true).SetLink(_owner.gameObject);
                DOTween.To(() => body.color, c => body.color = c, _cfg.TelegraphColor, seconds * 0.5f)
                    .SetLoops(2, LoopType.Yoyo).SetTarget(body).SetLink(_owner.gameObject)
                    .OnKill(() => { if (body != null) body.color = baseColor; });
            }

            private void BeginDash()
            {
                _phase = Phase.Dash;
                _phaseEnds = Time.time + _cfg.MaxDashSeconds;
                _owner.Motor.BeginDash(_dashDir * _cfg.DashSpeed / Scale);
            }

            private void EndDash()
            {
                _owner.Motor.EndDash();
                _chargesLeft--;
                if (_chargesLeft > 0)
                {
                    BeginTelegraph(_owner.Target);
                    return;
                }
                if (Enraged) FireRing(_cfg.EnrageRingBullets);
                Recover();
            }

            private void FireRing(int bullets)
            {
                if (_owner.Launcher == null) return;
                float step = 360f / bullets;
                for (int i = 0; i < bullets; i++) _owner.Launcher.Fire(Quaternion.Euler(0f, 0f, i * step) * Vector2.right);
            }

            // ---------------------------------------------------------- summon

            private void Summon()
            {
                _minions.RemoveAll(m => m == null || !m.Health.IsAlive);
                if (_cfg.MinionPrefab == null || _cfg.MinionDefinition == null) return;
                Punch();

                int count = Mathf.Min(_cfg.MinionsPerSummon + (Enraged ? 1 : 0), _cfg.MaxMinions - _minions.Count);
                for (int i = 0; i < count; i++)
                {
                    float angle = (i / (float)Mathf.Max(1, count)) * 360f + Random.Range(-20f, 20f);
                    Vector2 pos = _owner.Motor.Position + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.right) * _cfg.SummonRadius;
                    EnemyBase minion = Object.Instantiate(_cfg.MinionPrefab, pos, Quaternion.identity, _owner.transform.parent);
                    minion.Initialize(_cfg.MinionDefinition, _owner.TargetRegistry);
                    Transform t = minion.transform;
                    Vector3 scale = t.localScale;
                    t.localScale = Vector3.zero;
                    t.DOScale(scale, 0.3f).SetEase(Ease.OutBack).SetLink(minion.gameObject);
                    _minions.Add(minion);
                }
            }

            private void Punch()
            {
                if (_owner.Body == null) return;
                _owner.Body.transform.DOComplete();
                _owner.Body.transform.DOPunchScale(new Vector3(0.3f, 0.3f, 0f), 0.3f, 4, 0.5f).SetLink(_owner.gameObject);
            }

            private void OnOwnerDied(EnemyBase _)
            {
                foreach (EnemyBase m in _minions)
                {
                    if (m == null || !m.Health.IsAlive) continue;
                    m.Health.TakeDamage(new Combat.DamageInfo(float.MaxValue, Vector2.zero, 0f, m.transform.position, Combat.Faction.Neutral, null));
                }
                _minions.Clear();
            }

            public void OnStunned()
            {
                _owner.Motor.EndDash();
                Recover();
            }

            public void OnCollision(Collision2D collision)
            {
                if (_phase != Phase.Dash) return;
                bool hitWall = (_owner.Motor.ObstacleMask.value & (1 << collision.gameObject.layer)) != 0;
                if (!hitWall) return;
                _owner.Motor.EndDash();
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.WallShake);
                _chargesLeft = Mathf.Min(_chargesLeft, 1); // wall slam ends the chain after a stun
                _owner.Stun(_cfg.WallStunSeconds);
            }
        }
    }
}
