using System;
using System.Collections.Generic;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Generic HP container shared by player, enemies and destructibles.
    /// Gating (i-frames) and modification (defense) are delegated to sibling components
    /// implementing IDamageGate / IDamageModifier, so this class never grows.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable, IHealable
    {
        [Header("Values")]
        [SerializeField] private Faction faction = Faction.Enemy;
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        [Header("Optional Broadcast Channels")]
        [Tooltip("Raised on every change. Use for HUD (player only).")]
        [SerializeField] private HealthChangedChannelSO healthChangedChannel;
        [Tooltip("Raised on damage and heal for floating numbers.")]
        [SerializeField] private DamageNumberChannelSO damageNumberChannel;
        [Tooltip("Raised once on death.")]
        [SerializeField] private VoidEventChannelSO diedChannel;

        [Header("Feedback")]
        [SerializeField] private Vector3 numberOffset = new Vector3(0f, 0.6f, 0f);

        private readonly List<IDamageGate> _gates = new List<IDamageGate>();
        private readonly List<IDamageModifier> _modifiers = new List<IDamageModifier>();
        private IKnockbackReceiver _knockbackReceiver;
        private float _current;
        private bool _initialized;

        public Faction Faction => faction;
        public float Current => _current;
        public float Max => maxHealth;
        public bool IsAlive => _current > 0f;

        public event Action<HealthChangedArgs> Changed;
        /// <summary>Fires after a hit is applied. Second argument is the final amount.</summary>
        public event Action<DamageInfo, float> Damaged;
        public event Action Died;

        private void Awake()
        {
            GetComponents(_gates);
            GetComponents(_modifiers);
            _modifiers.Sort((a, b) => a.Order.CompareTo(b.Order));
            _knockbackReceiver = GetComponent<IKnockbackReceiver>();

            if (!_initialized)
            {
                _current = maxHealth;
                _initialized = true;
            }
        }

        private void Start()
        {
            Broadcast(0f);
        }

        /// <summary>Overrides starting values (e.g. restored from a save). Call before Start.</summary>
        public void Initialize(float max, float current)
        {
            maxHealth = Mathf.Max(1f, max);
            _current = Mathf.Clamp(current, 0f, maxHealth);
            _initialized = true;
            Broadcast(0f);
        }

        public bool TakeDamage(in DamageInfo info)
        {
            if (!IsAlive) return false;
            if (info.SourceFaction == faction && faction != Faction.Neutral) return false;

            foreach (IDamageGate gate in _gates)
            {
                if (!gate.CanReceiveDamage(info)) return false;
            }

            float amount = info.Amount;
            foreach (IDamageModifier modifier in _modifiers)
            {
                amount = modifier.Modify(amount, info);
            }
            amount = Mathf.Max(0f, amount);
            if (amount <= 0f) return false;

            float before = _current;
            _current = Mathf.Max(0f, _current - amount);
            float applied = before - _current;

            if (_knockbackReceiver != null && info.KnockbackForce > 0f)
            {
                _knockbackReceiver.ApplyKnockback(info.Direction * info.KnockbackForce);
            }

            RaiseNumber(applied, isHeal: false);
            Damaged?.Invoke(info, applied);
            Broadcast(-applied);

            if (_current <= 0f)
            {
                Died?.Invoke();
                if (diedChannel != null) diedChannel.Raise();
            }
            return true;
        }

        /// <summary>Adds a damage modifier at runtime (elite armour and the like).</summary>
        public void AddModifier(IDamageModifier modifier)
        {
            if (modifier == null || _modifiers.Contains(modifier)) return;
            _modifiers.Add(modifier);
            _modifiers.Sort((a, b) => a.Order.CompareTo(b.Order));
        }

        /// <summary>Instant death that ignores i-frames and modifiers (e.g. escape timer ran out).</summary>
        public void Kill()
        {
            if (!IsAlive) return;
            float before = _current;
            _current = 0f;
            Broadcast(-before);
            Died?.Invoke();
            if (diedChannel != null) diedChannel.Raise();
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;

            float before = _current;
            _current = Mathf.Min(maxHealth, _current + amount);
            float healed = _current - before;
            if (healed <= 0f) return;

            RaiseNumber(healed, isHeal: true);
            Broadcast(healed);
        }

        public void IncreaseMaxHealth(float amount, bool healByAmount)
        {
            if (amount <= 0f) return;

            maxHealth += amount;
            float delta = 0f;
            if (healByAmount && IsAlive)
            {
                _current = Mathf.Min(maxHealth, _current + amount);
                delta = amount;
                RaiseNumber(amount, isHeal: true);
            }
            Broadcast(delta);
        }

        private void Broadcast(float delta)
        {
            var args = new HealthChangedArgs(_current, maxHealth, delta, gameObject);
            Changed?.Invoke(args);
            if (healthChangedChannel != null) healthChangedChannel.Raise(args);
        }

        private void RaiseNumber(float amount, bool isHeal)
        {
            if (damageNumberChannel == null) return;
            damageNumberChannel.Raise(new DamageNumberEvent(transform.position + numberOffset, amount, faction, isHeal));
        }
    }
}
