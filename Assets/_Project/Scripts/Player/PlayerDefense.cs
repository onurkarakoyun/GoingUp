using Elevator.Combat;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Applies the Defense stat as a percentage damage reduction.</summary>
    public sealed class PlayerDefense : MonoBehaviour, IDamageModifier
    {
        [SerializeField] private PlayerStatsSO stats;

        public int Order => 100;

        public float Modify(float amount, in DamageInfo info)
        {
            return amount * (1f - Mathf.Clamp01(stats.Defense));
        }
    }
}
