using System;
using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Save;
using Elevator.Items;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Owns the player's collected passive items and the resulting stats.
    /// Movement, shooting and i-frames read final values from here.
    /// Raises C# events for local listeners and SO channels for the HUD.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class PlayerStatManager : MonoBehaviour, IItemCollector
    {
        [SerializeField] private PlayerStatsSO baseStats;
        [SerializeField] private ItemDatabaseSO itemDatabase;
        [SerializeField] private RunStateSO runState;
        [SerializeField] private SynergyDatabaseSO synergies;

        [Header("Broadcast")]
        [SerializeField] private ItemCollectedChannelSO itemCollectedChannel;
        [SerializeField] private StatsChangedChannelSO statsChangedChannel;
        [SerializeField] private SynergyChannelSO synergyChannel;

        private readonly List<ItemData> _items = new List<ItemData>();
        private readonly float[] _baseValues = new float[StatTypeInfo.Count];
        private readonly List<ItemSynergySO> _activeSynergies = new List<ItemSynergySO>();
        private readonly List<StatModifier> _metaModifiers = new List<StatModifier>();
        private StatSnapshot _snapshot;
        private InvulnerabilityWindow _iFrames;

        public event Action<ItemData> OnItemCollected;
        public event Action<StatSnapshot> OnStatsChanged;

        public StatSnapshot Snapshot => _snapshot;
        public IReadOnlyList<ItemData> Items => _items;

        public float MoveSpeed => Get(StatType.MoveSpeed);
        public float DamageMultiplier => Get(StatType.AttackDamage);
        public float AttackRate => Mathf.Max(0.1f, Get(StatType.AttackRate));
        public float InvulnerabilitySeconds => Get(StatType.DefenseInvulnerability);

        public bool Has(SynergySpecial special) => _snapshot != null && _snapshot.Has(special);

        /// <summary>How many collected items carry <paramref name="effect"/>.</summary>
        public int CountEffect(ItemEffect effect)
        {
            int n = 0;
            foreach (ItemData item in _items)
            {
                if (item != null && (item.Effects & effect) != 0) n++;
            }
            return n;
        }

        /// <summary>Uses up one item carrying <paramref name="effect"/> (single-use items). False if none.</summary>
        public bool Consume(ItemEffect effect)
        {
            int i = _items.FindIndex(it => it != null && (it.Effects & effect) != 0);
            return i >= 0 && RemoveItem(_items[i]);
        }

        /// <summary>Takes one owned copy of <paramref name="item"/> away (used up). False if not owned.</summary>
        public bool RemoveItem(ItemData item)
        {
            if (item == null || !_items.Remove(item)) return false;
            if (runState != null && runState.HasActiveRun) runState.Data.PassiveItemIds.Remove(item.Id);
            Recalculate(broadcast: true);
            ItemData.RaiseRemoved(item);
            return true;
        }

        private void Awake()
        {
            _iFrames = GetComponent<InvulnerabilityWindow>();
            RestoreFromRun();
            Recalculate(broadcast: false);
        }

        private void Start() => Broadcast(); // HUD listeners are enabled by now

        public float Get(StatType stat) => _snapshot != null ? _snapshot.Final(stat) : 0f;

        public bool TryCollect(ItemData item)
        {
            if (item == null) return false;

            _items.Add(item);
            if (runState != null && runState.HasActiveRun) runState.Data.PassiveItemIds.Add(item.Id);

            var before = new List<ItemSynergySO>(_activeSynergies);
            Recalculate(broadcast: true);
            OnItemCollected?.Invoke(item);
            if (itemCollectedChannel != null) itemCollectedChannel.Raise(item);
            foreach (ItemSynergySO s in _activeSynergies)
            {
                if (!before.Contains(s) && synergyChannel != null) synergyChannel.Raise(s);
            }
            return true;
        }

        private void RestoreFromRun()
        {
            if (runState == null || !runState.HasActiveRun || itemDatabase == null) return;
            foreach (string id in runState.Data.PassiveItemIds)
            {
                ItemData item = itemDatabase.Find(id);
                if (item != null) _items.Add(item);
                else Debug.LogWarning($"[Stats] Saved item '{id}' is not in the item database.");
            }
        }

        private void Recalculate(bool broadcast)
        {
            _baseValues[(int)StatType.MoveSpeed] = baseStats.MoveSpeed;
            _baseValues[(int)StatType.AttackDamage] = baseStats.DamageMultiplier;
            _baseValues[(int)StatType.AttackRate] = baseStats.AttackRate;
            _baseValues[(int)StatType.DefenseInvulnerability] = baseStats.InvulnerabilitySeconds;

            if (synergies != null) synergies.CollectActive(_items, _activeSynergies);
            else _activeSynergies.Clear();
            _metaModifiers.Clear(); // no permanent cabin upgrades any more

            _snapshot = new StatSnapshot(_baseValues, _items, _activeSynergies, _metaModifiers);
            if (_iFrames != null) _iFrames.Duration = InvulnerabilitySeconds;

            if (broadcast) Broadcast();
        }

        private void Broadcast()
        {
            OnStatsChanged?.Invoke(_snapshot);
            if (statsChangedChannel != null) statsChangedChannel.Raise(_snapshot);
        }
    }
}
