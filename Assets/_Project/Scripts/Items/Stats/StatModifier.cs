using System;

namespace Elevator.Items
{
    [Serializable]
    public struct StatModifier
    {
        public StatType Stat;
        public ModifierType Type;
        public float Value;

        public StatModifier(StatType stat, ModifierType type, float value)
        {
            Stat = stat;
            Type = type;
            Value = value;
        }

        /// <summary>Short label for UI, e.g. "+20% Speed", "-5% Defense", "+0.5 Damage".</summary>
        public string ToLabel()
        {
            string sign = Value >= 0f ? "+" : "-";
            float abs = Math.Abs(Value);
            string amount = Type == ModifierType.Percentage ? $"{abs:0.#}%" : $"{abs:0.##}";
            return $"{sign}{amount} {StatTypeInfo.DisplayName(Stat)}";
        }
    }
}
