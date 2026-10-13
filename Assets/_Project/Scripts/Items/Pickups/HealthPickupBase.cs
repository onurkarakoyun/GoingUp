using DG.Tweening;
using Elevator.Combat;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>
    /// Trigger pickup collected by the player faction. Subclasses decide the effect.
    /// Placeholder until the ItemBase / StatModifierSystem milestone.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class HealthPickupBase : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float bobDuration = 0.8f;

        private bool _collected;

        protected virtual void Start()
        {
            if (visual == null) visual = transform;
            visual.DOLocalMoveY(visual.localPosition.y + bobHeight, bobDuration)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;

            Component owner = other.attachedRigidbody != null ? other.attachedRigidbody : (Component)other;
            if (!owner.TryGetComponent(out IDamageable damageable) || damageable.Faction != Faction.Player) return;
            if (!owner.TryGetComponent(out IHealable healable)) return;
            if (!CanApply(damageable)) return;

            _collected = true;
            Apply(healable);

            GetComponent<Collider2D>().enabled = false;
            visual.DOKill();
            visual.DOScale(Vector3.zero, 0.18f).SetEase(Ease.InBack).SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
        }

        protected virtual bool CanApply(IDamageable target) => target.IsAlive;
        protected abstract void Apply(IHealable target);
    }
}
