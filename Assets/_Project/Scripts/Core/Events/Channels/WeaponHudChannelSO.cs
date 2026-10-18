using UnityEngine;

namespace Elevator.Core.Events
{
    /// <summary>What the weapon HUD needs: which weapon, combo progress, ranged reload.</summary>
    public readonly struct WeaponHudInfo
    {
        public readonly string Id;
        public readonly string FallbackName;
        public readonly Sprite Icon;
        public readonly bool Ranged;
        public readonly int ComboStep;
        public readonly int ComboLength;
        /// <summary>Ranged: seconds until the next shot (0 = ready).</summary>
        public readonly float Cooldown;

        public WeaponHudInfo(string id, string fallbackName, Sprite icon, bool ranged, int comboStep, int comboLength, float cooldown)
        {
            Id = id;
            FallbackName = fallbackName;
            Icon = icon;
            Ranged = ranged;
            ComboStep = comboStep;
            ComboLength = comboLength;
            Cooldown = cooldown;
        }
    }

    [CreateAssetMenu(menuName = "Elevator/Events/Weapon HUD Channel", fileName = "WeaponHudChannel")]
    public sealed class WeaponHudChannelSO : EventChannelSO<WeaponHudInfo> { }
}
