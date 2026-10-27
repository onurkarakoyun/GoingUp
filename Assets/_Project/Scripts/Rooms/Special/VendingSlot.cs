using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>One compartment behind a <see cref="VendingMachine"/>'s glass: shows the stock until it is dispensed.</summary>
    public sealed class VendingSlot : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private SpriteRenderer highlight;

        internal void SetIcon(Sprite sprite, float worldSize)
        {
            if (highlight != null) highlight.enabled = false;
            if (icon == null) return;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            if (sprite == null) return;
            float size = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            if (size > 0f) icon.transform.localScale = Vector3.one * (worldSize / size);
        }

        /// <summary>The product left the compartment (it now sits on the floor).</summary>
        internal void Empty()
        {
            if (icon == null) return;
            icon.transform.DOKill();
            icon.transform.DOScale(Vector3.zero, 0.15f).SetLink(gameObject).OnComplete(() => icon.enabled = false);
        }
    }
}
