using Elevator.Combat;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>Permanently (for this run) raises max HP, and heals by the same amount.</summary>
    public sealed class MaxHealthPickup : HealthPickupBase
    {
        [SerializeField, Min(1f)] private float bonusMaxHealth = 25f;
        [SerializeField] private bool healByBonus = true;

        protected override Color GlowColor => Elevator.Core.Feel.FxKit.Gold;

        protected override void Apply(IHealable target) => target.IncreaseMaxHealth(bonusMaxHealth, healByBonus);
    }
}
