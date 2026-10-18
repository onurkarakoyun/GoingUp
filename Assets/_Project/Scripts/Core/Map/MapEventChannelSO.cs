using Elevator.Core.Events;
using UnityEngine;

namespace Elevator.Core.Map
{
    public enum MapEventType
    {
        Entered,
        Cleared,
        /// <summary>A hidden room's wall broke: show it on the minimap.</summary>
        Revealed
    }

    public readonly struct MapEvent
    {
        public readonly Vector2Int Cell;
        public readonly MapEventType Type;

        public MapEvent(Vector2Int cell, MapEventType type)
        {
            Cell = cell;
            Type = type;
        }
    }

    /// <summary>Room progress for the minimap (rooms raise, HUD listens).</summary>
    [CreateAssetMenu(menuName = "Elevator/Events/Map Event Channel", fileName = "MapEventChannel")]
    public sealed class MapEventChannelSO : EventChannelSO<MapEvent> { }
}
