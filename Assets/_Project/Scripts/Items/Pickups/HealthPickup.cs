using Elevator.Combat;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>Restores HP.</summary>
    public sealed class HealthPickup : HealthPickupBase
    {
        [SerializeField, Min(1f)] private float healAmount = 25f;

        protected override void Apply(IHealable target) => target.Heal(healAmount);
    }
}
