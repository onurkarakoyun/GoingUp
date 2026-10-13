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

        public event Action<ElevatorFloorSO> FloorSelected;

        private void OnEnable()
        {
            foreach (ElevatorButton b in buttons) if (b != null) b.Pressed += OnPressed;
        }

        private void OnDisable()
        {
            foreach (ElevatorButton b in buttons) if (b != null) b.Pressed -= OnPressed;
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
    }
}
