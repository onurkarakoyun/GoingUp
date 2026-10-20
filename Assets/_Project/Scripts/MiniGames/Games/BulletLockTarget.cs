using Elevator.Combat;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>The lock plate's hit box: forwards hits (enemy bullets) to its console.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class BulletLockTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private BulletLockMiniGame game;

        public Faction Faction => Faction.Neutral;
        public bool IsAlive => game != null && !game.IsSolved;

        public bool TakeDamage(in DamageInfo info) => game != null && game.OnLockHit(info);
    }
}
