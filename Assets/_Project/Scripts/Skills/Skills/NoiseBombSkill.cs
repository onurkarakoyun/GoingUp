using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Single use: a blast that hurts every enemy in the room.</summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Noise Bomb", fileName = "Skill_NoiseBomb")]
    public sealed class NoiseBombSkill : SkillData
    {
        [Tooltip("Big enough to cover any room.")]
        [Min(0.1f)] public float Radius = 14f;
        [Min(0f)] public float Damage = 45f;
        public LayerMask TargetMask = ~0;
        public Sprite RingSprite;
        public Color RingColor = new Color(1f, 0.85f, 0.2f, 0.85f);
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest Shake = new CameraShakeRequest(0.4f, 0.35f);

        private static readonly Collider2D[] Hits = new Collider2D[128];

        public override bool Execute(GameObject caster)
        {
            Vector2 origin = caster.transform.position;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = TargetMask, useTriggers = false };
            int count = Physics2D.OverlapCircle(origin, Radius, filter, Hits);
            var hit = new HashSet<Health>();
            for (int i = 0; i < count; i++)
            {
                Health h = Hits[i].GetComponentInParent<Health>();
                if (h == null || !h.IsAlive || h.Faction == Faction.Player || !hit.Add(h)) continue;
                h.TakeDamage(new DamageInfo(Damage, Vector2.zero, 0f, origin, Faction.Player, caster));
            }
            PulseRing.Spawn(origin, Radius, RingSprite, RingColor, 0.5f);
            if (CameraShake != null) CameraShake.Raise(Shake);
            return true;
        }
    }
}
