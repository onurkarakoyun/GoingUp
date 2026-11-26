using Elevator.Combat;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>Difficulty: the player takes only this share of the damage enemies deal.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class EnemyDamageScale : MonoBehaviour, IDamageModifier
    {
        [SerializeField, Range(0.1f, 2f)] private float scale = 0.65f;

        public int Order => 50;

        public float Modify(float amount, in DamageInfo info) =>
            info.SourceFaction == Faction.Enemy ? amount * scale : amount;

        private void Awake() => GetComponent<Health>().AddModifier(this);
    }
}
