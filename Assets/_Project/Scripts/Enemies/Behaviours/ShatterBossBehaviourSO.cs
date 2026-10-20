using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// "The Shatterling": never shoots. It clings to the left or right edge of its room. After a
    /// short rest it shakes, bursts into cubes and throws its own pieces across the room in
    /// volleys of horizontal lanes (each volley leaves a gap to slip through), then reassembles
    /// on the opposite edge. It can only be hurt while assembled. Below half health it rests
    /// less, throws more volleys and its pieces fly faster.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Shatter Boss", fileName = "Behaviour_ShatterBoss")]
    public sealed class ShatterBossBehaviourSO : EnemyBehaviourSO
    {
        [Header("Arena (relative to where the boss was placed)")]
        [Min(1f)] public float EdgeOffset = 6.8f;
        [Min(0.5f)] public float LaneHalfHeight = 3.7f;
        [Min(0.3f)] public float LaneSpacing = 0.85f;
        [Min(0f)] public float DriftSpeed = 0.9f;

        [Header("Timing")]
        [Min(0f)] public float IntroDelay = 1.2f;
        [Min(0.2f)] public float RestSeconds = 2.4f;
        [Min(0.1f)] public float TelegraphSeconds = 0.7f;
        [Min(1)] public int Volleys = 3;
        [Min(0.05f)] public float VolleyInterval = 0.4f;
        [Min(1)] public int GapLanes = 2;

        [Header("Shards")]
        public Projectile ShardPrefab;
        public ProjectileDataSO ShardData;
        [Min(0.1f)] public float ShardSpeedScale = 1f;

        [Header("Enrage")]
        [Range(0f, 1f)] public float EnrageHealthFraction = 0.5f;
        [Min(0)] public int EnrageExtraVolleys = 2;
        [Range(0.2f, 1f)] public float EnrageRestScale = 0.6f;
        [Min(1f)] public float EnrageSpeedScale = 1.3f;

        [Header("Feedback")]
        public Color TelegraphColor = new Color(0.55f, 0.9f, 1f);
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest BurstShake = new CameraShakeRequest(0.25f, 0.2f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Intro, Rest, Telegraph, Shattered }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly ShatterBossBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly Rigidbody2D _body;
            private readonly Collider2D[] _colliders;
            private readonly Vector2 _anchor;
            private Phase _phase = Phase.Intro;
            private float _phaseEnds;
            private float _nextVolley;
            private int _volleysLeft;
            private int _side = 1; // +1 right edge, -1 left edge
            private float _travelSeconds;
            private bool _enraged;
            private readonly Vector3 _visualScale;

            public Runtime(ShatterBossBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _body = owner.GetComponent<Rigidbody2D>();
                _colliders = owner.GetComponentsInChildren<Collider2D>();
                _anchor = owner.transform.position;
                _phaseEnds = Time.time + cfg.IntroDelay;
                owner.Motor.SetImmovable(true);
                _visualScale = owner.Body != null ? owner.Body.transform.localScale : Vector3.one;
            }

            private bool Enraged
            {
                get
                {
                    if (_enraged) return true;
                    Health h = _owner.Health;
                    _enraged = h != null && h.Current <= h.Max * _cfg.EnrageHealthFraction;
                    return _enraged;
                }
            }

            private float ShardSpeed => (_cfg.ShardData != null ? _cfg.ShardData.Speed : 10f) * _cfg.ShardSpeedScale *
                                        (Enraged ? _cfg.EnrageSpeedScale : 1f);

            public void Tick(float dt)
            {
                _owner.Motor.Stop();
                switch (_phase)
                {
                    case Phase.Intro:
                        if (Time.time >= _phaseEnds) Reassemble(1, _anchor.y);
                        break;

                    case Phase.Rest:
                        Drift(dt);
                        if (Time.time >= _phaseEnds) BeginTelegraph();
                        break;

                    case Phase.Telegraph:
                        if (Time.time >= _phaseEnds) Shatter();
                        break;

                    case Phase.Shattered:
                        if (_volleysLeft > 0 && Time.time >= _nextVolley)
                        {
                            FireVolley();
                            _volleysLeft--;
                            _nextVolley = Time.time + _cfg.VolleyInterval;
                            if (_volleysLeft == 0) _phaseEnds = Time.time + _travelSeconds;
                        }
                        if (_volleysLeft == 0 && Time.time >= _phaseEnds)
                        {
                            Transform target = _owner.Target;
                            float y = target != null ? target.position.y : _anchor.y;
                            y = Mathf.Clamp(y + Random.Range(-1.5f, 1.5f), _anchor.y - _cfg.LaneHalfHeight + 0.6f, _anchor.y + _cfg.LaneHalfHeight - 0.6f);
                            Reassemble(-_side, y);
                        }
                        break;
                }
            }

            public void OnStunned() { }
            public void OnCollision(Collision2D collision) { }

            // ---------------------------------------------------------- phases

            /// <summary>Follow the player's height slowly along the edge.</summary>
            private void Drift(float dt)
            {
                Transform target = _owner.Target;
                if (target == null || _body == null) return;
                float y = Mathf.MoveTowards(_body.position.y, target.position.y, _cfg.DriftSpeed * dt);
                y = Mathf.Clamp(y, _anchor.y - _cfg.LaneHalfHeight + 0.6f, _anchor.y + _cfg.LaneHalfHeight - 0.6f);
                _body.MovePosition(new Vector2(_body.position.x, y));
            }

            private void BeginTelegraph()
            {
                _phase = Phase.Telegraph;
                _phaseEnds = Time.time + _cfg.TelegraphSeconds;
                SpriteRenderer body = _owner.Body;
                if (body == null) return;
                Color baseColor = _owner.Definition.Tint;
                body.transform.DOComplete();
                body.transform.localScale = _visualScale;
                body.transform.DOShakePosition(_cfg.TelegraphSeconds, 0.18f, 35, 90f, false, true).SetLink(_owner.gameObject);
                DOTween.To(() => body.color, c => body.color = c, _cfg.TelegraphColor, _cfg.TelegraphSeconds * 0.5f)
                    .SetLoops(2, LoopType.Yoyo).SetTarget(body).SetLink(_owner.gameObject)
                    .OnKill(() => { if (body != null) body.color = baseColor; });
            }

            private void Shatter()
            {
                _phase = Phase.Shattered;
                SetAssembled(false);
                _volleysLeft = _cfg.Volleys + (Enraged ? _cfg.EnrageExtraVolleys : 0);
                _nextVolley = Time.time;
                float distance = _cfg.EdgeOffset * 2f;
                _travelSeconds = distance / Mathf.Max(1f, ShardSpeed) + 0.15f;
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.BurstShake);
            }

            private void Reassemble(int side, float y)
            {
                _side = side;
                float x = _anchor.x + side * _cfg.EdgeOffset;
                // Never reassemble on top of the player.
                Transform target = _owner.Target;
                if (target != null && Mathf.Abs(target.position.x - x) < 2.2f && Mathf.Abs(target.position.y - y) < 2f)
                {
                    float lo = _anchor.y - _cfg.LaneHalfHeight + 0.6f, hi = _anchor.y + _cfg.LaneHalfHeight - 0.6f;
                    y = target.position.y > _anchor.y ? Mathf.Max(lo, target.position.y - 2.6f) : Mathf.Min(hi, target.position.y + 2.6f);
                }
                Vector2 p = new Vector2(x, y);
                if (_body != null) _body.position = p;
                _owner.transform.position = p;
                SetAssembled(true);
                _phase = Phase.Rest;
                _phaseEnds = Time.time + _cfg.RestSeconds * (Enraged ? _cfg.EnrageRestScale : 1f);

                Transform visual = _owner.Body != null ? _owner.Body.transform : _owner.transform;
                visual.DOKill();
                visual.localScale = _visualScale * 0.2f;
                visual.DOScale(_visualScale, 0.35f).SetEase(Ease.OutBack).SetLink(_owner.gameObject);
            }

            private void SetAssembled(bool on)
            {
                if (_owner.Body != null) _owner.Body.enabled = on;
                foreach (Collider2D c in _colliders) if (c != null) c.enabled = on;
            }

            // ---------------------------------------------------------- shards

            /// <summary>One column of cubes across the room, with a random gap of free lanes.</summary>
            private void FireVolley()
            {
                if (_cfg.ShardPrefab == null || _cfg.ShardData == null) return;
                int lanes = Mathf.Max(2, Mathf.FloorToInt(_cfg.LaneHalfHeight * 2f / _cfg.LaneSpacing) + 1);
                int gapStart = Random.Range(0, lanes - _cfg.GapLanes + 1);
                Vector2 dir = new Vector2(-_side, 0f);
                float x = _anchor.x + _side * (_cfg.EdgeOffset + 0.4f);
                for (int i = 0; i < lanes; i++)
                {
                    if (i >= gapStart && i < gapStart + _cfg.GapLanes) continue;
                    float y = _anchor.y - _cfg.LaneHalfHeight + i * _cfg.LaneSpacing;
                    Projectile shard = Object.Instantiate(_cfg.ShardPrefab);
                    shard.Launch(_cfg.ShardData, new Vector2(x + Random.Range(-0.3f, 0.3f), y), dir, Faction.Enemy, _owner.gameObject, 1f, null);
                    var rb = shard.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = dir * ShardSpeed;
                    shard.transform.DORotate(new Vector3(0f, 0f, 360f * -_side), 0.6f, RotateMode.FastBeyond360)
                        .SetLoops(-1).SetEase(Ease.Linear).SetLink(shard.gameObject);
                }
            }
        }
    }
}
