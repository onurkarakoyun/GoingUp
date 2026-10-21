using Elevator.Combat;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>Elite armour: a flat share of every hit is shrugged off.</summary>
    public sealed class EliteArmor : IDamageModifier
    {
        private readonly float _reduction;
        public EliteArmor(float reduction) => _reduction = reduction;
        public int Order => 50;
        public float Modify(float amount, in DamageInfo info) => amount * (1f - _reduction);
    }
}
