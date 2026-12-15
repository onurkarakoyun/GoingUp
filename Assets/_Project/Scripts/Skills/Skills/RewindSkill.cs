using Elevator.Combat;
using Elevator.Core;
using Elevator.Rooms;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>
    /// Rewinderfly: flies you back to where you entered the previous room. Only when no enemy
    /// is close (it is for backtracking through cleared rooms, not for escaping a fight).
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Rewind", fileName = "Skill_Rewind")]
    public sealed class RewindSkill : SkillData
    {
        [Tooltip("No rewind while a living enemy is this close.")]
        [Min(0f)] public float SafeRadius = 12f;
        public LayerMask EnemyMask = ~0;

        private static readonly Collider2D[] Hits = new Collider2D[32];

        public override bool CanUse(GameObject caster)
        {
            if (caster == null || RunBonuses.RoomTrail.Count < 2 || RoomTransition.IsRunning) return false;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = EnemyMask, useTriggers = false };
            int n = Physics2D.OverlapCircle(caster.transform.position, SafeRadius, filter, Hits);
            for (int i = 0; i < n; i++)
            {
                Health h = Hits[i].GetComponentInParent<Health>();
                if (h != null && h.IsAlive && h.Faction != Faction.Player) return false;
            }
            return true;
        }

        public override bool Execute(GameObject caster)
        {
            if (!CanUse(caster)) return false;
            var trail = RunBonuses.RoomTrail;

            Vector3 to = trail[trail.Count - 2];
            // Drop this room and the target: the room change below adds the target back.
            trail.RemoveRange(trail.Count - 2, 2);
            var body = caster.GetComponent<Rigidbody2D>();
            if (caster.TryGetComponent(out IStunnable stun)) stun.Stun(RoomTransition.FadeOut + RoomTransition.Hold);
            RoomTransition.Play(() =>
            {
                if (body != null) { body.position = to; body.linearVelocity = Vector2.zero; }
                caster.transform.position = new Vector3(to.x, to.y, caster.transform.position.z);
                Physics2D.SyncTransforms();
                Elevator.Core.Timing.GameTime.ClearEffects();
                Elevator.Core.Events.FeelEvents.RaiseRoomChanged();
            });
            return true;
        }
    }
}
