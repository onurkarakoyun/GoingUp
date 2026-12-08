using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Feel;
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
        private SpriteRenderer _art;
        private SpriteRenderer _halo;
        private SpriteRenderer _shadow;
        private float _nextTwinkle;

        /// <summary>Colour of the glow and sparkles (shared FxKit palette).</summary>
        protected virtual Color GlowColor => FxKit.Mint;

        protected virtual void Start()
        {
            if (visual == null) visual = transform;
            _art = visual.GetComponentInChildren<SpriteRenderer>();
            BuildLook();
            visual.DOLocalMoveY(visual.localPosition.y + bobHeight, bobDuration)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            // Gentle heartbeat, so it reads as "life" and not as a sticker on the floor.
            visual.DOScale(visual.localScale * 1.1f, 0.14f).SetLoops(2, LoopType.Yoyo).SetEase(Ease.OutQuad)
                .SetDelay(0.9f).SetLink(gameObject).OnComplete(Heartbeat);
            _nextTwinkle = Time.time + Random.Range(0.2f, 0.8f);
        }

        private void Heartbeat()
        {
            if (_collected || visual == null) return;
            visual.DOScale(visual.localScale * 1.1f, 0.12f).SetLoops(4, LoopType.Yoyo).SetEase(Ease.OutQuad)
                .SetDelay(1.1f).SetLink(gameObject).OnComplete(Heartbeat);
        }

        private void BuildLook()
        {
            if (_art == null) return;
            int layer = _art.sortingLayerID, order = _art.sortingOrder;
            float size = _art.sprite != null ? Mathf.Max(_art.bounds.size.x, _art.bounds.size.y) : 0.6f;
            // Soft contact shadow stays on the floor while the heart bobs above it.
            _shadow = FxKit.Spawn("Shadow", FxKit.Disc, (Vector2)transform.position + Vector2.down * size * 0.5f,
                                  FxKit.Alpha(FxKit.Ink, 0.35f), layer, order - 2);
            _shadow.transform.SetParent(transform, true);
            _shadow.transform.localScale = new Vector3(size * 0.9f, size * 0.32f, 1f);
            _shadow.transform.DOScale(new Vector3(size * 0.75f, size * 0.26f, 1f), bobDuration)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            _halo = FxKit.Spawn("Halo", FxKit.Glow, visual.position, FxKit.Alpha(GlowColor, 0.5f), layer, order - 1);
            _halo.transform.SetParent(visual, true);
            _halo.transform.localScale = Vector3.one * size * 2.6f / Mathf.Max(0.01f, visual.lossyScale.x);
            _halo.transform.DOScale(_halo.transform.localScale * 1.15f, 0.9f).SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine).SetLink(gameObject);
        }

        protected virtual void Update()
        {
            if (_collected || _art == null || Time.time < _nextTwinkle) return;
            _nextTwinkle = Time.time + Random.Range(0.5f, 1.1f);
            Vector2 at = (Vector2)visual.position + Random.insideUnitCircle * 0.35f;
            FxKit.Twinkle(at, GlowColor, 0.22f, _art.sortingLayerID, _art.sortingOrder + 1, Vector2.up * 0.25f);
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
            int layer = _art != null ? _art.sortingLayerID : 0, order = _art != null ? _art.sortingOrder : 8;
            FxKit.Burst(visual.position, GlowColor, 0.55f, layer, order + 1, 7);
            if (_shadow != null) FxKit.FadeTo(_shadow, 0f, 0.15f);
            visual.DOKill();
            DOTween.Sequence().SetLink(gameObject)
                .Append(visual.DOScale(visual.localScale * 1.4f, 0.08f).SetEase(Ease.OutQuad))
                .Join(visual.DOLocalMoveY(visual.localPosition.y + 0.35f, 0.2f).SetEase(Ease.OutQuad))
                .Append(visual.DOScale(Vector3.zero, 0.14f).SetEase(Ease.InBack))
                .OnComplete(() => Destroy(gameObject));
        }

        protected virtual bool CanApply(IDamageable target) => target.IsAlive;
        protected abstract void Apply(IHealable target);
    }
}
