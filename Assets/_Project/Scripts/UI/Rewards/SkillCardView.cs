using Elevator.Core.Localization;
using Elevator.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>One reward card: icon, name, slot key, description and the replace warning.</summary>
    public sealed class SkillCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image frame;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text slotLabel;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text replaceLabel;
        [SerializeField] private Color normalFrame = new Color(1f, 0.8f, 0.45f);
        [SerializeField] private Color equippedFrame = new Color(0.4f, 0.4f, 0.4f);

        public Button Button => button;
        public SkillData Skill { get; private set; }
        private SkillData _current;

        private void OnEnable() => Loc.LanguageChanged += Relocalize;
        private void OnDisable() => Loc.LanguageChanged -= Relocalize;

        private void Relocalize()
        {
            if (Skill != null) Show(Skill, _current);
        }

        public void Show(SkillData skill, SkillData current)
        {
            Skill = skill;
            _current = current;
            gameObject.SetActive(skill != null);
            if (skill == null) return;

            icon.sprite = skill.Icon;
            nameLabel.text = Name(skill);
            slotLabel.text = $"[{SkillData.KeyLabel(skill.Slot)}]";
            description.text = Loc.Get($"skill.{skill.name}.desc", skill.Description);

            bool alreadyEquipped = current == skill;
            button.interactable = !alreadyEquipped;
            frame.color = alreadyEquipped ? equippedFrame : normalFrame;

            if (alreadyEquipped) replaceLabel.text = "<color=#999999>" + Loc.Get("ui.reward.equipped", "Already equipped") + "</color>";
            else if (current != null) replaceLabel.text = "<color=#FF7766>" + string.Format(Loc.Get("ui.reward.replaces", "Replaces: {0}"), Name(current)) + "</color>";
            else replaceLabel.text = "<color=#77FF88>" + Loc.Get("ui.reward.empty", "Empty slot") + "</color>";
        }

        /// <summary>Skill name in the current language (falls back to the asset's name).</summary>
        public static string Name(SkillData skill) => Loc.Get($"skill.{skill.name}.name", skill.SkillName);
    }
}
