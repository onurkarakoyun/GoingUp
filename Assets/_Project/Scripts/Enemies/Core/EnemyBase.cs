using System;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Events;
using Elevator.Core.Save;
using Elevator.Core.Targeting;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Generic enemy shell. Applies an EnemyDefinitionSO, runs its behaviour, and owns stun state.
    /// Damage, feedback and death visuals live in sibling components (Health, HitFeedback, DestroyOnDeath).
    /// </summary>
    [RequireComponent(typeof(Health), typeof(EnemyMotor2D))]
    public sealed class EnemyBase : MonoBehaviour, IStunnable
    {
        [SerializeField] private EnemyDefinitionSO definition;
        [SerializeField] private TargetRegistrySO targets;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private CircleCollider2D bodyCollider;
        [SerializeField] private ProjectileLauncher launcher;
        [SerializeField] private ContactDamageDealer contactDamage;

        /// <summary>Behaviours call this when a non-dash attack should hurt on touch.</summary>
        public void ArmContact(float seconds)
        {
            if (contactDamage != null) contactDamage.Arm(seconds);
        }
        [SerializeField] private SpriteRenderer shadow;
        [Header("Drops")]
        [Tooltip("Small heart left behind now and then (not by bosses or dummies).")]
        [SerializeField] private GameObject healDrop;
        [SerializeField, Range(0f, 1f)] private float healDropChance = 0.05f;
        [Tooltip("Burst played when a spawner brings this enemy in (smoke + confetti).")]
        [SerializeField] private GameObject spawnVfx;

        [Header("Elites")]
        [SerializeField] private EliteSettingsSO elites;

        [Header("Broadcast")]
        [Tooltip("Raised when any enemy dies (room clear checks, items that trigger on kill).")]
        [SerializeField] private VoidEventChannelSO enemyDiedChannel;

        [Header("Stun Look")]
        [SerializeField] private Color stunTint = new Color(0.55f, 0.75f, 1f);

        private Health _health;
        private EnemyMotor2D _motor;
        private IEnemyBehaviour _behaviour;
        private float _stunnedUntil;
        private bool _stunVisualOn;
        private bool _applied;
        private Color _tint = Color.white;
        private float _animOffset;
        private Transform _rig;
        private float _facing = 1f;
        private float _flip = 1f;
        private float _turnTimer;
        private float _spawnedAt = -1f;
        private float _walkPhase;

        public EnemyDefinitionSO Definition => definition;
        public EnemyMotor2D Motor => _motor;
        public Health Health => _health;
        public ProjectileLauncher Launcher => launcher;
        public SpriteRenderer Body => body;
        public Transform Target => targets != null ? targets.Current : null;
        public TargetRegistrySO TargetRegistry => targets;
        public bool IsStunned => Time.time < _stunnedUntil;
        public SpriteRenderer Shadow => shadow;
        public bool IsElite { get; private set; }
        public EliteTrait Trait { get; private set; }

        public event Action<EnemyBase> Died;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _motor = GetComponent<EnemyMotor2D>();
        }

        private void Start()
        {
            // Scene-placed enemies use their serialized definition; spawned ones were initialized already.
            if (!_applied && definition != null) Apply(definition);
        }

        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        /// <summary>Called by spawners right after Instantiate.</summary>
        public void Initialize(EnemyDefinitionSO newDefinition, TargetRegistrySO targetRegistry)
        {
            targets = targetRegistry;
            Apply(newDefinition);
            _spawnedAt = Time.time;
            if (Elevator.Core.RunBonuses.SpawnSleepSeconds > 0f) Stun(Elevator.Core.RunBonuses.SpawnSleepSeconds); // Drowsy Cap
            if (spawnVfx != null) Destroy(Instantiate(spawnVfx, transform.position, Quaternion.identity), 2f);
            if (elites != null && newDefinition.CanBeElite && UnityEngine.Random.value < elites.CurrentChance)
            {
                MakeElite((EliteTrait)UnityEngine.Random.Range(0, 4));
            }
        }

        /// <summary>Turns this enemy into an elite with the given trait (bigger, tougher, glowing).</summary>
        public void MakeElite(EliteTrait trait)
        {
            if (IsElite || elites == null || definition == null) return;
            IsElite = true;
            Trait = trait;
            Color color = elites.ColorOf(trait);
            name += "_Elite";

            float hp = definition.MaxHealth * elites.HealthMultiplier;
            _health.Initialize(hp, hp);
            transform.localScale *= elites.ScaleMultiplier;

            switch (trait)
            {
                case EliteTrait.Swift:
                    _motor.Configure(definition.MoveSpeed * elites.SwiftSpeedMultiplier, definition.Acceleration * 1.3f,
                                     definition.KnockbackResistance, definition.ColliderRadius * transform.localScale.x);
                    break;
                case EliteTrait.Armored:
                    _health.AddModifier(new EliteArmor(elites.ArmorReduction));
                    break;
                case EliteTrait.Blink:
                    gameObject.AddComponent<EliteBlink>().Setup(this, elites.BlinkInterval);
                    break;
            }

            // Tinted body and a pulsing aura behind it.
            _tint = Color.Lerp(definition.Tint, color, 0.3f);
            if (body != null) body.color = _tint;
            if (elites.AuraSprite != null && body != null)
            {
                var auraGo = new GameObject("EliteAura");
                auraGo.transform.SetParent(body.transform, false);
                var aura = auraGo.AddComponent<SpriteRenderer>();
                aura.sprite = elites.AuraSprite;
                aura.color = new Color(color.r, color.g, color.b, 0.55f);
                aura.sortingOrder = body.sortingOrder - 1;
                float size = definition.ColliderRadius * 3.6f;
                auraGo.transform.localScale = Vector3.one * size;
                auraGo.transform.DOScale(size * 1.18f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            }
        }

        private void Apply(EnemyDefinitionSO def)
        {
            _applied = true;
            definition = def;
            name = $"Enemy_{def.Id}";

            _tint = def.Tint;
            _animOffset = UnityEngine.Random.value * 10f;
            if (body != null)
            {
                body.sprite = def.Sprite;
                body.color = def.Tint;
            }
            if (shadow != null)
            {
                // Soft ellipse under the feet (local to the scaled root, like the collider).
                shadow.transform.localPosition = new Vector3(0f, -def.ColliderRadius * 0.95f, 0f);
                shadow.transform.localScale = new Vector3(def.ColliderRadius * 2.6f, def.ColliderRadius * 0.9f, 1f);
                shadow.enabled = true;
            }
            transform.localScale = Vector3.one * def.Scale;
            if (bodyCollider != null) bodyCollider.radius = def.ColliderRadius;

            _health.Initialize(def.MaxHealth, def.MaxHealth);
            _motor.Configure(def.MoveSpeed, def.Acceleration, def.KnockbackResistance, def.ColliderRadius * def.Scale);
            if (contactDamage != null)
            {
                contactDamage.Configure(Faction.Enemy, def.ContactDamage, def.ContactKnockback);
                contactDamage.RequiresArming = true; // bodies only hurt mid-attack (dashes, lunges)
            }
            if (launcher != null && def.ProjectilePrefab != null)
            {
                launcher.Configure(def.ProjectilePrefab, def.ProjectileData, Faction.Enemy);
            }

            // Rig between root and body so procedural motion never fights behaviour tweens on the body.
            if (_rig == null && body != null && def.ProceduralAnim)
            {
                _rig = new GameObject("Rig").transform;
                _rig.SetParent(transform, false);
                body.transform.SetParent(_rig, false);
            }
            _behaviour = def.Behaviour != null ? def.Behaviour.Create(this) : null;
        }

        private void Update()
        {
            if (!_health.IsAlive) return;

            bool stunned = IsStunned;
            if (stunned != _stunVisualOn) SetStunVisual(stunned);
            bool slowed = _motor.IsSlowed;
            if (slowed != _frostOn && !stunned) SetFrost(slowed);

            if (stunned)
            {
                _motor.Stop();
                return;
            }
            _behaviour?.Tick(Time.deltaTime);
            if (_motor.IsDashing && contactDamage != null) contactDamage.Arm(0.08f);
            DashJuice();
            Animate();
            Juice(Time.deltaTime);
        }

        private bool _wasDashing;
        private float _nextAfterimage;
        private static readonly Color AfterimageTint = new Color(1f, 0.55f, 0.5f, 0.5f);

        // Every rush reads the same: a stretch and a dust kick as it starts, afterimages while it lasts.
        private void DashJuice()
        {
            bool dashing = _motor.IsDashing;
            if (dashing && !_wasDashing)
            {
                AttackFx.Launch(this, _motor.IntendedVelocity);
                _nextAfterimage = 0f;
            }
            _wasDashing = dashing;
            if (!dashing || Time.time < _nextAfterimage) return;
            _nextAfterimage = Time.time + 0.035f;
            AttackFx.Afterimage(this, AfterimageTint);
        }

        // Walk hop + lean, idle breathing, and facing the movement direction.
        private void Juice(float dt)
        {
            if (_rig == null) return;
            // Intent, not physics: knockback would otherwise flip and shake the body on every hit.
            Vector2 v = _motor.IntendedVelocity;
            float speed01 = Mathf.Clamp01(v.magnitude / Mathf.Max(0.5f, definition.MoveSpeed));
            _walkPhase += dt * Mathf.Lerp(0f, 11f, speed01);
            float t = Time.time + _animOffset;
            float hop = Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.12f * speed01;
            float lean = Mathf.Sin(_walkPhase) * 7f * speed01;
            float breathe = Mathf.Sin(t * 2.4f) * 0.035f * (1f - speed01 * 0.7f);
            if (definition.FlipWithMovement) UpdateFacing(v, dt);
            _flip = Mathf.MoveTowards(_flip, _facing, dt * 10f);
            _rig.localPosition = new Vector3(0f, hop, 0f);
            _rig.localRotation = Quaternion.Euler(0f, 0f, lean);
            float x = Mathf.Abs(_flip) < 0.05f ? 0.05f * Mathf.Sign(_facing) : _flip;
            // Spawned enemies pop in (overshoot) instead of appearing.
            float grow = 1f;
            if (_spawnedAt >= 0f)
            {
                float k = Mathf.Clamp01((Time.time - _spawnedAt) / 0.35f);
                grow = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f); // OutBack
                if (k >= 1f) _spawnedAt = -1f;
            }
            _rig.localScale = new Vector3(x * (1f - breathe), 1f + breathe, 1f) * grow;
        }

        // Face the target (or the way it means to walk); a new side must hold briefly before turning.
        private void UpdateFacing(Vector2 intent, float dt)
        {
            float want = _facing;
            Transform target = Target;
            float dx = target != null ? target.position.x - transform.position.x : intent.x;
            if (Mathf.Abs(dx) > (target != null ? 0.4f : 0.3f)) want = dx > 0f ? -1f : 1f; // art faces left
            if (want == _facing) { _turnTimer = 0f; return; }
            _turnTimer += dt;
            if (_turnTimer >= 0.15f) { _facing = want; _turnTimer = 0f; }
        }

        private void Animate()
        {
            if (definition != null && (definition.SpriteUp != null || definition.SpriteDown != null))
            {
                FaceView();
                return;
            }
            if (body == null || definition == null || definition.Frames == null || definition.Frames.Length < 2) return; // one frame: nothing to animate (and behaviours may swap the art)
            if (body.sprite == null) return; // behaviour hid the body (e.g. the Shatterling)
            Sprite[] f = definition.Frames;
            body.sprite = f[(int)((Time.time + _animOffset) * definition.FrameRate) % f.Length];
        }

        // Drawn from three sides (Blingo's toy car): the up/down view while it mostly moves vertically.
        private void FaceView()
        {
            if (body == null || body.sprite == null) return; // behaviour hid the body
            Vector2 v = _motor.IntendedVelocity;
            if (v.sqrMagnitude < 0.09f) return; // keep the last view while standing
            bool vertical = Mathf.Abs(v.y) > Mathf.Abs(v.x) * 1.2f;
            Sprite view = !vertical ? definition.Sprite : v.y > 0f ? definition.SpriteUp : definition.SpriteDown;
            if (view != null) body.sprite = view;
        }

        public void Stun(float seconds)
        {
            if (!_health.IsAlive) return;
            _stunnedUntil = Mathf.Max(_stunnedUntil, Time.time + seconds);
            _motor.EndDash();
            _motor.Stop();
            _behaviour?.OnStunned();
            SetStunVisual(true);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_health.IsAlive) _behaviour?.OnCollision(collision);
        }

        private void SetStunVisual(bool on)
        {
            _stunVisualOn = on;
            if (contactDamage != null) contactDamage.Active = !on;
            if (body == null || definition == null) return;
            body.DOKill();
            Color target = on ? stunTint : _frostOn ? FrostColor : _tint;
            DOTween.To(() => body.color, c => body.color = c, target, 0.12f).SetTarget(body).SetLink(gameObject);

            // Stars circling the head while it is dazed.
            if (_stars == null)
            {
                var go = new GameObject("StunStars");
                go.transform.SetParent(transform, false);
                _stars = go.AddComponent<StunStars>();
                float head = body.bounds.max.y - transform.position.y + 0.15f;
                _stars.Configure(head, _rig != null ? _rig : body.transform, body);
            }
            if (on) _stars.Show();
            else _stars.Hide();
        }

        // Cold Gun: the body cools to frost blue (150 ms) while slowed, and warms back after.
        private static readonly Color FrostColor = new Color(0.62f, 0.85f, 1f);
        private bool _frostOn;
        private StunStars _stars;

        private void SetFrost(bool on)
        {
            _frostOn = on;
            if (body == null || definition == null) return;
            body.DOKill();
            DOTween.To(() => body.color, c => body.color = c, on ? FrostColor : _tint, 0.15f).SetTarget(body).SetLink(gameObject);
        }

        private void Explode()
        {
            if (elites.ExplosionShot == null || elites.ExplosionShotData == null) return;
            int n = elites.ExplosionBullets;
            float offset = UnityEngine.Random.Range(0f, 360f);
            for (int i = 0; i < n; i++)
            {
                float a = (offset + i * 360f / n) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Projectile p = Instantiate(elites.ExplosionShot);
                p.Launch(elites.ExplosionShotData, (Vector2)transform.position + dir * 0.3f, dir, Faction.Enemy, gameObject, 1f, null);
            }
        }

        private void TryDropHeal()
        {
            if (healDrop == null || definition == null) return;
            string id = definition.Id ?? "";
            if (id.Contains("boss") || id.Contains("dummy") || id.Contains("practice")) return;
            if (UnityEngine.Random.value > healDropChance * (IsElite ? 2f : 1f) * Elevator.Core.RunBonuses.DropMultiplier) return;
            GameObject drop = Instantiate(healDrop, transform.position, Quaternion.identity);
            // Pops out of the body and lands.
            Vector3 to = transform.position + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.5f);
            drop.transform.localScale = Vector3.zero;
            drop.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetLink(drop);
            drop.transform.DOJump(to, 0.6f, 1, 0.35f).SetLink(drop);
        }

        private void OnDied()
        {
            _motor.EndDash();
            _motor.Stop();
            if (contactDamage != null) contactDamage.Active = false;
            if (shadow != null) shadow.enabled = false;
            if (IsElite && Trait == EliteTrait.Explosive) Explode();
            TryDropHeal();
            Died?.Invoke(this);
            if (enemyDiedChannel != null) enemyDiedChannel.Raise();
        }
    }
}
