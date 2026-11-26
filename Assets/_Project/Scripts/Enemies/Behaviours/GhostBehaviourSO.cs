using DG.Tweening;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// GhostSpawn: blobs pull together into a ghost (spawn frames, harmless and still), then it
    /// floats straight at the target, bobbing and swaying as it flies.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Enemies/Behaviours/Ghost", fileName = "Behaviour_Ghost")]
    public sealed class GhostBehaviourSO : EnemyBehaviourSO
    {
        public Sprite[] SpawnFrames = new Sprite[0];
        [Min(1f)] public float SpawnFps = 9f;
        [Tooltip("Speed scale while flying (the definition's speed is the base).")]
        [Min(0.1f)] public float FlySpeedScale = 1f;
        [Min(0f)] public float BobHeight = 0.12f;
        [Min(0f)] public float BobRate = 3.2f;
        [Min(0f)] public float SwayDegrees = 8f;

        public override IEnemyBehaviour Create(EnemyBase owner) => new Runtime(this, owner);

        private sealed class Runtime : IEnemyBehaviour
        {
            private readonly GhostBehaviourSO _cfg;
            private readonly EnemyBase _owner;
            private readonly float _born;
            private readonly float _phase;
            private bool _flying;
            private Sprite _ghost;

            public Runtime(GhostBehaviourSO cfg, EnemyBase owner)
            {
                _cfg = cfg;
                _owner = owner;
                _born = Time.time;
                _phase = Random.value * 10f;
                if (owner.Body != null)
                {
                    _ghost = owner.Body.sprite;
                    if (cfg.SpawnFrames.Length > 0) owner.Body.sprite = cfg.SpawnFrames[0];
                }
                SetSolid(cfg.SpawnFrames.Length == 0);
            }

            private float SpawnSeconds => _cfg.SpawnFrames.Length / Mathf.Max(1f, _cfg.SpawnFps);

            public void Tick(float dt)
            {
                if (!_flying)
                {
                    _owner.Motor.Stop();
                    float t = Time.time - _born;
                    if (t < SpawnSeconds && _cfg.SpawnFrames.Length > 0)
                    {
                        int i = Mathf.Clamp((int)(t * _cfg.SpawnFps), 0, _cfg.SpawnFrames.Length - 1);
                        if (_owner.Body != null) _owner.Body.sprite = _cfg.SpawnFrames[i];
                        return;
                    }
                    // Formed: pop into the ghost and take off.
                    _flying = true;
                    SetSolid(true);
                    if (_owner.Body != null)
                    {
                        _owner.Body.sprite = _ghost;
                        _owner.Body.transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0f), 0.3f, 6, 0.5f).SetLink(_owner.gameObject);
                    }
                }

                // A formed ghost is all attack: touching it hurts (the player's i-frames space the hits).
                _owner.ArmContact(0.15f);
                Transform target = _owner.Target;
                if (target == null) { _owner.Motor.Stop(); return; }
                _owner.Motor.MoveToward(target.position, _cfg.FlySpeedScale);
                if (_owner.Body != null)
                {
                    float k = Time.time * _cfg.BobRate + _phase;
                    Transform b = _owner.Body.transform;
                    b.localPosition = new Vector3(0f, Mathf.Sin(k) * _cfg.BobHeight / Mathf.Max(0.01f, _owner.transform.lossyScale.y), 0f);
                    b.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * 0.5f) * _cfg.SwayDegrees);
                }
            }

            // Still forming: nothing to hit, nothing that hurts.
            private void SetSolid(bool on)
            {
                foreach (Collider2D c in _owner.GetComponentsInChildren<Collider2D>()) c.enabled = on;
            }

            public void OnStunned() { }
            public void OnCollision(Collision2D collision) { }
        }
    }
}
