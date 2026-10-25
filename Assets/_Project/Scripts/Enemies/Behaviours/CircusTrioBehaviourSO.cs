using DG.Tweening;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Karl, Eurl &amp; Hawnk (mini-boss). Eurl, the muscle, belly-slides and bounces off walls;
    /// Karl, the brains, juggles balls at the player; Hawnk honks a shockwave that pushes the player
    /// away and patches the trio up (emotional support). Below half health everything gets meaner.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Circus Trio", fileName = "Behaviour_CircusTrio")]
    public sealed class CircusTrioBehaviourSO : EnemyBehaviourSO
    {
        [Header("Flow")]
        [Min(0f)] public float IntroDelay = 1.2f;
        [Min(0f)] public float RecoverSeconds = 0.8f;
        [Range(0f, 1f)] public float ChaseSpeedScale = 0.45f;

        [Header("Eurl: belly slide")]
        [Min(0f)] public float SlideTelegraph = 0.7f;
        [Min(0f)] public float SlideSpeed = 12f;
        [Min(0)] public int SlideBounces = 3;
        [Min(0.1f)] public float MaxSlideSeconds = 3.5f;
        public Color SlideColor = new Color(1f, 0.35f, 0.3f);

        [Header("Karl: juggling balls")]
        [Min(1)] public int JuggleVolleys = 3;
        [Min(1)] public int BallsPerVolley = 5;
        [Min(0f)] public float JuggleSpread = 50f;
        [Min(0.05f)] public float VolleyInterval = 0.4f;

        [Header("Hawnk: honk")]
        [Min(0f)] public float HonkTelegraph = 0.6f;
        [Min(0.1f)] public float HonkRadius = 3.2f;
        [Min(0f)] public float HonkDamage = 6f;
        [Min(0f)] public float HonkKnockback = 14f;
        [Range(0f, 0.5f)] public float HonkHealFraction = 0.04f;
        public Color HonkColor = new Color(1f, 0.85f, 0.3f, 0.6f);

        [Header("Enrage")]
        [Range(0f, 1f)] public float EnrageHealthFraction = 0.5f;
        [Min(0)] public int EnrageExtraBounces = 2;
        [Min(0)] public int EnrageExtraVolleys = 1;

        [Header("Feedback")]
        [Tooltip("Soft white disc for the honk shockwave.")]
        public Sprite MarkerSprite;
        public Material MarkerMaterial;
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest BounceShake = new CameraShakeRequest(0.15f, 0.2f);
        public CameraShakeRequest HonkShake = new CameraShakeRequest(0.2f, 0.25f);

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private enum Phase { Intro, SlideTelegraph, Slide, Juggle, HonkTelegraph, Recover }
        private enum Attack { Slide, Juggle, Honk }

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly CircusTrioBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private Phase _phase = Phase.Intro;
            private Attack _next = Attack.Slide;
            private float _phaseEnds;
            private Vector2 _slideDir;
            private int _bouncesLeft;
            private int _volleysLeft;
            private float _nextVolley;

            public Runtime(CircusTrioBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _phaseEnds = Time.time + cfg.IntroDelay;
            }

            private bool Enraged => _owner.Health != null && _owner.Health.Current <= _owner.Health.Max * _cfg.EnrageHealthFraction;

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                switch (_phase)
                {
                    case Phase.Intro:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) StartNext(target);
                        break;

                    case Phase.SlideTelegraph:
                        _owner.Motor.Stop();
                        if (target != null) _slideDir = ((Vector2)target.position - _owner.Motor.Position).normalized;
                        if (Time.time >= _phaseEnds)
                        {
                            _phase = Phase.Slide;
                            _phaseEnds = Time.time + _cfg.MaxSlideSeconds;
                            _owner.Motor.BeginDash(_slideDir * _cfg.SlideSpeed);
                        }
                        break;

                    case Phase.Slide:
                        if (Time.time >= _phaseEnds) EndSlide();
                        break;

                    case Phase.Juggle:
                        _owner.Motor.Stop();
                        if (_volleysLeft > 0 && Time.time >= _nextVolley && target != null)
                        {
                            Volley(target);
                            _volleysLeft--;
                            _nextVolley = Time.time + _cfg.VolleyInterval;
                        }
                        if (_volleysLeft <= 0 && Time.time >= _nextVolley) Recover();
                        break;

                    case Phase.HonkTelegraph:
                        _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) Honk();
                        break;

                    case Phase.Recover:
                        if (target != null) _owner.Motor.MoveToward(target.position, _cfg.ChaseSpeedScale);
                        else _owner.Motor.Stop();
                        if (Time.time >= _phaseEnds) StartNext(target);
                        break;
                }
            }

            private void StartNext(Transform target)
            {
                Attack attack = _next;
                _next = (Attack)(((int)_next + 1) % 3);
                switch (attack)
                {
                    case Attack.Slide:
                        _phase = Phase.SlideTelegraph;
                        _phaseEnds = Time.time + _cfg.SlideTelegraph;
                        _bouncesLeft = _cfg.SlideBounces + (Enraged ? _cfg.EnrageExtraBounces : 0);
                        if (_owner.Body != null)
                        {
                            _owner.Body.transform.DOComplete();
                            _owner.Body.transform.DOShakePosition(_cfg.SlideTelegraph, 0.12f, 30, 90f, false, true).SetLink(_owner.gameObject);
                        }
                        BossFx.Flash(_owner, _cfg.SlideColor, _cfg.SlideTelegraph);
                        break;

                    case Attack.Juggle:
                        _phase = Phase.Juggle;
                        _volleysLeft = _cfg.JuggleVolleys + (Enraged ? _cfg.EnrageExtraVolleys : 0);
                        _nextVolley = Time.time + 0.3f;
                        break;

                    case Attack.Honk:
                        _phase = Phase.HonkTelegraph;
                        _phaseEnds = Time.time + _cfg.HonkTelegraph;
                        if (_owner.Body != null)
                        {
                            _owner.Body.transform.DOComplete();
                            _owner.Body.transform.DOPunchScale(new Vector3(0.15f, -0.1f, 0f), _cfg.HonkTelegraph, 3, 0.5f).SetLink(_owner.gameObject);
                        }
                        break;
                }
            }

            private void Volley(Transform target)
            {
                if (_owner.Launcher == null) return;
                Vector2 aim = ((Vector2)target.position - _owner.Motor.Position).normalized;
                int n = Mathf.Max(1, _cfg.BallsPerVolley);
                // Alternate volleys sweep a little left/right so standing still is never safe.
                float sweep = (_volleysLeft % 2 == 0 ? 1f : -1f) * _cfg.JuggleSpread * 0.15f;
                float start = -_cfg.JuggleSpread * 0.5f + sweep;
                float step = n > 1 ? _cfg.JuggleSpread / (n - 1) : 0f;
                for (int i = 0; i < n; i++) _owner.Launcher.Fire(Quaternion.Euler(0f, 0f, start + step * i) * aim);
                if (_owner.Body != null) _owner.Body.transform.DOPunchScale(new Vector3(0f, 0.12f, 0f), 0.2f, 3, 0.5f).SetLink(_owner.gameObject);
            }

            private void Honk()
            {
                Vector2 at = _owner.Motor.Position;
                BossFx.Shockwave(_owner, _cfg.MarkerSprite, at, _cfg.HonkRadius, _cfg.HonkColor, _cfg.MarkerMaterial);
                BossFx.HitTarget(_owner, at, _cfg.HonkRadius, _cfg.HonkDamage, _cfg.HonkKnockback);
                if (_owner.Health != null) _owner.Health.Heal(_owner.Health.Max * _cfg.HonkHealFraction);
                if (_cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.HonkShake);
                Recover();
            }

            private void EndSlide()
            {
                _owner.Motor.EndDash();
                Recover();
            }

            private void Recover()
            {
                _phase = Phase.Recover;
                _phaseEnds = Time.time + _cfg.RecoverSeconds;
            }

            public void OnStunned()
            {
                if (_phase == Phase.Slide) _owner.Motor.EndDash();
                Recover();
            }

            public void OnCollision(Collision2D collision)
            {
                if (_phase != Phase.Slide) return;
                // Walls and the player both bounce him (otherwise he pins the player against a wall).
                bool hitWall = (_owner.Motor.ObstacleMask.value & (1 << collision.gameObject.layer)) != 0;
                if (hitWall && _cfg.CameraShake != null) _cfg.CameraShake.Raise(_cfg.BounceShake);
                if (_bouncesLeft-- <= 0) { EndSlide(); return; }
                // Bounce: reflect off the wall and keep sliding.
                Vector2 normal = collision.contactCount > 0 ? collision.GetContact(0).normal : -_slideDir;
                _slideDir = Vector2.Reflect(_slideDir, normal).normalized;
                _owner.Motor.BeginDash(_slideDir * _cfg.SlideSpeed);
            }
        }
    }
}
