using System.Text;
using Elevator.Combat;
using Elevator.Core.Localization;
using Elevator.Items;
using TMPro;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>Tab stats panel (Megabonk-style): stat names left, values in a right column, then bonuses.</summary>
    public sealed class StatsPanelHUD : MonoBehaviour
    {
        [SerializeField] private StatsChangedChannelSO statsChanged;
        [SerializeField] private HealthChangedChannelSO playerHealth;
        [SerializeField] private TMP_Text text;
        [SerializeField] private Color positiveColor = new Color(0.45f, 1f, 0.5f);
        [SerializeField] private Color negativeColor = new Color(1f, 0.4f, 0.35f);
        [SerializeField] private Color headerColor = new Color(1f, 0.8f, 0.45f);

        private readonly StringBuilder _sb = new StringBuilder(512);
        private StatSnapshot _last;
        private float _maxHp;

        private void OnEnable()
        {
            if (statsChanged != null) statsChanged.Raised += Render;
            if (playerHealth != null) playerHealth.Raised += OnHealth;
            Loc.LanguageChanged += OnLanguage;
        }

        private void OnLanguage()
        {
            if (_last != null) Render(_last);
        }

        private void OnDisable()
        {
            if (statsChanged != null) statsChanged.Raised -= Render;
            if (playerHealth != null) playerHealth.Raised -= OnHealth;
            Loc.LanguageChanged -= OnLanguage;
        }

        private void OnHealth(HealthChangedArgs args)
        {
            if (Mathf.Approximately(args.Max, _maxHp)) return;
            _maxHp = args.Max;
            if (_last != null) Render(_last);
        }

        private void Render(StatSnapshot s)
        {
            _last = s;
            string pos = ColorUtility.ToHtmlStringRGB(positiveColor);
            string neg = ColorUtility.ToHtmlStringRGB(negativeColor);
            string head = ColorUtility.ToHtmlStringRGB(headerColor);

            _sb.Clear();
            if (_maxHp > 0f) AppendStat(Loc.Get("ui.stat.maxhp", "Max HP"), Mathf.CeilToInt(_maxHp).ToString(), 0f, 0f, pos, neg);
            AppendStat(Loc.Get("ui.stat.damage", "Damage"), "x" + s.Final(StatType.AttackDamage).ToString("0.00"), s.Base(StatType.AttackDamage), s.Final(StatType.AttackDamage), pos, neg);
            AppendStat(Loc.Get("ui.stat.atkspeed", "Attack Speed"), s.Final(StatType.AttackRate).ToString("0.0") + "/s", s.Base(StatType.AttackRate), s.Final(StatType.AttackRate), pos, neg);
            AppendStat(Loc.Get("ui.stat.movespeed", "Move Speed"), s.Final(StatType.MoveSpeed).ToString("0.0"), s.Base(StatType.MoveSpeed), s.Final(StatType.MoveSpeed), pos, neg);
            // Defense = i-frame length: longer is better.
            AppendStat(Loc.Get("ui.stat.defense", "I-Frames"), s.Final(StatType.DefenseInvulnerability).ToString("0.00") + "s", s.Base(StatType.DefenseInvulnerability), s.Final(StatType.DefenseInvulnerability), pos, neg);

            _sb.Append("\n<color=#").Append(head).Append("><b>").Append(Loc.Get("ui.tab.bonuses", "Bonuses")).Append("</b></color>\n");
            bool any = false;
            for (int i = 0; i < StatTypeInfo.Count; i++)
            {
                var stat = (StatType)i;
                float percent = s.PercentSum(stat);
                float flat = s.FlatSum(stat);
                if (!Mathf.Approximately(percent, 0f))
                {
                    AppendBonus(new StatModifier(stat, ModifierType.Percentage, percent), percent > 0f ? pos : neg);
                    any = true;
                }
                if (!Mathf.Approximately(flat, 0f))
                {
                    AppendBonus(new StatModifier(stat, ModifierType.Flat, flat), flat > 0f ? pos : neg);
                    any = true;
                }
            }
            if (!any) _sb.Append("<color=#888888>-</color>\n");

            if (s.Synergies.Count > 0)
            {
                _sb.Append("\n<color=#").Append(head).Append("><b>").Append(Loc.Get("ui.synergies", "SYNERGIES")).Append("</b></color>\n");
                foreach (ItemSynergySO syn in s.Synergies)
                {
                    _sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(syn.Color)).Append("> + ")
                       .Append(Loc.Get(syn.NameKey, syn.Id)).Append("</color>\n");
                }
            }

            text.text = _sb.ToString();
        }

        private void AppendBonus(StatModifier modifier, string colorHex)
        {
            _sb.Append("<color=#").Append(colorHex).Append('>').Append(modifier.ToLabel()).Append("</color>\n");
        }

        private void AppendStat(string label, string value, float baseValue, float finalValue, string pos, string neg)
        {
            _sb.Append(label).Append("<pos=68%>");   // values line up in one column
            if (Mathf.Approximately(baseValue, finalValue)) _sb.Append(value);
            else _sb.Append("<color=#").Append(finalValue > baseValue ? pos : neg).Append('>').Append(value).Append("</color>");
            _sb.Append('\n');
        }
    }
}
