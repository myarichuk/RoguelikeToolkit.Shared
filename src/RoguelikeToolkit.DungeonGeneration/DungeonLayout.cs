#nullable enable

using System.Collections.Generic;
using RoguelikeToolkit.HexGrid;

namespace RoguelikeToolkit.DungeonGeneration
{
    /// <summary>
    /// The structure of a generated dungeon. It says where the rooms are, not what lives in them: that is up to the game.
    /// </summary>
    public sealed class DungeonLayout
    {
        internal DungeonLayout(HexGrid<DungeonCell> cells, IReadOnlyList<DungeonRoom> rooms, Hex entrance, Hex exit)
        {
            Cells = cells;
            Rooms = rooms;
            Entrance = entrance;
            Exit = exit;
        }

        /// <summary>Gets the map. Its outermost hexes are always walls.</summary>
        public HexGrid<DungeonCell> Cells { get; }

        /// <summary>Gets the rooms, at least one. They never touch each other.</summary>
        public IReadOnlyList<DungeonRoom> Rooms { get; }

        /// <summary>Gets where the player arrives: a floor hex in a room.</summary>
        public Hex Entrance { get; }

        /// <summary>Gets the way onwards: the hex, among all rooms, that is the longest walk from the entrance.</summary>
        public Hex Exit { get; }
    }
}
