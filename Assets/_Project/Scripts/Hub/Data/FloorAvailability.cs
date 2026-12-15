using Elevator.Core.Save;

namespace Elevator.Hub
{
    public enum FloorButtonState
    {
        /// <summary>Repair part not installed: empty socket, not clickable.</summary>
        Missing,
        /// <summary>Installed but not reachable right now (wrong run phase, not next floor).</summary>
        Locked,
        Available
    }

    /// <summary>
    /// Single place for "which floor buttons work". Rules:
    /// - Button is installed when it needs no repair item, or the run has that item, or an
    ///   earlier run escaped with it.
    /// - Tutorial/Practice: only without an active run.
    /// - Run floors: floor 1 starts a run; during a run only the next floor
    ///   (HighestClearedFloor + 1) can be entered.
    /// </summary>
    public static class FloorAvailability
    {
        public static FloorButtonState Evaluate(ElevatorFloorSO floor, RunStateSO run)
        {
            RunSaveData data = run != null && run.HasActiveRun ? run.Data : null;

            bool installed = string.IsNullOrEmpty(floor.RequiredRepairItemId) ||
                             (data != null && data.RepairItemIds.Contains(floor.RequiredRepairItemId)) ||
                             RunHistory.HasRepairItem(floor.RequiredRepairItemId);
            if (!installed) return FloorButtonState.Missing;
            if (floor.UnderConstruction) return FloorButtonState.Locked;

            if (floor.PreRunOnly) return data == null ? FloorButtonState.Available : FloorButtonState.Locked;

            int nextFloor = data == null ? 1 : data.HighestClearedFloor + 1;
            return floor.FloorNumber == nextFloor ? FloorButtonState.Available : FloorButtonState.Locked;
        }
    }
}
