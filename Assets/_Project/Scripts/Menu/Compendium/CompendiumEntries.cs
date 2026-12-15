using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Elevator.Core.Localization;
using Elevator.Items;
using Elevator.Player;
using Elevator.Skills;
using UnityEngine;

namespace Elevator.Menu.Compendium
{
    public enum CompendiumTab
    {
        Skills = 0,
        Weapons = 1,
        Items = 2,
        MiniGames = 3,
        Threats = 4
    }

    /// <summary>One card + detail page. Text is produced on demand so it follows the language.</summary>
    public sealed class CompendiumEntry
    {
        public Sprite Icon;
        public Color IconTint = Color.white;
        /// <summary>Icon tilt in degrees (weapons lean to the upper right).</summary>
        public float IconAngle;
        public Func<string> Title;
        public Func<string> Badge;
        public Func<string> Details;
        public Func<string> Body;
    }

    /// <summary>Turns data assets into archive entries (localized, rich-text formatted).</summary>
    public static class CompendiumEntries
    {
        private const string Header = "#8FB4FF"; // light blue: the manual matches the blue menu bars
        private const string Good = "#7CD67C";
        private const string Bad = "#E63946";
        private const string Muted = "#7F8FA8";

        public static List<CompendiumEntry> Build(CompendiumDatabaseSO db, CompendiumTab tab)
        {
            var list = new List<CompendiumEntry>();
            if (db == null) return list;
            switch (tab)
            {
                case CompendiumTab.Skills:
                    foreach (SkillData s in db.Skills) if (s != null) list.Add(Skill(s));
                    break;
                case CompendiumTab.Weapons:
                    foreach (WeaponDataSO w in db.Weapons) if (w != null) list.Add(Weapon(w));
                    break;
                case CompendiumTab.Items:
                    foreach (ItemData i in db.Items) if (i != null) list.Add(Item(i));
                    foreach (RepairPartInfoSO r in db.RepairParts) if (r != null) list.Add(Repair(r));
                    break;
                case CompendiumTab.MiniGames:
                    foreach (MiniGameInfoSO m in db.MiniGames) if (m != null) list.Add(MiniGame(m));
                    break;
                case CompendiumTab.Threats:
                    foreach (ThreatInfoSO t in db.Threats) if (t != null) list.Add(Threat(t));
                    break;
            }
            return list;
        }

        // ------------------------------------------------------------------ skills

        private static CompendiumEntry Skill(SkillData s)
        {
            string k = "skill." + s.name;
            return new CompendiumEntry
            {
                Icon = s.Icon,
                Title = () => Loc.Get(k + ".name", s.SkillName),
                Badge = () => Loc.Get("ui.archive.badge.skill"),
                Details = () =>
                {
                    var sb = new StringBuilder();
                    Line(sb, Loc.Get("ui.archive.key"), $"<b>{SkillData.KeyLabel(s.Slot)}</b>");
                    Line(sb, Loc.Get("ui.archive.slot"), Loc.Get("ui.archive.slot." + s.Slot, s.Slot.ToString()));
                    Line(sb, Loc.Get("ui.archive.cooldown"), $"{Num(s.Cooldown)} {Loc.Get("ui.archive.seconds")}");
                    return sb.ToString();
                },
                Body = () => Loc.Get(k + ".desc", s.Description)
            };
        }

        // ------------------------------------------------------------------ weapons

        private static CompendiumEntry Weapon(WeaponDataSO w)
        {
            string k = "weapon." + w.Id;
            return new CompendiumEntry
            {
                Icon = w.Icon != null ? w.Icon : w.HeldSprite,
                IconAngle = 0f, // the weapon sheet is drawn upright already
                Title = () => Loc.Get(k + ".name", w.DisplayName),
                Badge = () => Loc.Get("ui.archive.badge.weapon"),
                Details = () =>
                {
                    var sb = new StringBuilder();
                    if (w.Kind == WeaponKind.Ranged)
                    {
                        Line(sb, Loc.Get("ui.archive.weapon.type"), Loc.Get("ui.archive.weapon.ranged"));
                        float dmg = w.ProjectileData != null ? w.ProjectileData.Damage : 0f;
                        Line(sb, Loc.Get("ui.archive.weapon.damage"), Num(dmg));
                        Line(sb, Loc.Get("ui.archive.weapon.rate"), $"{Num(w.ShotsPerSecond)}/{Loc.Get("ui.archive.seconds")}");
                        return sb.ToString();
                    }
                    Line(sb, Loc.Get("ui.archive.weapon.type"), Loc.Get("ui.archive.weapon.melee"));
                    var dmgs = new List<string>();
                    foreach (MeleeStrike s in w.Strikes) dmgs.Add(Num(s.Damage));
                    Line(sb, Loc.Get("ui.archive.weapon.combo"), string.Join(" → ", dmgs));
                    Line(sb, Loc.Get("ui.archive.weapon.parry"), Loc.Get(w.CanParry ? "ui.archive.yes" : "ui.archive.no"));
                    return sb.ToString();
                },
                Body = () => Loc.Get(k + ".desc", "")
            };
        }

        // ------------------------------------------------------------------ items

