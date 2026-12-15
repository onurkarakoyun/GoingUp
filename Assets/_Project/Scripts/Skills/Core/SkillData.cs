using Elevator.Input;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// Active skill asset. Holds tuning + presentation; Execute performs the effect.
    /// Skills keep no per-cast state on the asset (spawned helpers own their state).
    /// </summary>
    public abstract class SkillData : ScriptableObject
    {
        [Header("Presentation")]
        public string SkillName = "Skill";
        public Sprite Icon;
        [TextArea(2, 4)] public string Description;

        [Header("Rules")]
        public SkillSlot Slot = SkillSlot.Mobility;
        [Min(0f)] public float Cooldown = 3f;
        [Tooltip("Only offered as a reward from this floor on (strong skills come later). 0 = always.")]
        [Min(0)] public int MinFloor;
        [Tooltip("Gone from its key after one use (Noisebomb).")]
        public bool SingleUse;

        /// <summary>Performs the skill. Returns true if the cooldown should start.</summary>
        public abstract bool Execute(GameObject caster);

        /// <summary>Whether casting now would work (the HUD dims the slot when not).</summary>
        public virtual bool CanUse(GameObject caster) => true;

        public static string KeyLabel(SkillSlot slot)
        {
            switch (slot)
            {
                case SkillSlot.Mobility: return Elevator.Core.Interaction.KeyHints.Get("SkillMobility", "R");
                case SkillSlot.Control: return Elevator.Core.Interaction.KeyHints.Get("SkillControl", "Q");
                case SkillSlot.Utility: return Elevator.Core.Interaction.KeyHints.Get("SkillUtility", "E");
                case SkillSlot.Gadget: return Elevator.Core.Interaction.KeyHints.Get("SkillGadget", "X");
                case SkillSlot.Trick: return Elevator.Core.Interaction.KeyHints.Get("SkillTrick", "C");
                default: return slot.ToString();
            }
        }
    }
}
