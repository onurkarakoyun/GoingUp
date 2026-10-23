using System;
using Elevator.Core.Interaction;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>Hoverable panel area (wall panel, close-up plate or the backdrop around it).</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ElevatorPanelSurface : MonoBehaviour, IWorldClickable
    {
        public event Action<bool> HoverChanged;
        public event Action Clicked;

        public bool IsInteractable => true;
        public void OnPointerEnter() => HoverChanged?.Invoke(true);
        public void OnPointerExit() => HoverChanged?.Invoke(false);
        public void OnPointerClick() => Clicked?.Invoke();
    }
}
