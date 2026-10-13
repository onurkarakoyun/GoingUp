using System.Collections.Generic;
using Elevator.Combat;
using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Q: expanding pulse that stuns every stunnable target in range.</summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/EMP Stun", fileName = "Skill_EMP")]
    public sealed class EmpStunSkill : SkillData
    {
        [Header("Pulse")]
        [Min(0.1f)] public float Radius = 3f;
        [Min(0f)] public float StunSeconds = 2.5f;
        public LayerMask TargetMask = ~0;

        [Header("Feedback")]
        public Sprite RingSprite;
        public Color RingColor = new Color(0.45f, 0.9f, 1f, 0.8f);
        public CameraShakeChannelSO CameraShake;
        public CameraShakeRequest Shake = new CameraShakeRequest(0.18f, 0.15f);
        public bool LogHits = true;

        private static readonly Collider2D[] Hits = new Collider2D[64];

        public override bool Execute(GameObject caster)
        {
            Vector2 origin = caster.transform.position;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = TargetMask, useTriggers = false };
            int count = Physics2D.OverlapCircle(origin, Radius, filter, Hits);

            var stunned = new HashSet<IStunnable>();
            for (int i = 0; i < count; i++)
            {
                IStunnable target = Hits[i].GetComponentInParent<IStunnable>();
                if (target == null || !stunned.Add(target)) continue;
                target.Stun(StunSeconds);
            }

            if (LogHits) Debug.Log($"[EMP] Stunned {stunned.Count} target(s) for {StunSeconds:0.#}s.");
            PulseRing.Spawn(origin, Radius, RingSprite, RingColor, 0.3f);
            if (CameraShake != null) CameraShake.Raise(Shake);
            return true;
        }
    }
}
