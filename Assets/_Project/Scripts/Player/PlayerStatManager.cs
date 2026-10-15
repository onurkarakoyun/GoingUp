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

        [Header("Broadcast")]
        [SerializeField] private ItemCollectedChannelSO itemCollectedChannel;
        [SerializeField] private StatsChangedChannelSO statsChangedChannel;

        private readonly List<ItemData> _items = new List<ItemData>();
        private readonly float[] _baseValues = new float[StatTypeInfo.Count];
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

            Recalculate(broadcast: true);
            OnItemCollected?.Invoke(item);
            if (itemCollectedChannel != null) itemCollectedChannel.Raise(item);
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

            _snapshot = new StatSnapshot(_baseValues, _items);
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
