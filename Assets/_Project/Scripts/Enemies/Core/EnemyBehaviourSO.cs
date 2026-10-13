using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>Per-enemy runtime brain created from a behaviour asset.</summary>
    public interface IEnemyBehaviour
    {
        void Tick(float deltaTime);
        void OnStunned();
        void OnCollision(Collision2D collision);
    }

    /// <summary>
    /// Strategy asset: holds tuning values and creates a runtime brain per enemy,
    /// so many enemies share one asset without sharing state.
    /// </summary>
    public abstract class EnemyBehaviourSO : ScriptableObject
    {
        public abstract IEnemyBehaviour Create(EnemyBase owner);
    }
}
