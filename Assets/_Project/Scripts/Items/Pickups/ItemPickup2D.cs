using System;
using DG.Tweening;
using Elevator.Core.Interaction;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>World pickup for a passive item. Shows the item icon; collected on touch.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ItemPickup2D : MonoBehaviour, IChoiceOption
    {
        [SerializeField] private ItemData item;
        [SerializeField] private SpriteRenderer iconRenderer;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private float iconWorldSize = 0.8f;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float bobDuration = 0.9f;

        private bool _collected;

        public ItemData Item => item;

        /// <summary>Taken by the player (for pick-1-of-N groups).</summary>
        public event Action<IChoiceOption> Chosen;

        public void SetItem(ItemData newItem)
        {
            item = newItem;
            ApplyVisual();
        }

        private void Start()
        {
            ApplyVisual();
            if (iconRenderer != null)
            {
                Transform t = iconRenderer.transform;
                t.DOLocalMoveY(t.localPosition.y + bobHeight, bobDuration)
                    .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            }
        }

        private void ApplyVisual()
        {
            if (iconRenderer == null || item == null) return;
            iconRenderer.sprite = item.Icon;
            if (item.Icon != null)
            {
                float size = Mathf.Max(item.Icon.bounds.size.x, item.Icon.bounds.size.y);
                if (size > 0f) iconRenderer.transform.localScale = Vector3.one * (iconWorldSize / size);
            }
            name = $"ItemPickup_{item.Id}";
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || item == null) return;

            IItemCollector collector = null;
            if (other.attachedRigidbody != null) other.attachedRigidbody.TryGetComponent(out collector);
            if (collector == null) other.TryGetComponent(out collector);
            if (collector == null || !collector.TryCollect(item)) return;

            _collected = true;
            Chosen?.Invoke(this);
            GetComponent<Collider2D>().enabled = false;
            if (shadow != null) shadow.enabled = false;

            Transform visual = iconRenderer != null ? iconRenderer.transform : transform;
            visual.DOKill();
            DOTween.Sequence()
                .Append(visual.DOScale(visual.localScale * 1.5f, 0.12f).SetEase(Ease.OutQuad))
                .Append(visual.DOScale(Vector3.zero, 0.18f).SetEase(Ease.InBack))
                .SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
        }

        /// <summary>Another option of the group was taken: sink away without giving anything.</summary>
        public void Withdraw()
        {
            if (_collected) return;
            _collected = true;
            GetComponent<Collider2D>().enabled = false;
            if (shadow != null) shadow.enabled = false;
            Transform visual = iconRenderer != null ? iconRenderer.transform : transform;
            visual.DOKill();
            DOTween.Sequence()
                .Append(visual.DOScale(Vector3.zero, 0.35f).SetEase(Ease.InBack))
                .SetLink(gameObject)
                .OnComplete(() => Destroy(gameObject));
            if (iconRenderer != null)
            {
                DOTween.To(() => iconRenderer.color, c => iconRenderer.color = c, new Color(0.3f, 0.3f, 0.3f, 0f), 0.35f)
                    .SetTarget(iconRenderer).SetLink(gameObject);
            }
        }
    }
}
