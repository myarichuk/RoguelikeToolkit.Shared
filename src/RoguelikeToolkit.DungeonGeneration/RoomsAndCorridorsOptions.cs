#nullable enable

namespace RoguelikeToolkit.DungeonGeneration
{
    /// <summary>Settings for <see cref="RoomsAndCorridors"/>.</summary>
    public sealed class RoomsAndCorridorsOptions
    {
        /// <summary>Gets or sets how many rooms to aim for, at least 1. There are fewer when they do not fit.</summary>
        public int RoomCount { get; set; } = 12;

        /// <summary>Gets or sets the radius of the smallest room, at least 1. A room of radius 1 has 7 hexes.</summary>
        public int MinRoomRadius { get; set; } = 2;

        /// <summary>Gets or sets the radius of the largest room. Rooms never get larger than the area allows.</summary>
        public int MaxRoomRadius { get; set; } = 4;

        /// <summary>
        /// Gets or sets the chance, from 0 to 1, that a room gets one more corridor than it takes to connect everything. At 0
        /// there is rarely a second way to a room. Higher values give loops, so players can flee and flank.
        /// </summary>
        public double LoopChance { get; set; } = 0.3;
    }
}
