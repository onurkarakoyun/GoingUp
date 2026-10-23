using Elevator.Core.Interaction;
using UnityEngine;

namespace Elevator.Input
{
    /// <summary>
    /// Routes mouse hover and click to IWorldClickable colliders under the cursor.
    /// One per scene; works alongside shooting (the shooter ignores clicks over these layers).
    /// </summary>
    public sealed class WorldPointerRaycaster : MonoBehaviour
    {
        [SerializeField] private InputReaderSO input;
        [SerializeField] private Camera pointerCamera;
        [SerializeField] private LayerMask clickableMask = ~0;

        private IWorldClickable _hovered;
        private readonly Collider2D[] _hits = new Collider2D[8];
        private ContactFilter2D _filter;

        private void Awake()
        {
            _filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = clickableMask };
        }

        private void OnEnable()
        {
            input.EnableGameplay();
            input.PrimaryClicked += OnClick;
        }

        private void OnDisable()
        {
            input.PrimaryClicked -= OnClick;
            SetHovered(null);
        }

        private void Update()
        {
            SetHovered(WorldInteraction.IsLocked ? null : FindUnderPointer());
        }

        private void OnClick()
        {
            if (Elevator.Core.Timing.GameTime.IsPaused || WorldInteraction.IsLocked) return;
            IWorldClickable target = FindUnderPointer();
            if (target != null && target.IsInteractable) target.OnPointerClick();
        }

        private IWorldClickable FindUnderPointer()
        {
            if (pointerCamera == null) pointerCamera = Camera.main;
            if (pointerCamera == null) return null;

            Vector2 world = pointerCamera.ScreenToWorldPoint(input.PointerScreenPosition);
            int count = Physics2D.OverlapPoint(world, _filter, _hits);
            IWorldClickable best = null;
            float bestArea = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var clickable = _hits[i].GetComponentInParent<IWorldClickable>();
                if (clickable == null) continue;
                Transform modal = WorldInteraction.ModalRoot;
                if (modal != null && !_hits[i].transform.IsChildOf(modal)) continue;
                // Overlapping targets (a button on a panel): the smallest collider wins.
                Vector3 size = _hits[i].bounds.size;
                float area = size.x * size.y;
                if (area < bestArea)
                {
                    bestArea = area;
                    best = clickable;
                }
            }
            return best;
        }

        private void SetHovered(IWorldClickable next)
        {
            if (ReferenceEquals(next, _hovered)) return;
            if (_hovered is Object oldObj && oldObj != null) _hovered.OnPointerExit();
            _hovered = next;
            if (_hovered != null && _hovered.IsInteractable) _hovered.OnPointerEnter();
        }
    }
}
