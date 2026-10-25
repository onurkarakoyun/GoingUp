using System.Collections.Generic;
using DG.Tweening;
using Elevator.Combat;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>E: drops a snap trap at your feet. The first enemy to step on it is caught (stunned, hurt).</summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Snap Trap", fileName = "Skill_SnapTrap")]
    public sealed class SnapTrapSkill : SkillData
    {
        [Min(1)] public int MaxTraps = 2;
        [Min(0f)] public float ArmSeconds = 0.4f;
        [Min(0.1f)] public float TriggerRadius = 0.6f;
        [Min(0f)] public float StunSeconds = 2.5f;
        [Min(0f)] public float Damage = 15f;
        [Min(1f)] public float Lifetime = 25f;
        public LayerMask TargetMask = ~0;
        public Sprite TrapSprite;
        [Min(0.1f)] public float TrapSize = 0.8f;

        public override bool Execute(GameObject caster)
        {
            SnapTrap.Place(caster, this);
            return true;
        }
    }

    public sealed class SnapTrap : MonoBehaviour
    {
        private static readonly List<SnapTrap> Active = new List<SnapTrap>();
        private static readonly Collider2D[] Hits = new Collider2D[8];
        private SnapTrapSkill _cfg;
        private GameObject _caster;
        private float _armedAt, _dieAt;
        private bool _sprung;

        public static void Place(GameObject caster, SnapTrapSkill cfg)
        {
            Active.RemoveAll(t => t == null);
            while (Active.Count >= cfg.MaxTraps) { Destroy(Active[0].gameObject); Active.RemoveAt(0); }

            var go = new GameObject("SnapTrap");
            go.transform.position = caster.transform.position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = cfg.TrapSprite;
            sr.sortingOrder = 6;
            sr.color = new Color(1f, 1f, 1f, 0.6f); // dim until armed
            if (cfg.TrapSprite != null) go.transform.localScale = Vector3.one * (cfg.TrapSize / Mathf.Max(0.01f, cfg.TrapSprite.bounds.size.y));
            var trap = go.AddComponent<SnapTrap>();
            trap._cfg = cfg;
            trap._caster = caster;
            trap._armedAt = Time.time + cfg.ArmSeconds;
            trap._dieAt = Time.time + cfg.Lifetime;
            Active.Add(trap);
        }

        private void Update()
        {
            if (_sprung) return;
            if (Time.time >= _dieAt) { Destroy(gameObject); return; }
            if (Time.time < _armedAt) return;
            var sr = GetComponent<SpriteRenderer>();
            if (sr.color.a < 1f) sr.color = Color.white;

            var filter = new ContactFilter2D { useLayerMask = true, layerMask = _cfg.TargetMask, useTriggers = false };
            int n = Physics2D.OverlapCircle(transform.position, _cfg.TriggerRadius, filter, Hits);
            for (int i = 0; i < n; i++)
            {
                Health h = Hits[i].GetComponentInParent<Health>();
                if (h == null || !h.IsAlive || h.Faction == Faction.Player) continue;
                Spring(h);
                return;
            }
        }

        private void Spring(Health target)
        {
            _sprung = true;
            if (target.TryGetComponent(out IStunnable s)) s.Stun(_cfg.StunSeconds);
            target.TakeDamage(new DamageInfo(_cfg.Damage, Vector2.zero, 0f, transform.position, Faction.Player, _caster));
            transform.position = target.transform.position;
            transform.DOPunchScale(transform.localScale * 0.5f, 0.25f, 6, 0.5f).SetLink(gameObject);
            Destroy(gameObject, _cfg.StunSeconds);
        }
    }
}
