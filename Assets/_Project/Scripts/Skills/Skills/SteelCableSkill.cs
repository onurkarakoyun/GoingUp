using Elevator.Combat;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// E: fires a cable in the facing direction. A hit enemy is yanked toward the player;
    /// if it slams into a wall during the pull it takes bonus damage and is stunned.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Steel Cable", fileName = "Skill_SteelCable")]
    public sealed class SteelCableSkill : SkillData
    {
        [Header("Cable")]
        [Min(0.5f)] public float Range = 7f;
        [Min(0.01f)] public float CastRadius = 0.25f;
        [Tooltip("Enemies and walls. The first hit stops the cable.")]
        public LayerMask HitMask = ~0;
        public LayerMask WallMask;

        [Header("Pull")]
        [Min(0f)] public float HitDamage = 6f;
        [Min(0f)] public float PullImpulse = 14f;
        [Min(0f)] public float SlamDamage = 25f;
        [Min(0f)] public float SlamStunSeconds = 1f;
        [Min(0.05f)] public float SlamWindow = 0.6f;

        [Header("Visual")]
        public Material LineMaterial;
        public Color CableColor = new Color(0.85f, 0.85f, 0.9f);
        [Min(0.01f)] public float CableWidth = 0.07f;

        public override bool Execute(GameObject caster)
        {
            Vector2 origin = caster.transform.position;
            Vector2 direction = SkillAim.Facing(caster).normalized;

            RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, CastRadius, direction, Range, HitMask);
            Vector2 end = origin + direction * Range;

            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider.attachedRigidbody != null && hit.collider.attachedRigidbody.gameObject == caster) continue;
                if (hit.collider.isTrigger) continue;

                end = hit.point;
                IDamageable target = FindDamageable(hit.collider);
                if (target != null && target.Faction != Faction.Player && target.IsAlive)
                {
                    Pull(caster, hit, target, direction);
                }
                break; // first solid thing stops the cable
            }

            CableLine.Spawn(origin, end, LineMaterial, CableColor, CableWidth, 0.2f);
            return true;
        }

        private void Pull(GameObject caster, RaycastHit2D hit, IDamageable target, Vector2 direction)
        {
            Vector2 toCaster = -direction;
            target.TakeDamage(new DamageInfo(HitDamage, toCaster, 0f, hit.point, Faction.Player, caster));

            Component targetComponent = (Component)target;
            if (targetComponent.TryGetComponent(out IKnockbackReceiver receiver)) receiver.ApplyKnockback(toCaster * PullImpulse);

            CableSlam slam = targetComponent.gameObject.AddComponent<CableSlam>();
            slam.Init(WallMask, SlamDamage, SlamStunSeconds, SlamWindow, caster);
        }

        private static IDamageable FindDamageable(Collider2D col)
        {
            if (col.TryGetComponent(out IDamageable d)) return d;
            return col.attachedRigidbody != null && col.attachedRigidbody.TryGetComponent(out IDamageable viaBody) ? viaBody : null;
        }
    }
}
