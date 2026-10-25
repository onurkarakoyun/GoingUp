using DG.Tweening;
using Elevator.Core.Targeting;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Q: tosses a ringing bell ahead. Enemies go after the noise instead of you for a few seconds.</summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Bell Lure", fileName = "Skill_BellLure")]
    public sealed class BellLureSkill : SkillData
    {
        public TargetRegistrySO TargetRegistry;
        [Min(0f)] public float ThrowDistance = 3.5f;
        [Min(0.1f)] public float LureSeconds = 3.5f;
        public int Priority = 100;
        public LayerMask ObstacleMask;
        public Sprite BellSprite;
        public Sprite RingSprite;
        [Min(0.1f)] public float BellSize = 0.6f;
        public Color RingColor = new Color(1f, 0.85f, 0.35f, 0.7f);

        public override bool Execute(GameObject caster)
        {
            Vector2 from = caster.transform.position;
            Vector2 dir = SkillAim.Facing(caster).normalized;
            float dist = ThrowDistance;
            RaycastHit2D wall = Physics2D.Raycast(from, dir, ThrowDistance, ObstacleMask);
            if (wall.collider != null) dist = Mathf.Max(0f, wall.distance - 0.4f);
            Vector2 at = from + dir * dist;

            var go = new GameObject("BellLure");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BellSprite;
            sr.sortingOrder = 20;
            if (BellSprite != null) go.transform.localScale = Vector3.one * (BellSize / Mathf.Max(0.01f, BellSprite.bounds.size.y));
            go.transform.DOJump(at, 0.8f, 1, 0.3f).SetLink(go);
            go.transform.DOShakeRotation(LureSeconds, new Vector3(0f, 0f, 25f), 12, 90f, false).SetDelay(0.3f).SetLink(go);

            if (TargetRegistry != null) TargetRegistry.Register(go.transform, Priority);
            var lure = go.AddComponent<BellLure>();
            lure.Setup(TargetRegistry, RingSprite, RingColor, LureSeconds);
            return true;
        }
    }

    public sealed class BellLure : MonoBehaviour
    {
        private TargetRegistrySO _registry;
        private Sprite _ring;
        private Color _color;
        private float _endsAt, _nextRing;

        public void Setup(TargetRegistrySO registry, Sprite ring, Color color, float seconds)
        {
            _registry = registry;
            _ring = ring;
            _color = color;
            _endsAt = Time.time + seconds;
            _nextRing = Time.time + 0.3f;
        }

        private void Update()
        {
            if (Time.time >= _endsAt) { Destroy(gameObject); return; }
            if (Time.time < _nextRing) return;
            _nextRing = Time.time + 0.5f;
            PulseRing.Spawn(transform.position, 1.6f, _ring, _color, 0.45f);
        }

        private void OnDestroy()
        {
            if (_registry != null) _registry.Unregister(transform);
        }
    }
}
