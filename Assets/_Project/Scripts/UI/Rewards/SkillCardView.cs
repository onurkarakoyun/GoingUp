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

        public void Show(SkillData skill, SkillData current)
        {
            Skill = skill;
            gameObject.SetActive(skill != null);
            if (skill == null) return;

            icon.sprite = skill.Icon;
            nameLabel.text = skill.SkillName;
            slotLabel.text = $"[{SkillData.KeyLabel(skill.Slot)}]";
            description.text = skill.Description;

            bool alreadyEquipped = current == skill;
            button.interactable = !alreadyEquipped;
            frame.color = alreadyEquipped ? equippedFrame : normalFrame;

            if (alreadyEquipped) replaceLabel.text = "<color=#999999>Already equipped</color>";
            else if (current != null) replaceLabel.text = $"<color=#FF7766>Replaces: {current.SkillName}</color>";
            else replaceLabel.text = "<color=#77FF88>Empty slot</color>";
        }
    }
}
