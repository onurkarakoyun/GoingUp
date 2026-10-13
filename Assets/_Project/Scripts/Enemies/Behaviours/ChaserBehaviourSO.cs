using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>Runs straight at the target. Damage comes from ContactDamageDealer.</summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Chaser", fileName = "Behaviour_Chaser")]
    public sealed class ChaserBehaviourSO : EnemyBehaviourSO
    {
        [Tooltip("Small sideways weave so packs do not stack into one line.")]
        [Range(0f, 1f)] public float WeaveAmount = 0.25f;
        [Min(0.1f)] public float WeaveFrequency = 2f;

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly ChaserBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly float _phase;

            public Runtime(ChaserBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _phase = Random.value * 10f;
            }

            public void Tick(float dt)
            {
                Transform target = _owner.Target;
                if (target == null)
                {
                    _owner.Motor.Stop();
                    return;
                }

                Vector2 toTarget = (Vector2)target.position - _owner.Motor.Position;
                Vector2 side = new Vector2(-toTarget.y, toTarget.x).normalized;
                float weave = Mathf.Sin((Time.time + _phase) * _cfg.WeaveFrequency) * _cfg.WeaveAmount;
                _owner.Motor.MoveInDirection(toTarget.normalized + side * weave);
            }

            public void OnStunned() { }
            public void OnCollision(Collision2D collision) { }
        }
    }
}
