using DG.Tweening;
using Elevator.Combat;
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

        [Header("Balloon (optional, Blingo)")]
        [Tooltip("Tail balloon: inflates while charging, pops on hitting the player or a wall.")]
        public Sprite BalloonSprite;
        [Tooltip("Local to the body sprite.")]
        public Vector2 BalloonOffset = new Vector2(0.32f, 0.42f);
        [Min(0.01f)] public float BalloonRestScale = 0.35f;
        [Min(0.01f)] public float BalloonFullScale = 1f;

        [Header("Friendly fire")]
        [Tooltip("Damage dealt to another enemy it rams mid-charge (0 = passes harmlessly).")]
        [Min(0f)] public float FriendlyFireDamage = 20f;
        [Min(0f)] public float FriendlyFireStun = 1.2f;
        [Min(0f)] public float FriendlyFireKnockback = 9f;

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
            private Transform _balloon;

            public Runtime(ChargerBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                if (cfg.BalloonSprite != null && owner.Body != null) CreateBalloon();
            }

            private void CreateBalloon()
            {
                var go = new GameObject("Balloon");
                go.transform.SetParent(_owner.Body.transform, false);
                go.transform.localPosition = _cfg.BalloonOffset;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _cfg.BalloonSprite;
                sr.sortingLayerID = _owner.Body.sortingLayerID;
                sr.sortingOrder = _owner.Body.sortingOrder - 1;
                _balloon = go.transform;
                _balloon.localScale = Vector3.one * _cfg.BalloonRestScale;
            }

            private void Inflate(float seconds)
            {
                if (_balloon == null) return;
                _balloon.DOKill();
                _balloon.gameObject.SetActive(true);
                _balloon.DOScale(_cfg.BalloonFullScale, seconds).SetEase(Ease.OutQuad).SetLink(_balloon.gameObject);
            }

            // Pop: a quick over-stretch, gone, then a fresh small balloon grows back while it recovers.
            private void Pop()
            {
                if (_balloon == null) return;
                _balloon.DOKill();
                DOTween.Sequence().SetLink(_balloon.gameObject)
                    .Append(_balloon.DOScale(_cfg.BalloonFullScale * 1.35f, 0.05f))
                    .Append(_balloon.DOScale(0f, 0.05f))
                    .AppendInterval(Mathf.Max(0.2f, _cfg.RecoverSeconds))
                    .Append(_balloon.DOScale(_cfg.BalloonRestScale, 0.35f).SetEase(Ease.OutBack));
            }

            private void Deflate()
            {
                if (_balloon == null) return;
                _balloon.DOKill();
                _balloon.DOScale(_cfg.BalloonRestScale, 0.3f).SetLink(_balloon.gameObject);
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
                        AttackFx.Aim(_line, _dashDirection);
                        if (Time.time >= _phaseEnds) BeginDash();
                        break;

                    case Phase.Dash:
                        if (Time.time >= _phaseEnds) { EndDash(Phase.Recover, _cfg.RecoverSeconds); Deflate(); }
                        break;

                    case Phase.Recover:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) _phase = Phase.Stalk;
                        break;
                }
            }

            private Transform _line;

            private void BeginTelegraph(Vector2 targetPosition)
            {
                _phase = Phase.Telegraph;
                _phaseEnds = Time.time + _cfg.TelegraphSeconds;
                _dashDirection = (targetPosition - _owner.Motor.Position).normalized;
                Inflate(_cfg.TelegraphSeconds);
                AttackFx.Glint(_owner, _cfg.TelegraphColor);
                AttackFx.EndDangerLine(_line);
                _line = AttackFx.DangerLine(_owner, _dashDirection, Mathf.Min(_cfg.TriggerRange + 2f, _cfg.DashSpeed * _cfg.MaxDashSeconds), 1.1f, _cfg.TelegraphColor, _cfg.TelegraphSeconds);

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
                AttackFx.EndDangerLine(_line);
                _line = null;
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
                AttackFx.EndDangerLine(_line);
                _line = null;
                _phase = Phase.Recover;
                _phaseEnds = Time.time;
                Deflate();
            }

            public void OnCollision(Collision2D collision)
            {
                if (_phase != Phase.Dash) return;

                bool hitWall = (_owner.Motor.ObstacleMask.value & (1 << collision.gameObject.layer)) != 0;
                if (!hitWall)
                {
                    // Ramming the player ends the charge too (the balloon goes with it).
                    var hit = collision.collider.GetComponentInParent<IDamageable>();
                    // Ramming another enemy hurts and stuns it: lure Blingos into the crowd.
                    var other = collision.collider.GetComponentInParent<EnemyBase>();
                    if (other != null && other != _owner && _cfg.FriendlyFireDamage > 0f && hit != null)
                    {
                        Vector2 p = collision.GetContact(0).point;
                        hit.TakeDamage(new DamageInfo(_cfg.FriendlyFireDamage, _dashDirection, _cfg.FriendlyFireKnockback, p, Faction.Neutral, _owner.gameObject));
                        other.Stun(_cfg.FriendlyFireStun);
                        EndDash(Phase.Recover, _cfg.RecoverSeconds);
                        Pop();
                        if (_cfg.WallImpactShake != null) _cfg.WallImpactShake.Raise(_cfg.WallImpactShakeRequest);
                        return;
                    }
                    if (_balloon != null && hit != null && hit.Faction == Faction.Player)
                    {
                        EndDash(Phase.Recover, _cfg.RecoverSeconds);
                        Pop();
                    }
                    return;
                }

                EndDash(Phase.Recover, 0f);
                Pop();
                if (collision.contactCount > 0) AttackFx.Slam(_owner, collision.GetContact(0).point, _cfg.TelegraphColor, 0.9f);
                _owner.Stun(_cfg.WallStunSeconds);
                if (_cfg.WallImpactShake != null) _cfg.WallImpactShake.Raise(_cfg.WallImpactShakeRequest);
            }
        }
    }
}
