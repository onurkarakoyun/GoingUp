using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Input;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Melee attack: 3-hit sword combo aimed with the mouse (free aim toward the cursor) or the
    /// arrow keys (4 directions). The swing arc damages enemies once per strike and cuts enemy
    /// projectiles out of the air. Attack Speed scales all timings; Damage scales the hits.
    /// Mouse attacks are ignored over interactables (mini-game consoles), as before.
    /// </summary>
    public sealed class PlayerSword : MonoBehaviour
    {
        private enum Phase { Idle, Windup, Active, Recovery }

        [SerializeField] private InputReaderSO input;
        [SerializeField] private PlayerStatsSO stats;
        [SerializeField] private SwordComboSO combo;
        [SerializeField] private Camera aimCamera;

        [Tooltip("Mouse attacks are ignored while the cursor is over colliders on these layers.")]
        [SerializeField] private LayerMask pointerBlockMask;

        [Header("Visuals")]
        [SerializeField] private Transform swordPivot;
        [SerializeField] private Transform swordBlade;
        [SerializeField] private SpriteRenderer swordRenderer;
        [SerializeField] private SpriteRenderer slashRenderer;
        [SerializeField] private SpriteRenderer thrustRenderer;
        [SerializeField] private Color slashColor = new Color(1f, 0.96f, 0.88f, 0.55f);
        [Tooltip("Sword angle relative to the facing while not attacking.")]
        [SerializeField] private float restAngle = -115f;
        [SerializeField] private int frontOrder = 11;
        [SerializeField] private int backOrder = 9;

        [Header("Feedback")]
        [SerializeField] private SoundCue swingSound;
        [SerializeField] private SoundCue parrySound;
        [SerializeField] private CameraShakeChannelSO cameraShake;
        [SerializeField] private CameraShakeRequest finisherShake = new CameraShakeRequest(0.12f, 0.12f);

        private PlayerStatManager _statManager;
        private PlayerMotor2D _motor;
        private Phase _phase = Phase.Idle;
        private int _step;
        private float _phaseEnds;
        private float _comboExpires;
        private bool _queued;
        private bool _pressedLast;
        private Vector2 _aim = Vector2.down;
        private SwordStrike _strike;
        private float _timeScale = 1f;
        private readonly HashSet<IDamageable> _hitThisStrike = new HashSet<IDamageable>();
        private readonly List<Collider2D> _overlaps = new List<Collider2D>();
        private ContactFilter2D _filter;
        private Vector3 _bladeRest;
        private Tween _swingTween;

        /// <summary>Where the player is facing: the attack aim while attacking, else movement.</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;
        public bool IsAttacking => _phase != Phase.Idle;
        public int ComboStep => _step;

        private float AttackRate => _statManager != null ? _statManager.AttackRate : stats.AttackRate;
        private float DamageMultiplier => _statManager != null ? _statManager.DamageMultiplier : stats.DamageMultiplier;

        private void Awake()
        {
            _statManager = GetComponent<PlayerStatManager>();
            _motor = GetComponent<PlayerMotor2D>();
            if (aimCamera == null) aimCamera = Camera.main;
            _filter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
            if (swordBlade != null) _bladeRest = swordBlade.localPosition;
            if (slashRenderer != null) slashRenderer.enabled = false;
            if (thrustRenderer != null) thrustRenderer.enabled = false;
        }

        private void OnEnable() => input.EnableGameplay();

        private void OnDisable()
        {
            if (_motor != null) _motor.MoveSpeedScale = 1f;
            _phase = Phase.Idle;
        }

        private void Update()
        {
            bool pressed = TryGetAttackDirection(out Vector2 direction);
            bool newPress = pressed && !_pressedLast;
            _pressedLast = pressed;

            if (_phase == Phase.Idle)
            {
                if (_motor != null && _motor.LastMoveDirection.sqrMagnitude > 0.01f) Facing = _motor.LastMoveDirection;
                if (pressed)
                {
                    if (Time.time > _comboExpires) _step = 0;
                    BeginStrike(direction);
                }
                UpdateRestPose();
                return;
            }

            // Buffer the next strike: a fresh press, or holding the button through recovery.
            if (newPress || (pressed && _phase == Phase.Recovery)) _queued = true;
            if (pressed) _aim = direction;

            if (_phase == Phase.Active) SweepHits();
            if (Time.time < _phaseEnds) return;

            switch (_phase)
            {
                case Phase.Windup:
                    EnterPhase(Phase.Active, _strike.Active);
                    SweepHits();
                    break;
                case Phase.Active:
                    EnterPhase(Phase.Recovery, _strike.Recovery);
                    break;
                case Phase.Recovery:
                    FinishStrike();
                    if (_queued && _step < combo.Strikes.Length)
                    {
                        BeginStrike(pressed ? direction : _aim);
                    }
                    else
                    {
                        if (_step >= combo.Strikes.Length) _step = 0;
                        _comboExpires = Time.time + combo.ComboWindow;
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ strike flow

        private void BeginStrike(Vector2 direction)
        {
            _strike = combo.Strikes[_step];
            _step++;
            _queued = false;
            _aim = direction;
            Facing = direction;
            _timeScale = Mathf.Max(0.1f, stats.AttackRate / AttackRate); // faster attack speed = shorter timings
            _hitThisStrike.Clear();
            if (_motor != null) _motor.MoveSpeedScale = _strike.MoveSpeedScale;
            EnterPhase(Phase.Windup, _strike.Windup);
            PlaySwingVisual();
            swingSound.Play();

            if (_strike.LungeSpeed > 0f && _motor != null && !_motor.IsDashing)
            {
                _motor.Dash(direction * _strike.LungeSpeed, _strike.LungeSeconds);
            }
        }

        private void EnterPhase(Phase phase, float baseSeconds)
        {
            _phase = phase;
            _phaseEnds = Time.time + baseSeconds * _timeScale;
        }

        private void FinishStrike()
        {
            _phase = Phase.Idle;
            if (_motor != null) _motor.MoveSpeedScale = 1f;
        }

        // ------------------------------------------------------------------ hits + parry

        private void SweepHits()
        {
            Vector2 origin = transform.position;
            int count = Physics2D.OverlapCircle(origin, _strike.Range, _filter, _overlaps);
            float halfArc = _strike.ArcDegrees * 0.5f;
            bool landed = false;

            for (int i = 0; i < count; i++)
            {
                Collider2D other = _overlaps[i];
                if (other == null || other.attachedRigidbody != null && other.attachedRigidbody.gameObject == gameObject) continue;

                Vector2 point = other.ClosestPoint(origin);
                Vector2 to = point - origin;
                bool inArc = to.magnitude <= combo.PointBlankRadius || Vector2.Angle(_aim, to) <= halfArc;
                if (!inArc) continue;

                // Enemy projectile: cut it.
                var projectile = other.GetComponent<Projectile>();
                if (projectile != null)
                {
                    if (projectile.IsActive && projectile.Faction != Faction.Player)
                    {
                        projectile.Cancel();
                        parrySound.Play();
                    }
                    continue;
                }

                IDamageable target = FindDamageable(other);
                if (target == null || target.Faction == Faction.Player || _hitThisStrike.Contains(target)) continue;
                _hitThisStrike.Add(target);

                Vector2 knockDir = to.sqrMagnitude > 0.0001f ? to.normalized : _aim;
                target.TakeDamage(new DamageInfo(_strike.Damage * DamageMultiplier, knockDir, _strike.Knockback,
                                                 point, Faction.Player, gameObject));
                landed = true;
            }

            if (landed && _strike.Thrust && cameraShake != null) cameraShake.Raise(finisherShake);
        }

        private static IDamageable FindDamageable(Collider2D other)
        {
            if (other.TryGetComponent(out IDamageable direct)) return direct;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null && body.TryGetComponent(out IDamageable viaBody) ? viaBody : null;
        }

        // ------------------------------------------------------------------ input

        private bool TryGetAttackDirection(out Vector2 direction)
        {
            Vector2 keys = input.ShootDirection;
            if (keys.sqrMagnitude > 0.25f)
            {
                direction = Mathf.Abs(keys.x) >= Mathf.Abs(keys.y)
                    ? new Vector2(Mathf.Sign(keys.x), 0f)
                    : new Vector2(0f, Mathf.Sign(keys.y));
                return true;
            }

            direction = Vector2.zero;
            if (!input.FireHeld) return false;
            if (aimCamera == null) aimCamera = Camera.main;
            if (aimCamera == null) return false;

            Vector2 pointer = aimCamera.ScreenToWorldPoint(input.PointerScreenPosition);
            if (pointerBlockMask.value != 0 && Physics2D.OverlapPoint(pointer, pointerBlockMask) != null) return false;

            Vector2 to = pointer - (Vector2)transform.position;
            if (to.sqrMagnitude < 0.0001f) return false;
            direction = to.normalized;
            return true;
        }

        // ------------------------------------------------------------------ visuals

        private static float AngleOf(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

        private void UpdateRestPose()
        {
            if (swordPivot == null) return;
            float facing = AngleOf(Facing);
            // Lower the blade on the side the player faces.
            float side = Facing.x < -0.1f ? -1f : 1f;
            swordPivot.localRotation = Quaternion.Euler(0f, 0f, facing + restAngle * side * (Mathf.Abs(Facing.y) > 0.7f ? 0.6f : 1f));
            SetSwordOrder(Facing);
        }

        private void PlaySwingVisual()
        {
            if (swordPivot == null) return;
            float aim = AngleOf(_aim);
            float total = (_strike.Windup + _strike.Active) * _timeScale;
            _swingTween?.Kill();
            if (swordBlade != null) swordBlade.localPosition = _bladeRest;
            SetSwordOrder(_aim);

            if (_strike.Thrust)
            {
                swordPivot.localRotation = Quaternion.Euler(0f, 0f, aim);
                _swingTween = DOTween.Sequence()
                    .Append(swordBlade.DOLocalMove(_bladeRest - Vector3.right * 0.15f, _strike.Windup * _timeScale))
                    .Append(swordBlade.DOLocalMove(_bladeRest + Vector3.right * _strike.ThrustReach, _strike.Active * _timeScale).SetEase(Ease.OutExpo))
                    .Append(swordBlade.DOLocalMove(_bladeRest, _strike.Recovery * _timeScale).SetEase(Ease.InQuad))
                    .SetLink(gameObject);
                FlashTrail(thrustRenderer, aim, _strike.Range, total + 0.06f);
            }
            else
            {
                float from = aim + _strike.SwingFrom, to = aim + _strike.SwingTo;
                swordPivot.localRotation = Quaternion.Euler(0f, 0f, from);
                _swingTween = DOTween.To(() => from, a => swordPivot.localRotation = Quaternion.Euler(0f, 0f, a), to, total)
                    .SetEase(Ease.OutCubic).SetLink(gameObject);
                // Mirror the crescent for back-slashes so the trail follows the blade.
                FlashTrail(slashRenderer, aim, _strike.Range, total + 0.08f, _strike.SwingTo > _strike.SwingFrom);
            }
        }

        private void FlashTrail(SpriteRenderer trail, float angle, float range, float duration, bool mirror = false)
        {
            if (trail == null) return;
            trail.DOKill();
            trail.enabled = true;
            trail.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            trail.transform.localScale = new Vector3(range, mirror ? -range : range, 1f);
            trail.color = slashColor;
            DOTween.To(() => trail.color, c => trail.color = c, new Color(slashColor.r, slashColor.g, slashColor.b, 0f), duration)
                .SetEase(Ease.InQuad).SetTarget(trail).SetLink(gameObject)
                .OnComplete(() => trail.enabled = false);
        }

        private void SetSwordOrder(Vector2 dir)
        {
            if (swordRenderer != null) swordRenderer.sortingOrder = dir.y > 0.35f ? backOrder : frontOrder;
        }
    }
}
