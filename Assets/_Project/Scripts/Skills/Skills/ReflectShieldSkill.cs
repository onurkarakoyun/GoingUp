using Elevator.Combat;
using DG.Tweening;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>E: a short-lived shield that sends enemy bullets straight back at their shooters.</summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Reflect Shield", fileName = "Skill_ReflectShield")]
    public sealed class ReflectShieldSkill : SkillData
    {
        [Min(0.1f)] public float Duration = 2.5f;
        [Min(0.1f)] public float Radius = 1.1f;
        public Sprite RingSprite;
        public Color ShieldColor = new Color(0.55f, 0.95f, 1f, 0.55f);

        public override bool Execute(GameObject caster)
        {
            var go = new GameObject("ReflectShield");
            go.transform.SetParent(caster.transform, false);
            go.AddComponent<ReflectShield>().Setup(caster, Duration, Radius, RingSprite, ShieldColor);
            return true;
        }
    }

    /// <summary>Runtime shield: turns enemy projectiles inside the radius around.</summary>
    public sealed class ReflectShield : MonoBehaviour
    {
        private static readonly Collider2D[] Hits = new Collider2D[32];
        private GameObject _caster;
        private float _radius;
        private float _endsAt;

        public void Setup(GameObject caster, float duration, float radius, Sprite ring, Color color)
        {
            _caster = caster;
            _radius = radius;
            _endsAt = Time.time + duration;
            if (ring == null) return;
            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = ring;
            sr.color = color;
            sr.sortingOrder = 24;
            float size = Mathf.Max(ring.bounds.size.x, ring.bounds.size.y);
            transform.localScale = Vector3.one * (radius * 2f / Mathf.Max(0.01f, size));
            transform.DOScale(transform.localScale * 1.08f, 0.25f).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        private void Update()
        {
            if (Time.time >= _endsAt) { Destroy(gameObject); return; }
            var filter = new ContactFilter2D { useTriggers = true };
            filter.NoFilter();
            int n = Physics2D.OverlapCircle(transform.position, _radius, filter, Hits);
            for (int i = 0; i < n; i++)
            {
                if (Hits[i].TryGetComponent(out Projectile p) && p.IsActive && p.Faction == Faction.Enemy)
                {
                    p.Reflect(Faction.Player, _caster);
                }
            }
        }
    }
}
