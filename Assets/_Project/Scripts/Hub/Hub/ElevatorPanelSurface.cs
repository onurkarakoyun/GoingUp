using System;
using Elevator.Core.Interaction;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>Hoverable panel plate (background). Clicks do nothing; buttons sit on top of it.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ElevatorPanelSurface : MonoBehaviour, IWorldClickable
    {
        public event Action<bool> HoverChanged;

        public bool IsInteractable => true;
        public void OnPointerEnter() => HoverChanged?.Invoke(true);
        public void OnPointerExit() => HoverChanged?.Invoke(false);
        public void OnPointerClick() { }
    }
}
