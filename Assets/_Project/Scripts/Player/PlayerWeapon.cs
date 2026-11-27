using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.Save;
using Elevator.Core.Timing;
using Elevator.Input;
using Elevator.Items;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// The player's weapon. Melee weapons run a combo of strikes (each strike damages enemies
    /// in its arc once and can cut enemy projectiles); ranged weapons fire projectiles while
    /// held. Aim: mouse = free aim toward the cursor, arrow keys = 4 directions. Attack Speed
    /// scales all timings / fire rate; Damage scales hits. Mouse attacks are ignored over
    /// interactables (mini-game consoles). The equipped weapon id is kept in the run state.
    /// </summary>
    public sealed class PlayerWeapon : MonoBehaviour
    {
        private enum Phase { Idle, Windup, Active, Recovery }

        [SerializeField] private InputReaderSO input;
        [SerializeField] private PlayerStatsSO stats;
        [SerializeField] private WeaponDatabaseSO database;
        [SerializeField] private RunStateSO runState;
        [SerializeField] private Camera aimCamera;

        [Tooltip("Mouse attacks are ignored while the cursor is over colliders on these layers.")]
        [SerializeField] private LayerMask pointerBlockMask;

        [Header("Visuals")]
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Transform weaponHolder;
        [SerializeField] private SpriteRenderer weaponRenderer;
        [SerializeField] private SpriteRenderer slashRenderer;
        [SerializeField] private SpriteRenderer thrustRenderer;
        [SerializeField] private int frontOrder = 11;
        [SerializeField] private int backOrder = 9;
        [Tooltip("The body's attack animation shows the strike: hide the held weapon and the slash / thrust trails.")]
        [SerializeField] private bool hideHeldWeapon;

        [Header("Ranged")]
        [SerializeField] private ProjectileLauncher launcher;

        [Header("Feedback")]
        [SerializeField] private SoundCue swingSound;
        [SerializeField] private SoundCue parrySound;
        [SerializeField] private SoundCue shootSound;
        [SerializeField] private CameraShakeChannelSO cameraShake;
        [SerializeField] private CameraShakeRequest finisherShake = new CameraShakeRequest(0.12f, 0.12f);
        [SerializeField, Range(0.05f, 1f)] private float parrySlowScale = 0.3f;
        [SerializeField, Min(0f)] private float parrySlowSeconds = 0.22f;
        [SerializeField] private GameObject parryVfx;
        [Tooltip("Sparks spawned where a strike lands, pointing along the hit.")]
        [SerializeField] private GameObject hitSparkPrefab;
        [Tooltip("How far the camera is kicked along the swing on the finisher.")]
        [SerializeField, Min(0f)] private float finisherKick = 0.22f;

        [Header("Synergies")]
        [SerializeField] private Material chainSparkMaterial;
        [SerializeField] private Color chainSparkColor = new Color(0.55f, 0.85f, 1f);
        [SerializeField, Min(0f)] private float chainSparkRange = 4.5f;
        [SerializeField, Range(0f, 2f)] private float chainSparkDamage = 0.6f;
        [SerializeField, Min(1)] private int chainSparkEvery = 3;
        [SerializeField, Min(1f)] private float heavyBlowsKnockback = 1.7f;
        [SerializeField] private WeaponHudChannelSO hudChannel;
        [Tooltip("Finisher trail size multiplier.")]
        [SerializeField, Min(1f)] private float finisherTrailScale = 1.3f;

        private PlayerStatManager _statManager;
        private PlayerMotor2D _motor;
        private WeaponDataSO _weapon;
        private Phase _phase = Phase.Idle;
        private int _step;
        private float _phaseEnds;
        private float _comboExpires;
        private float _nextShot;
        private bool _queued;
        private bool _pressedLast;
        private Vector2 _aim = Vector2.down;
        private Health _health;

        private bool AtFullHealth
        {
            get
            {
                if (_health == null) _health = GetComponent<Health>();
                return _health != null && _health.IsAlive && _health.Current >= _health.Max - 0.01f;
            }
        }
        private MeleeStrike _strike;
        private int _landedHits;
        private readonly Collider2D[] _chainHits = new Collider2D[16];
        private float _timeScale = 1f;
        private float _lastAttackTime = -10f;
        private readonly HashSet<IDamageable> _hitThisStrike = new HashSet<IDamageable>();
        private readonly List<Collider2D> _overlaps = new List<Collider2D>();
        private ContactFilter2D _filter;
        private Tween _swingTween;

        /// <summary>Where the player is facing: the aim while attacking, else movement.</summary>
        public Vector2 Facing { get; private set; } = Vector2.down;
        public WeaponDataSO Weapon => _weapon;
        public bool IsAttacking => _phase != Phase.Idle || Time.time - _lastAttackTime < 0.25f;
        public int ComboStep => _step;

        /// <summary>Last strike of the current combo.</summary>
        public bool IsFinisher => _weapon != null && _weapon.Strikes.Length > 1 && _step >= _weapon.Strikes.Length;

        /// <summary>Extra outgoing damage factor (debug cheats).</summary>
        public float ExtraDamageScale { get; set; } = 1f;

        /// <summary>Length of the strike that just started (wind-up + active + recovery), in seconds.</summary>
        public float LastStrikeSeconds { get; private set; }

        public event Action<WeaponDataSO> WeaponChanged;
        /// <summary>A strike started: (combo step 1-based, strikes in combo).</summary>
        public event Action<int, int> StrikeStarted;

        private float AttackRate => _statManager != null ? _statManager.AttackRate : stats.AttackRate;
        private float DamageMultiplier => (_statManager != null ? _statManager.DamageMultiplier : stats.DamageMultiplier) * ExtraDamageScale;

        private void Awake()
        {
            _statManager = GetComponent<PlayerStatManager>();
            _motor = GetComponent<PlayerMotor2D>();
            if (aimCamera == null) aimCamera = Camera.main;
            _filter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
            if (slashRenderer != null) slashRenderer.enabled = false;
            if (thrustRenderer != null) thrustRenderer.enabled = false;
            if (hideHeldWeapon && weaponRenderer != null) weaponRenderer.enabled = false;
        }

        private void Start()
        {
            if (_weapon != null) return;
            WeaponDataSO saved = runState != null && runState.HasActiveRun && database != null
                ? database.Find(runState.Data.WeaponId) : null;
            Equip(saved != null ? saved : database != null ? database.Default : null);
        }

        private void OnEnable() => input.EnableGameplay();

        private void OnDisable()
        {
            if (_motor != null) _motor.MoveSpeedScale = 1f;
            _phase = Phase.Idle;
        }

        // ------------------------------------------------------------------ equip

        public void Equip(WeaponDataSO weapon)
        {
            if (weapon == null) return;
            _weapon = weapon;
            _phase = Phase.Idle;
            _step = 0;
            _queued = false;
            if (_motor != null) _motor.MoveSpeedScale = 1f;
            _swingTween?.Kill();

            if (weaponRenderer != null)
            {
                weaponRenderer.sprite = weapon.HeldSprite;
                weaponRenderer.transform.localScale = Vector3.one * weapon.HeldScale;
            }
            if (weaponHolder != null) weaponHolder.localPosition = weapon.HeldOffset;
            if (launcher != null && (weapon.Kind == WeaponKind.Ranged || weapon.BeamAtFullHealth) && weapon.ProjectilePrefab != null)
            {
                launcher.Configure(weapon.ProjectilePrefab, weapon.ProjectileData, Faction.Player);
            }
            if (runState != null && runState.HasActiveRun) runState.Data.WeaponId = weapon.Id;

            if (weaponPivot != null)
            {
                weaponPivot.DOComplete();
                weaponPivot.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6, 0.5f).SetLink(gameObject);
            }
            WeaponChanged?.Invoke(weapon);
            RaiseHud(0f);
        }

        private void RaiseHud(float cooldown)
        {
            if (hudChannel == null || _weapon == null) return;
            hudChannel.Raise(new WeaponHudInfo(_weapon.Id, _weapon.DisplayName, _weapon.Icon != null ? _weapon.Icon : _weapon.HeldSprite,
                _weapon.Kind == WeaponKind.Ranged, _step, _weapon.Strikes.Length, cooldown));
        }

        // ------------------------------------------------------------------ update

        private void Update()
        {
            if (_weapon == null || GameTime.IsPaused) return;
            bool pressed = TryGetAttackDirection(out Vector2 direction);
            if (_motor != null && _motor.IsStunned) pressed = false; // held / stunned: no attacks

            if (_weapon.Kind == WeaponKind.Ranged)
            {
                UpdateRanged(pressed, direction);
                return;
            }

            bool newPress = pressed && !_pressedLast;
            _pressedLast = pressed;

            if (_phase == Phase.Idle)
            {
                if (_step > 0 && Time.time > _comboExpires)
                {
                    _step = 0; // combo window ran out
                    RaiseHud(0f);
                }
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
                    if (_queued && _step < _weapon.Strikes.Length)
                    {
                        BeginStrike(pressed ? direction : _aim);
                    }
                    else
                    {
                        if (_step >= _weapon.Strikes.Length)
                        {
                            _step = 0;
                            RaiseHud(0f);
                        }
                        _comboExpires = Time.time + _weapon.ComboWindow;
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------ ranged

        private void UpdateRanged(bool pressed, Vector2 direction)
        {
            if (pressed)
            {
                _aim = direction;
                Facing = direction;
                _lastAttackTime = Time.time;
                if (_motor != null) _motor.MoveSpeedScale = _weapon.MoveSpeedScaleWhileFiring;
                if (Time.time >= _nextShot && launcher != null)
                {
                    launcher.Fire(direction, DamageMultiplier);
                    // Juggler's Gloves: two extra side shots per stack, fanning wider each stack.
                    int extra = _statManager != null ? _statManager.CountEffect(ItemEffect.ExtraProjectiles) : 0;
                    for (int k = 1; k <= extra; k++)
                    {
                        launcher.Fire(Quaternion.Euler(0f, 0f, 12f * k) * direction, DamageMultiplier * 0.6f);
                        launcher.Fire(Quaternion.Euler(0f, 0f, -12f * k) * direction, DamageMultiplier * 0.6f);
                    }
                    shootSound.Play();
                    float rate = _weapon.ShotsPerSecond * AttackRate / Mathf.Max(0.1f, stats.AttackRate);
                    _nextShot = Time.time + 1f / Mathf.Max(0.1f, rate);
                    RaiseHud(1f / Mathf.Max(0.1f, rate));
                    if (weaponHolder != null)
                    {
                        weaponHolder.DOComplete();
                        weaponHolder.DOPunchPosition(Vector3.left * 0.12f, 0.12f, 4, 0.5f).SetLink(gameObject);
                    }
                }
            }
            else
            {
                if (_motor != null) _motor.MoveSpeedScale = 1f;
                if (Time.time - _lastAttackTime > 0.25f && _motor != null && _motor.LastMoveDirection.sqrMagnitude > 0.01f)
                {
                    Facing = _motor.LastMoveDirection;
                }
            }

            if (weaponPivot != null) weaponPivot.localRotation = Quaternion.Euler(0f, 0f, AngleOf(Facing));
            if (weaponRenderer != null)
            {
                weaponRenderer.flipY = Facing.x < -0.05f;
                weaponRenderer.sortingOrder = Facing.y > 0.35f ? backOrder : frontOrder;
            }
        }

        // ------------------------------------------------------------------ melee strike flow

        private void BeginStrike(Vector2 direction)
        {
            if (_weapon.Strikes.Length == 0) return;
            _strike = _weapon.Strikes[_step];
            _step++;
            _queued = false;
            _aim = direction;
            Facing = direction;
            _lastAttackTime = Time.time;
            _timeScale = Mathf.Max(0.1f, stats.AttackRate / AttackRate); // faster attack speed = shorter timings
            _hitThisStrike.Clear();
            if (_weapon.BeamAtFullHealth && launcher != null && launcher.IsConfigured && AtFullHealth)
                launcher.Fire(direction, DamageMultiplier);
            LastStrikeSeconds = (_strike.Windup + _strike.Active + _strike.Recovery) * _timeScale;
            if (_motor != null) _motor.MoveSpeedScale = _strike.MoveSpeedScale;
            EnterPhase(Phase.Windup, _strike.Windup);
            PlaySwingVisual();
            swingSound.Play();
            StrikeStarted?.Invoke(_step, _weapon.Strikes.Length);
            RaiseHud(0f);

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
            _lastAttackTime = Time.time;
            if (_motor != null) _motor.MoveSpeedScale = 1f;
        }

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
                bool inArc = to.magnitude <= _weapon.PointBlankRadius || Vector2.Angle(_aim, to) <= halfArc;
                if (!inArc) continue;

                var projectile = other.GetComponent<Projectile>();
                if (projectile != null)
                {
                    if (_weapon.CanParry && projectile.IsActive && projectile.Faction != Faction.Player)
                    {
                        if (parryVfx != null) Destroy(Instantiate(parryVfx, other.transform.position, Quaternion.identity), 1.5f);
                        projectile.Cancel();
                        parrySound.Play();
                        GameTime.SlowMotion(parrySlowScale, parrySlowSeconds);
                    }
                    continue;
                }

                IDamageable target = FindDamageable(other);
                if (target == null || target.Faction == Faction.Player || _hitThisStrike.Contains(target)) continue;
                _hitThisStrike.Add(target);

                Vector2 knockDir = to.sqrMagnitude > 0.0001f ? to.normalized : _aim;
                bool heavy = _statManager != null && _statManager.Has(SynergySpecial.HeavyBlows);
                float knock = _strike.Knockback * (heavy ? heavyBlowsKnockback : 1f);
                if (target.TakeDamage(new DamageInfo(_strike.Damage * DamageMultiplier, knockDir, knock,
                                                      point, Faction.Player, gameObject)))
                {
                    landed = true;
                    SpawnSpark(point, knockDir);
                    _landedHits++;
                    if (_statManager != null && _statManager.Has(SynergySpecial.ChainSpark) && _landedHits % chainSparkEvery == 0)
                    {
                        ChainSpark(point, target);
                    }
                }
            }

            if (!landed) return;
            // No hit-stop on regular hits: it read as the game stuttering. The finisher kicks the
            // camera along the swing instead.
            if (cameraShake != null)
            {
                if (IsFinisher) cameraShake.Raise(finisherShake.WithKick(_aim * finisherKick));
                else if (_strike.ShakeOnHit) cameraShake.Raise(finisherShake);
            }
        }

        private void SpawnSpark(Vector2 point, Vector2 direction)
        {
            if (hitSparkPrefab == null) return;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            GameObject vfx = Instantiate(hitSparkPrefab, point, Quaternion.Euler(0f, 0f, angle));
            Destroy(vfx, 1f);
        }

        /// <summary>Electric synergy: a bolt jumps from the hit enemy to the nearest other one.</summary>
        private void ChainSpark(Vector2 from, IDamageable source)
        {
            int count = Physics2D.OverlapCircle(from, chainSparkRange, _filter, _chainHits);
            IDamageable best = null;
            Vector2 bestPoint = from;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider2D c = _chainHits[i];
                if (c == null || c.GetComponent<Projectile>() != null) continue;
                IDamageable d = FindDamageable(c);
                if (d == null || d == source || d.Faction != Faction.Enemy || !d.IsAlive || _hitThisStrike.Contains(d)) continue;
                float dist = ((Vector2)c.transform.position - from).sqrMagnitude;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = d;
                    bestPoint = c.transform.position;
                }
            }
            if (best == null) return;
            Vector2 dir = (bestPoint - from).normalized;
            best.TakeDamage(new DamageInfo(_strike.Damage * DamageMultiplier * chainSparkDamage, dir, 2f, bestPoint, Faction.Player, gameObject));
            DrawBolt(from, bestPoint);
        }

        private void DrawBolt(Vector2 a, Vector2 b)
        {
            if (chainSparkMaterial == null) return;
            var go = new GameObject("ChainSpark");
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = chainSparkMaterial;
            lr.useWorldSpace = true;
            const int n = 8;
            lr.positionCount = n;
            Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                float jitter = i == 0 || i == n - 1 ? 0f : UnityEngine.Random.Range(-0.25f, 0.25f);
                lr.SetPosition(i, Vector2.Lerp(a, b, t) + normal * jitter);
            }
            lr.startWidth = 0.12f;
            lr.endWidth = 0.05f;
            lr.startColor = lr.endColor = chainSparkColor;
            lr.sortingOrder = 25;
            DOTween.To(() => 1f, v => { if (lr != null) lr.startColor = lr.endColor = new Color(chainSparkColor.r, chainSparkColor.g, chainSparkColor.b, v); }, 0f, 0.22f)
                .SetLink(go).OnComplete(() => Destroy(go));
        }

        private static IDamageable FindDamageable(Collider2D other)
        {
            if (other.TryGetComponent(out IDamageable direct)) return direct;
            if (other.transform.parent != null && other.transform.parent.TryGetComponent(out IDamageable parent)) return parent;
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
            if (weaponPivot == null) return;
            float facing = AngleOf(Facing);
            float side = Facing.x < -0.1f ? -1f : 1f;
            float rest = _weapon != null ? _weapon.RestAngle : -115f;
            weaponPivot.localRotation = Quaternion.Euler(0f, 0f, facing + rest * side * (Mathf.Abs(Facing.y) > 0.7f ? 0.6f : 1f));
            if (weaponRenderer != null) weaponRenderer.flipY = false;
            SetWeaponOrder(Facing);
        }

        private void PlaySwingVisual()
        {
            if (weaponPivot == null) return;
            float aim = AngleOf(_aim);
            float total = (_strike.Windup + _strike.Active) * _timeScale;
            _swingTween?.Kill();
            Vector3 rest = _weapon.HeldOffset;
            if (weaponHolder != null) weaponHolder.localPosition = rest;
            SetWeaponOrder(_aim);

            if (_strike.Thrust)
            {
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, aim);
                if (weaponHolder != null)
                {
                    _swingTween = DOTween.Sequence()
                        .Append(weaponHolder.DOLocalMove(rest - Vector3.right * 0.15f, _strike.Windup * _timeScale))
                        .Append(weaponHolder.DOLocalMove(rest + Vector3.right * _strike.ThrustReach, _strike.Active * _timeScale).SetEase(Ease.OutExpo))
                        .Append(weaponHolder.DOLocalMove(rest, _strike.Recovery * _timeScale).SetEase(Ease.InQuad))
                        .SetLink(gameObject);
                }
                FlashTrail(thrustRenderer, aim, _strike.Range * TrailScale, total + 0.06f);
            }
            else
            {
                float from = aim + _strike.SwingFrom, to = aim + _strike.SwingTo;
                weaponPivot.localRotation = Quaternion.Euler(0f, 0f, from);
                _swingTween = DOTween.To(() => from, a => weaponPivot.localRotation = Quaternion.Euler(0f, 0f, a), to, total)
                    .SetEase(Ease.OutCubic).SetLink(gameObject);
                // Mirror the crescent for back-swings so the trail follows the blade.
                FlashTrail(slashRenderer, aim, _strike.Range * TrailScale, total + 0.08f, _strike.SwingTo > _strike.SwingFrom,
                           _strike.ArcDegrees / 130f);
            }
        }

        private float TrailScale => IsFinisher ? finisherTrailScale : 1f;

        private void FlashTrail(SpriteRenderer trail, float angle, float range, float duration, bool mirror = false, float widthScale = 1f)
        {
            if (trail == null || hideHeldWeapon) return;
            trail.DOKill();
            trail.enabled = true;
            trail.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            float y = range * Mathf.Clamp(widthScale, 0.6f, 1.6f);
            trail.transform.localScale = new Vector3(range, mirror ? -y : y, 1f);
            Color c0 = _weapon.TrailColor;
            if (IsFinisher) c0 = Color.Lerp(c0, Color.white, 0.45f);
            trail.color = c0;
            DOTween.To(() => trail.color, c => trail.color = c, new Color(c0.r, c0.g, c0.b, 0f), duration)
                .SetEase(Ease.InQuad).SetTarget(trail).SetLink(gameObject)
                .OnComplete(() => trail.enabled = false);
        }

        private void SetWeaponOrder(Vector2 dir)
        {
            if (weaponRenderer != null) weaponRenderer.sortingOrder = dir.y > 0.35f ? backOrder : frontOrder;
        }
    }
}
