using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Map
{
    public enum MapRoomKind
    {
        /// <summary>Elevator lobby: run starts here, escape ends here.</summary>
        Start,
        /// <summary>Enemies and/or a console puzzle.</summary>
        Normal,
        /// <summary>Behind a cracked wall; hidden on the minimap until the wall breaks.</summary>
        Hidden,
        MiniBoss,
        /// <summary>Pick 1 of 3 passive items.</summary>
        Upgrade,
        /// <summary>Pick 1 of 3 weapons; replaces the current weapon.</summary>
        Weapon,
        /// <summary>Locked wave fight with a big reward.</summary>
        Challenge,
        /// <summary>Sealed until every mini-boss on the floor is dead.</summary>
        EndBoss
    }

    public enum MapRoomContent
    {
        None,
        /// <summary>A fixed wave of enemies; the room clears when all are dead.</summary>
        Arena,
        /// <summary>A console puzzle while enemies keep streaming in.</summary>
        Console,
        /// <summary>A painted puzzle room (Console holds its id: bedroom, chess, cup, abandoned).</summary>
        Puzzle
    }

    public enum MapLinkType
    {
        Door,
        /// <summary>A breakable wall (hidden rooms).</summary>
        CrackedWall
    }

    [Serializable]
    public sealed class MapRoom
    {
        public string Id = "room";
        [Tooltip("Grid cell: x = column (right), y = row (down), as drawn on the design sheet.")]
        public Vector2Int Cell;
        public MapRoomKind Kind = MapRoomKind.Normal;
        public MapRoomContent Content = MapRoomContent.Arena;
        [Tooltip("Console type for Content = Console: wire_match, pressure_valve, memory_relay.")]
        public string Console;
    }

    [Serializable]
    public struct MapLink
    {
        public Vector2Int A;
        public Vector2Int B;
        public MapLinkType Type;
    }

    /// <summary>
    /// Layout of one floor as a grid of rooms plus their connections. The scene builder turns
    /// it into rooms and doors; the minimap draws it at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Map/Floor Map", fileName = "FloorMap_")]
    public sealed class FloorMapSO : ScriptableObject
    {
        public List<MapRoom> Rooms = new List<MapRoom>();
        public List<MapLink> Links = new List<MapLink>();

        public MapRoom Find(Vector2Int cell)
        {
            foreach (MapRoom r in Rooms) if (r.Cell == cell) return r;
            return null;
        }

        public bool AreLinked(Vector2Int a, Vector2Int b, out MapLinkType type)
        {
            foreach (MapLink l in Links)
            {
                if ((l.A == a && l.B == b) || (l.A == b && l.B == a))
                {
                    type = l.Type;
                    return true;
                }
            }
            type = MapLinkType.Door;
            return false;
        }

        public int Count(MapRoomKind kind)
        {
            int n = 0;
            foreach (MapRoom r in Rooms) if (r.Kind == kind) n++;
            return n;
        }
    }
}
