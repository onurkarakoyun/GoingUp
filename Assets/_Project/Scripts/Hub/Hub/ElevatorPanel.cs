using System;
using System.Collections.Generic;
using Elevator.Core.Save;
using TMPro;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>Owns the floor buttons and the small floor display. Pure view + input relay.</summary>
    public sealed class ElevatorPanel : MonoBehaviour
    {
        [SerializeField] private RunStateSO runState;
        [SerializeField] private List<ElevatorButton> buttons = new List<ElevatorButton>();
        [SerializeField] private TMP_Text display;

        [Header("Hover")]
        [SerializeField] private ElevatorPanelSurface surface;
        [SerializeField] private WorldHoverOutline outline;

        private readonly HashSet<object> _hoverSources = new HashSet<object>();

        public event Action<ElevatorFloorSO> FloorSelected;

        public IReadOnlyList<ElevatorButton> Buttons => buttons;

        private void OnEnable()
        {
            foreach (ElevatorButton b in buttons)
            {
                if (b == null) continue;
                b.Pressed += OnPressed;
                b.HoverChanged += OnButtonHover;
            }
            if (surface != null) surface.HoverChanged += OnSurfaceHover;
        }

        private void OnDisable()
        {
            foreach (ElevatorButton b in buttons)
            {
                if (b == null) continue;
                b.Pressed -= OnPressed;
                b.HoverChanged -= OnButtonHover;
            }
            if (surface != null) surface.HoverChanged -= OnSurfaceHover;
            _hoverSources.Clear();
            if (outline != null) outline.Show(false);
        }

        private void Start() => Refresh();

        public void Refresh()
        {
            foreach (ElevatorButton b in buttons)
            {
                if (b == null || b.Floor == null) continue;
                b.SetState(FloorAvailability.Evaluate(b.Floor, runState));
            }
            SetDisplay(runState != null && runState.HasActiveRun ? runState.Data.CurrentFloor.ToString() : "--");
        }

        public void SetDisplay(string text)
        {
            if (display != null) display.text = text;
        }

        private void OnPressed(ElevatorButton button) => FloorSelected?.Invoke(button.Floor);

        // Panel outline stays on while the pointer is anywhere over the plate or its buttons.
        private void OnButtonHover(ElevatorButton button, bool on) => SetHover(button, on);
        private void OnSurfaceHover(bool on) => SetHover(this, on);

        private void SetHover(object source, bool on)
        {
            if (on) _hoverSources.Add(source);
            else _hoverSources.Remove(source);
            if (outline != null) outline.Show(_hoverSources.Count > 0);
        }
    }
}