        private static CompendiumEntry Item(ItemData item)
        {
            string k = "item." + item.Id;
            return new CompendiumEntry
            {
                Icon = item.Icon,
                Title = () => Loc.Get(k + ".name", item.ItemName),
                Badge = () => Loc.Get("ui.archive.badge.passive"),
                Details = () =>
                {
                    if (item.Modifiers.Length == 0) return ""; // planned abilities: no stats yet
                    var sb = new StringBuilder();
                    sb.Append(Head(Loc.Get("ui.archive.effects"))).Append('\n');
                    foreach (StatModifier m in item.Modifiers) sb.Append(ModifierLine(m)).Append('\n');
                    return sb.ToString().TrimEnd();
                },
                Body = () =>
                {
                    string body = Loc.Get(k + ".desc", item.Description);
                    if (Loc.Has(k + ".trigger")) body += "\n\n" + Head(Loc.Get("ui.archive.trigger")) + "\n" + Loc.Get(k + ".trigger");
                    return body;
                }
            };
        }

        /// <summary>"+20% Move Speed" in green, "-5% Defense" in red.</summary>
        public static string ModifierLine(StatModifier m)
        {
            string sign = m.Value >= 0f ? "+" : "-";
            float abs = Mathf.Abs(m.Value);
            string amount = m.Type == ModifierType.Percentage ? $"{Num(abs)}%" : Num(abs);
            string stat = Loc.Get("stat." + m.Stat, StatTypeInfo.DisplayName(m.Stat));
            string color = m.Value >= 0f ? Good : Bad;
            return $"<color={color}>{sign}{amount} {stat}</color>";
        }

        private static CompendiumEntry Repair(RepairPartInfoSO r)
        {
            string k = "repair." + r.Id;
            return new CompendiumEntry
            {
                Icon = r.Icon,
                Title = () => Loc.Get(k + ".name", r.Id),
                Badge = () => Loc.Get("ui.archive.badge.repair"),
                Details = () =>
                {
                    var sb = new StringBuilder();
                    sb.Append(Head(Loc.Get("ui.archive.installs"))).Append('\n');
                    sb.Append(string.Format(Loc.Get("ui.archive.floor_button"), r.FloorNumber));
                    return sb.ToString();
                },
                Body = () => Loc.Has(k + ".desc") ? Loc.Get(k + ".desc") : Loc.Get("repair.desc")
            };
        }

        // ------------------------------------------------------------------ mini-games

        private static CompendiumEntry MiniGame(MiniGameInfoSO m)
        {
            string k = "minigame." + m.Id;
            return new CompendiumEntry
            {
                Icon = m.Icon,
                Title = () => Loc.Get(k + ".name", m.Id),
                Badge = () => Loc.Get("ui.archive.badge.console"),
                Details = () => Head(Loc.Get("ui.archive.reward")) + "\n" + Loc.Get(k + ".reward", "-"),
                Body = () => Head(Loc.Get("ui.archive.howto")) + "\n" + Elevator.Core.Interaction.PuzzleGuide.Format(Loc.Get(k + ".steps", ""), null, null)
            };
        }

        // ------------------------------------------------------------------ threats

        private static CompendiumEntry Threat(ThreatInfoSO t)
        {
            string k = "threat." + t.Id;
            return new CompendiumEntry
            {
                Icon = t.Icon,
                IconTint = t.Redacted ? new Color(0.4f, 0.07f, 0.06f) : t.IconTint,
                Title = () => Loc.Get(k + ".name", t.Id),
                Badge = () => Loc.Get(t.Tier == ThreatTier.Enemy ? "ui.archive.badge.enemy"
                                    : t.Tier == ThreatTier.MiniBoss ? "ui.archive.badge.miniboss"
                                    : t.Tier == ThreatTier.FloorBoss ? "ui.archive.badge.floorboss"
                                    : "ui.archive.badge.finalboss"),
                Details = () =>
                {
                    var sb = new StringBuilder();
                    if (t.Redacted || t.Definition == null)
                    {
                        Line(sb, Loc.Get("ui.archive.hp"), $"??? <color={Muted}>{Loc.Get("ui.archive.redacted")}</color>");
                        return sb.ToString();
                    }
                    float hp = t.Definition.MaxHealth;
                    Line(sb, Loc.Get("ui.archive.hp"), $"{Num(hp)}  <color={Muted}>·</color>  {Rating(hp)}");
                    Line(sb, Loc.Get("ui.archive.speed"), t.Definition.MoveSpeed <= 0f ? "0" : Num(t.Definition.MoveSpeed));
                    Line(sb, Loc.Get("ui.archive.contact"), Num(t.Definition.ContactDamage));
                    return sb.ToString();
                },
                Body = () =>
                    Head(Loc.Get("ui.archive.attacks")) + "\n" + Loc.Get(k + ".attacks", "") + "\n\n" +
                    Head(Loc.Get("ui.archive.tips")) + "\n" + Loc.Get(k + ".tips", "")
            };
        }

        private static string Rating(float hp)
        {
            if (hp <= 30f) return $"<color={Good}>{Loc.Get("ui.archive.rating.low")}</color>";
            if (hp <= 60f) return $"<color=#E8C15A>{Loc.Get("ui.archive.rating.medium")}</color>";
            if (hp <= 200f) return $"<color=#E8893A>{Loc.Get("ui.archive.rating.high")}</color>";
            return $"<color={Bad}>{Loc.Get("ui.archive.rating.extreme")}</color>";
        }

        // ------------------------------------------------------------------ formatting

        private static string Head(string text) => $"<color={Header}><b>{text}</b></color>";

        private static void Line(StringBuilder sb, string label, string value)
        {
            sb.Append($"<color={Header}><b>{label}</b></color>  {value}\n");
        }

        private static string Num(float v)
        {
            CultureInfo culture = Loc.Language == Core.Settings.GameLanguage.Turkish ? new CultureInfo("tr-TR") : CultureInfo.InvariantCulture;
            return v.ToString("0.##", culture);
        }
    }
}
