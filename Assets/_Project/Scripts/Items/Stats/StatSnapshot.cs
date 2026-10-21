using System.Collections.Generic;

namespace Elevator.Items
{
    /// <summary>
    /// Immutable view of the player's stats after all item modifiers.
    /// Final = (Base + FlatSum) * (1 + PercentSum / 100).
    /// </summary>
    public sealed class StatSnapshot
    {
        private readonly float[] _base = new float[StatTypeInfo.Count];
        private readonly float[] _flat = new float[StatTypeInfo.Count];
        private readonly float[] _percent = new float[StatTypeInfo.Count];
        private readonly List<ItemData> _items;
        private readonly List<ItemSynergySO> _synergies;

        public IReadOnlyList<ItemData> Items => _items;
        /// <summary>Synergies unlocked by the current items.</summary>
        public IReadOnlyList<ItemSynergySO> Synergies => _synergies;

        public StatSnapshot(IReadOnlyList<float> baseValues, IEnumerable<ItemData> items)
            : this(baseValues, items, null, null) { }

        /// <param name="extraModifiers">Modifiers that don't come from items (synergies, permanent upgrades).</param>
        public StatSnapshot(IReadOnlyList<float> baseValues, IEnumerable<ItemData> items,
                            IEnumerable<ItemSynergySO> synergies, IEnumerable<StatModifier> extraModifiers)
        {
            for (int i = 0; i < StatTypeInfo.Count; i++) _base[i] = baseValues[i];
            _items = new List<ItemData>(items);
            _synergies = synergies != null ? new List<ItemSynergySO>(synergies) : new List<ItemSynergySO>();

            if (extraModifiers != null)
            {
                foreach (StatModifier m in extraModifiers) Add(m);
            }
            foreach (ItemSynergySO s in _synergies)
            {
                if (s != null && s.Bonus != null) foreach (StatModifier m in s.Bonus) Add(m);
            }

            foreach (ItemData item in _items)
            {
                if (item == null || item.Modifiers == null) continue;
                foreach (StatModifier m in item.Modifiers) Add(m);
            }
        }

        private void Add(StatModifier m)
        {
            int i = (int)m.Stat;
            if (m.Type == ModifierType.Flat) _flat[i] += m.Value;
            else _percent[i] += m.Value;
        }

        public bool Has(SynergySpecial special)
        {
            foreach (ItemSynergySO s in _synergies) if (s != null && s.Special == special) return true;
            return false;
        }

        public float Base(StatType stat) => _base[(int)stat];
        public float FlatSum(StatType stat) => _flat[(int)stat];
        public float PercentSum(StatType stat) => _percent[(int)stat];

        public float Final(StatType stat)
        {
            int i = (int)stat;
            float value = (_base[i] + _flat[i]) * (1f + _percent[i] / 100f);
            return value < 0f ? 0f : value;
        }
    }
}
