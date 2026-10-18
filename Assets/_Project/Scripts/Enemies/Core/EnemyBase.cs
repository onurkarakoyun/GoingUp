using System;
using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Events;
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

        public EnemyDefinitionSO Definition => definition;
        public EnemyMotor2D Motor => _motor;
        public Health Health => _health;
        public ProjectileLauncher Launcher => launcher;
        public SpriteRenderer Body => body;
        public Transform Target => targets != null ? targets.Current : null;
        public TargetRegistrySO TargetRegistry => targets;
        public bool IsStunned => Time.time < _stunnedUntil;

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
        }

        private void Apply(EnemyDefinitionSO def)
        {
            _applied = true;
            definition = def;
            name = $"Enemy_{def.Id}";

            if (body != null)
            {
                body.sprite = def.Sprite;
                body.color = def.Tint;
            }
            transform.localScale = Vector3.one * def.Scale;
            if (bodyCollider != null) bodyCollider.radius = def.ColliderRadius;

            _health.Initialize(def.MaxHealth, def.MaxHealth);
            _motor.Configure(def.MoveSpeed, def.Acceleration, def.KnockbackResistance, def.ColliderRadius * def.Scale);
            if (contactDamage != null) contactDamage.Configure(Faction.Enemy, def.ContactDamage, def.ContactKnockback);
            if (launcher != null && def.ProjectilePrefab != null)
            {
                launcher.Configure(def.ProjectilePrefab, def.ProjectileData, Faction.Enemy);
            }

            _behaviour = def.Behaviour != null ? def.Behaviour.Create(this) : null;
        }

        private void Update()
        {
            if (!_health.IsAlive) return;

            bool stunned = IsStunned;
            if (stunned != _stunVisualOn) SetStunVisual(stunned);

            if (stunned)
            {
                _motor.Stop();
                return;
            }
            _behaviour?.Tick(Time.deltaTime);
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
            Color target = on ? stunTint : definition.Tint;
            DOTween.To(() => body.color, c => body.color = c, target, 0.12f).SetTarget(body).SetLink(gameObject);
        }

        private void OnDied()
        {
            _motor.EndDash();
            _motor.Stop();
            if (contactDamage != null) contactDamage.Active = false;
            Died?.Invoke(this);
            if (enemyDiedChannel != null) enemyDiedChannel.Raise();
        }
    }
}
