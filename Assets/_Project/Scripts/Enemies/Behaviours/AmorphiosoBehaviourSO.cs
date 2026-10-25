using DG.Tweening;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Amorphioso, the shapeshifting strongman (circus end boss). Cycles an arm slam on a marked
    /// spot and a goo dive (sinks into his slime puddle, rises under the player), and after every
    /// attack he shows off: he poses for the absent crowd and takes double damage. Untouchable while
    /// submerged. Below half health he slams twice and poses for less time.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Amorphioso", fileName = "Behaviour_Amorphioso")]
    public sealed class AmorphiosoBehaviourSO : EnemyBehaviourSO
    {
        [Header("Flow")]
        [Min(0f)] public float IntroDelay = 1.5f;
        [Range(0f, 1f)] public float ChaseSpeedScale = 0.4f;
        [Min(0f)] public float RecoverSeconds = 0.5f;

        [Header("Show-off (vulnerable)")]
        [Min(0f)] public float ShowOffSeconds = 2.2f;
        [Min(1f)] public float ShowOffDamageScale = 2f;
        public Color ShowOffColor = new Color(1f, 0.9f, 0.55f);

        [Header("Arm slam")]
        [Min(1)] public int Slams = 1;
        [Min(0f)] public float SlamTelegraph = 0.75f;
        [Min(0.1f)] public float SlamRadius = 1.7f;
        [Min(0f)] public float SlamDamage = 22f;
        [Min(0f)] public float SlamKnockback = 12f;
        [Min(3)] public int SlamRingBullets = 12;
        public Color SlamMarkerColor = new Color(1f, 0.2f, 0.1f, 0.6f);

        [Header("Goo dive")]
        [Min(0f)] public float SinkSeconds = 0.45f;
        [Min(0f)] public float HuntSeconds = 1.4f;
        [Tooltip("The puddle chases the player at this speed while he is under.")]
        [Min(0f)] public float PuddleSpeed = 4.5f;
        [Min(0f)] public float RiseTelegraph = 0.55f;
        [Min(0.1f)] public float RiseRadius = 1.4f;
        [Min(0f)] public float RiseDamage = 20f;
        [Min(0f)] public float RiseKnockback = 14f;
        [Min(3)] public int RiseRingBullets = 16;
        public Color PuddleColor = new Color(1f, 0.97f, 0.82f, 1f);

        [Header("Enrage")]
        [Range(0f, 1f)] public float EnrageHealthFraction = 0.5f;
        [Min(0)] public int EnrageExtraSlams = 1;
        [Range(0.2f, 1f)] public float EnrageShowOffScale = 0.6f;

        [Header("Feedback")]
        [Tooltip("Soft white disc for slam markers, the goo puddle and shockwaves.")]
        public Sprite MarkerSprite;
        public Material MarkerMaterial;
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest SlamShake = new CameraShakeRequest(0.3f, 0.35f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Intro, SlamTelegraph, Sink, Hunt, RiseTelegraph, ShowOff, Recover }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly AmorphiosoBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly DamageScale _damage = new DamageScale();
            private Phase _phase = Phase.Intro;
            private bool _diveNext;
            private float _phaseEnds;
            private int _slamsLeft;
            private Vector2 _slamAt;
            private SpriteRenderer _marker;
            private Vector3 _baseScale = Vector3.one;

            public Runtime(AmorphiosoBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _phaseEnds = Time.time + cfg.IntroDelay;
                if (owner.Health != null) owner.Health.AddModifier(_damage);
                if (owner.Body != null) _baseScale = owner.Body.transform.localScale;
                owner.Died += _ => ClearMarker();
            }

            private bool Enraged => _owner.Health != null && _owner.Health.Current <= _owner.Health.Max * _cfg.EnrageHealthFraction;
            private Transform BodyT => _owner.Body != null ? _owner.Body.transform : _owner.transform;

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                switch (_phase)
                {
                    case Phase.Intro:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) StartAttack(target);
                        break;

                    case Phase.SlamTelegraph:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) Slam(target);
                        break;

                    case Phase.Sink:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) BeginHunt();
                        break;

                    case Phase.Hunt:
                        // Only the puddle moves; it slides toward the player, then commits.
                        if (target != null && _marker != null)
                        {
                            Vector2 p = Vector2.MoveTowards(_marker.transform.position, target.position, _cfg.PuddleSpeed * dt);
                            _marker.transform.position = p;
                        }
                        if (Time.time >= _phaseEnds) BeginRiseTelegraph();
                        break;

                    case Phase.RiseTelegraph:
                        if (Time.time >= _phaseEnds) Rise();
                        break;

                    case Phase.ShowOff:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) EndShowOff();
                        break;

                    case Phase.Recover:
                        if (target != null) _owner.Motor.MoveToward(target.position, _cfg.ChaseSpeedScale);
                        else _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) StartAttack(target);
                        break;
                }
            }

            private void StartAttack(Transform target)
            {
                bool dive = _diveNext;
                _diveNext = !_diveNext;
                if (dive) BeginSink();
                else
                {
                    _slamsLeft = _cfg.Slams + (Enraged ? _cfg.EnrageExtraSlams : 0);
                    BeginSlamTelegraph(target);
                }
            }

            // ---------------------------------------------------------------- slam

            private void BeginSlamTelegraph(Transform target)
            {
                _phase = Phase.SlamTelegraph;
                _phaseEnds = Time.time + _cfg.SlamTelegraph;
                _slamAt = target != null ? (Vector2)target.position : _owner.Motor.Position;
                ClearMarker();
                _marker = BossFx.Marker(_owner, _cfg.MarkerSprite, _slamAt, _cfg.SlamRadius, _cfg.SlamMarkerColor, _cfg.MarkerMaterial);
                Vector3 full = _marker.transform.localScale;
                _marker.transform.localScale = full * 0.3f;
                _marker.transform.DOScale(full, _cfg.SlamTelegraph).SetEase(Ease.InQuad).SetLink(_marker.gameObject);
                // Wind the arm back: stretch toward the spot.
                BodyT.DOComplete();
                BodyT.DOPunchScale(new Vector3(0.25f, -0.15f, 0f), _cfg.SlamTelegraph, 2, 0.4f).SetLink(_owner.gameObject);
            }

            private void Slam(Transform target)
            {
                ClearMarker();
                BossFx.Shockwave(_owner, _cfg.MarkerSprite, _slamAt, _cfg.SlamRadius, new Color(1f, 0.95f, 0.8f, 0.7f), _cfg.MarkerMaterial);
                BossFx.HitTarget(_owner, _slamAt, _cfg.SlamRadius, _cfg.SlamDamage, _cfg.SlamKnockback);
                Ring(_cfg.SlamRingBullets, 0f);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.SlamShake);

                if (--_slamsLeft > 0) BeginSlamTelegraph(target);
                else BeginShowOff();
            }

            // ---------------------------------------------------------------- goo dive

            private void BeginSink()
            {
                _phase = Phase.Sink;
                _phaseEnds = Time.time + _cfg.SinkSeconds;
                _damage.Scale = 0f; // under the goo nothing reaches him
                BodyT.DOKill();
                BodyT.DOScale(new Vector3(_baseScale.x * 1.4f, _baseScale.y * 0.05f, 1f), _cfg.SinkSeconds).SetEase(Ease.InBack).SetLink(_owner.gameObject);
            }

            private void BeginHunt()
            {
                _phase = Phase.Hunt;
                _phaseEnds = Time.time + _cfg.HuntSeconds;
                if (_owner.Body != null) _owner.Body.enabled = false;
                SetSolid(false); // no invisible contact damage where he sank
                ClearMarker();
                _marker = BossFx.Marker(_owner, _cfg.MarkerSprite, _owner.Motor.Position, _cfg.RiseRadius * 0.8f, _cfg.PuddleColor, _cfg.MarkerMaterial);
            }

            private void BeginRiseTelegraph()
            {
                _phase = Phase.RiseTelegraph;
                _phaseEnds = Time.time + _cfg.RiseTelegraph;
                if (_marker == null) return;
                _marker.transform.DOScale(BossFx.MarkerScale(_marker, _cfg.RiseRadius), _cfg.RiseTelegraph).SetLink(_marker.gameObject);
                _marker.transform.DOShakePosition(_cfg.RiseTelegraph, 0.06f, 25, 90f, false, false).SetLink(_marker.gameObject);
            }

            private void Rise()
            {
                Vector2 at = _marker != null ? (Vector2)_marker.transform.position : _owner.Motor.Position;
                ClearMarker();
                if (_owner.TryGetComponent(out Rigidbody2D rb)) rb.position = at;
                _owner.transform.position = at;
                if (_owner.Body != null) _owner.Body.enabled = true;
                SetSolid(true);
                BodyT.DOKill();
                BodyT.localScale = new Vector3(_baseScale.x * 0.6f, _baseScale.y * 1.4f, 1f);
                BodyT.DOScale(_baseScale, 0.35f).SetEase(Ease.OutBack).SetLink(_owner.gameObject);
                _damage.Scale = 1f;

                BossFx.Shockwave(_owner, _cfg.MarkerSprite, at, _cfg.RiseRadius, _cfg.PuddleColor, _cfg.MarkerMaterial);
                BossFx.HitTarget(_owner, at, _cfg.RiseRadius, _cfg.RiseDamage, _cfg.RiseKnockback);
                Ring(_cfg.RiseRingBullets, Random.Range(0f, 30f));
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.SlamShake);
                BeginShowOff();
            }

            // ---------------------------------------------------------------- show-off

            private void BeginShowOff()
            {
                _phase = Phase.ShowOff;
                float seconds = _cfg.ShowOffSeconds * (Enraged ? _cfg.EnrageShowOffScale : 1f);
                _phaseEnds = Time.time + seconds;
                _damage.Scale = _cfg.ShowOffDamageScale;
                // Flex: slow proud bounces with a golden glow.
                BodyT.DOKill();
                BodyT.localScale = _baseScale;
                BodyT.DOScale(new Vector3(_baseScale.x * 1.12f, _baseScale.y * 0.94f, 1f), 0.35f)
                    .SetLoops(Mathf.Max(2, Mathf.RoundToInt(seconds / 0.35f)), LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(_owner.gameObject);
                SpriteRenderer body = _owner.Body;
                if (body != null)
                {
                    Color baseColor = _owner.Definition.Tint;
                    DOTween.To(() => body.color, c => body.color = c, _cfg.ShowOffColor, 0.35f)
                        .SetLoops(Mathf.Max(2, Mathf.RoundToInt(seconds / 0.35f)), LoopType.Yoyo).SetTarget(body).SetLink(_owner.gameObject)
                        .OnKill(() => { if (body != null) body.color = baseColor; });
                }
            }

            private void EndShowOff()
            {
                _damage.Scale = 1f;
                BodyT.DOKill();
                BodyT.localScale = _baseScale;
                if (_owner.Body != null) DOTween.Kill(_owner.Body);
                _phase = Phase.Recover;
                _phaseEnds = Time.time + _cfg.RecoverSeconds;
            }

            // ---------------------------------------------------------------- helpers

            private void Ring(int bullets, float offset)
            {
                if (_owner.Launcher == null || bullets <= 0) return;
                float step = 360f / bullets;
                for (int i = 0; i < bullets; i++) _owner.Launcher.Fire(Quaternion.Euler(0f, 0f, offset + i * step) * Vector2.right);
            }

            private void SetSolid(bool on)
            {
                foreach (Collider2D c in _owner.GetComponents<Collider2D>()) c.enabled = on;
                if (_owner.Shadow != null) _owner.Shadow.enabled = on;
            }

            private void ClearMarker()
            {
                if (_marker != null) Object.Destroy(_marker.gameObject);
                _marker = null;
            }

            public void OnStunned()
            {
                // Stuns cut the wind-ups short but never strand him under the goo.
                if (_phase == Phase.Sink || _phase == Phase.Hunt || _phase == Phase.RiseTelegraph) return;
                if (_phase == Phase.SlamTelegraph) { ClearMarker(); BeginShowOff(); }
            }

            public void OnCollision(Collision2D collision) { }
        }
    }
}
