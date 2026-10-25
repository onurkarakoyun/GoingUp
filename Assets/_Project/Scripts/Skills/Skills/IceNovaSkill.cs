using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// Q: frost burst around you. The first hit freezes an enemy solid; hitting a frozen enemy
    /// again shatters it for heavy damage. Strong, so it is only offered from floor 2 on.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Ice Nova", fileName = "Skill_IceNova")]
    public sealed class IceNovaSkill : SkillData
    {
        [Header("Frost")]
        [Min(0.1f)] public float Radius = 3f;
        [Min(0f)] public float FreezeSeconds = 3f;
        [Tooltip("After the freeze thaws, a second burst still counts as shattering for this long.")]
        [Min(0f)] public float ShatterGrace = 1.5f;
        public LayerMask TargetMask = ~0;

        [Header("Shatter")]
        [Min(0f)] public float ShatterDamage = 40f;
        [Tooltip("Extra damage as a share of the target's max health (keeps it useful on big enemies).")]
        [Range(0f, 1f)] public float ShatterMaxHealthShare = 0.2f;
        [Tooltip("Bosses take this share of the max-health part.")]
        [Range(0f, 1f)] public float BossShareScale = 0.25f;

        [Header("Feedback")]
        public Sprite RingSprite;
        public Color RingColor = new Color(0.6f, 0.9f, 1f, 0.85f);
        public Color ShatterColor = new Color(0.85f, 0.97f, 1f, 1f);
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest Shake = new CameraShakeRequest(0.15f, 0.15f);

        private static readonly Collider2D[] Hits = new Collider2D[64];

        public override bool Execute(GameObject caster)
        {
            Vector2 origin = caster.transform.position;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = TargetMask, useTriggers = false };
            int count = Physics2D.OverlapCircle(origin, Radius, filter, Hits);

            var seen = new HashSet<GameObject>();
            for (int i = 0; i < count; i++)
            {
                Health health = Hits[i].GetComponentInParent<Health>();
                if (health == null || !health.IsAlive || health.Faction == Faction.Player || !seen.Add(health.gameObject)) continue;
                GameObject target = health.gameObject;

                if (target.TryGetComponent(out FrostMark mark) && mark.Active)
                {
                    Shatter(caster, health, origin);
                    Object.Destroy(mark);
                    continue;
                }
                if (target.TryGetComponent(out IStunnable stunnable)) stunnable.Stun(FreezeSeconds);
                if (mark == null) mark = target.AddComponent<FrostMark>();
                mark.Until = Time.time + FreezeSeconds + ShatterGrace;
            }

            PulseRing.Spawn(origin, Radius, RingSprite, RingColor, 0.3f);
            if (CameraShake != null) CameraShake.Raise(Shake);
            return true;
        }

        private void Shatter(GameObject caster, Health health, Vector2 origin)
        {
            bool boss = health.name.Contains("Boss") || health.Max >= 400f;
            float share = ShatterMaxHealthShare * (boss ? BossShareScale : 1f);
            float damage = ShatterDamage + health.Max * share;
            Vector2 at = health.transform.position;
            Vector2 dir = (at - origin).normalized;
            health.TakeDamage(new DamageInfo(damage, dir, 6f, at, Faction.Player, caster));
            PulseRing.Spawn(at, 0.9f, RingSprite, ShatterColor, 0.25f);
        }
    }

    /// <summary>Marks an enemy as frozen by Ice Nova (the next burst shatters it).</summary>
    public sealed class FrostMark : MonoBehaviour
    {
        public float Until;
        public bool Active => Time.time < Until;

        private void Update()
        {
            if (!Active) Destroy(this);
        }
    }
}
