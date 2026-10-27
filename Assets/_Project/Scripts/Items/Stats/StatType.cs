namespace Elevator.Items
{
    public enum StatType
    {
        MoveSpeed = 0,
        AttackDamage = 1,
        AttackRate = 2,
        /// <summary>"Defense": length of the post-hit invulnerability window.</summary>
        DefenseInvulnerability = 3
    }

    public enum ModifierType
    {
        /// <summary>Added to the base value.</summary>
        Flat = 0,
        /// <summary>Value is in percent: 20 = +20%, -5 = -5%.</summary>
        Percentage = 1
    }

    public static class StatTypeInfo
    {
        public const int Count = 4;

        /// <summary>Stat name in the current language.</summary>
        public static string DisplayName(StatType stat) => Elevator.Core.Localization.Loc.Get("stat." + stat, EnglishName(stat));

        private static string EnglishName(StatType stat)
        {
            switch (stat)
            {
                case StatType.MoveSpeed: return "Speed";
                case StatType.AttackDamage: return "Damage";
                case StatType.AttackRate: return "Attack Speed";
                case StatType.DefenseInvulnerability: return "Defense";
                default: return stat.ToString();
            }
        }
    }
}
