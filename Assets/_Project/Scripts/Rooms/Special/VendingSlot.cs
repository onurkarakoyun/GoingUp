using DG.Tweening;
using Elevator.Core.Interaction;
using TMPro;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>One compartment of a <see cref="VendingMachine"/>: icon + price tag, hover/click target.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class VendingSlot : MonoBehaviour, IWorldClickable
    {
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private SpriteRenderer highlight;
        [SerializeField] private TMP_Text price;

        private VendingMachine _machine;
        private int _index;
        private bool _gone;

        public bool IsInteractable => !_gone && _machine != null && _machine.SlotInteractable;

        internal void Bind(VendingMachine machine, int index)
        {
            _machine = machine;
            _index = index;
            SetHighlight(false);
        }

        internal void SetIcon(Sprite sprite, float worldSize)
        {
            if (icon == null) return;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            if (sprite == null) return;
            float size = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            if (size > 0f) icon.transform.localScale = Vector3.one * (worldSize / size);
        }

        internal void SetPrice(string text)
        {
            if (price != null) price.text = text;
        }

        internal void SetHighlight(bool on)
        {
            if (highlight != null) highlight.enabled = on;
            if (icon != null && !_gone)
            {
                icon.transform.DOKill();
                icon.transform.DOLocalMoveY(on ? 0.04f : 0f, 0.12f).SetLink(gameObject);
            }
        }

        /// <summary>Bought: the product drops out of the compartment.</summary>
        internal void Dispense()
        {
            _gone = true;
            SetHighlight(false);
            if (price != null) price.enabled = false;
            if (icon == null) return;
            Transform t = icon.transform;
            t.DOKill();
            DOTween.Sequence()
                .Append(t.DOLocalMoveY(-0.9f, 0.35f).SetEase(Ease.InQuad))
                .Join(t.DOScale(Vector3.zero, 0.35f).SetEase(Ease.InBack))
                .SetLink(gameObject);
        }

        /// <summary>Another compartment was bought: this one locks (greyed out).</summary>
        internal void Withdraw()
        {
            _gone = true;
            SetHighlight(false);
            if (icon != null) icon.color = new Color(0.35f, 0.35f, 0.35f, 0.7f);
            if (price != null) price.color = new Color(0.45f, 0.42f, 0.38f);
        }

        public void OnPointerEnter() => _machine?.OnSlotHover(_index, true);
        public void OnPointerExit() => _machine?.OnSlotHover(_index, false);
        public void OnPointerClick() => _machine?.OnSlotClicked(_index);
    }
}
