using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>One floor as the elevator sees it: its button, unlock requirement and mirror look.</summary>
    [CreateAssetMenu(menuName = "Elevator/Hub/Elevator Floor", fileName = "Floor_")]
    public sealed class ElevatorFloorSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("-2 Tutorial, -1 Practice, 1..4 run floors, 5 final boss.")]
        public int FloorNumber = 1;
        public string Label = "1";
        [TextArea(1, 2)] public string DisplayName = "Floor 1";

        [Header("Rules")]
        [Tooltip("Tutorial / Practice: only selectable when no run is active.")]
        public bool PreRunOnly;
        [Tooltip("Repair item that installs this button. Empty = always installed.")]
        public string RequiredRepairItemId;
        [Tooltip("No scene built yet: the button shows but never works.")]
        public bool UnderConstruction;

        [Header("Mirror Reflection")]
        public Color MirrorTint = new Color(0.35f, 0.6f, 0.9f);
        public Color MirrorFog = new Color(0.1f, 0.15f, 0.25f);
        public Sprite MirrorDoorFrame;
        [Tooltip("A room of this floor, seen through the mirror's doorway when the doors open.")]
        public Sprite Preview;
    }
}
