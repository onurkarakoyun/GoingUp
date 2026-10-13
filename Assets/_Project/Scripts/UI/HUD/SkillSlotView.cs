using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>One skill slot: icon, key label, radial cooldown overlay and seconds counter.</summary>
    public sealed class SkillSlotView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image cooldownFill;
        [SerializeField] private TMP_Text keyLabel;
        [SerializeField] private TMP_Text secondsLabel;
        [SerializeField] private Image frame;

        public Image Icon => icon;
        public Image CooldownFill => cooldownFill;
        public TMP_Text KeyLabel => keyLabel;
        public TMP_Text SecondsLabel => secondsLabel;
        public Image Frame => frame;
    }
}
