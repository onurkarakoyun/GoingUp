using Elevator.Combat;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Difficulty: the player takes only this share of the damage enemies deal.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class EnemyDamageScale : MonoBehaviour, IDamageModifier
    {
        [SerializeField, Range(0.1f, 2f)] private float scale = 0.65f;
        [Tooltip("Extra enemy damage per fight room cleared on this floor (0.07 = +7%).")]
        [SerializeField, Min(0f)] private float perRoomCleared = 0.07f;
        [Tooltip("Cap on that growth (1 = up to double damage).")]
        [SerializeField, Min(0f)] private float maxGrowth = 0.8f;

        public int Order => 50;

        public float Modify(float amount, in DamageInfo info) =>
            info.SourceFaction == Faction.Enemy
                ? amount * scale * (1f + Mathf.Min(maxGrowth, perRoomCleared * Elevator.Core.RunBonuses.RoomsCleared))
                : amount;

        private void Awake()
        {
            Elevator.Core.RunBonuses.RoomsCleared = 0; // new floor, fresh start
            GetComponent<Health>().AddModifier(this);
        }
    }
}
