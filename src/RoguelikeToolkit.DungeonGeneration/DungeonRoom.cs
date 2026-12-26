#nullable enable

using RoguelikeToolkit.HexGrid;

namespace RoguelikeToolkit.DungeonGeneration
{
    /// <summary>A hexagonal room: every hex within <see cref="Radius"/> steps of <see cref="Center"/>.</summary>
    public readonly struct DungeonRoom
    {
        /// <summary>Creates a room.</summary>
        /// <param name="center">The middle hex.</param>
        /// <param name="radius">Steps from the center to the outermost floor.</param>
        public DungeonRoom(Hex center, int radius)
        {
            Center = center;
            Radius = radius;
        }

        /// <summary>Gets the middle hex.</summary>
        public Hex Center { get; }

        /// <summary>Gets the number of steps from the center to the outermost floor.</summary>
        public int Radius { get; }

        /// <summary>Returns whether a hex is part of the room's floor. Its walls and doors are not.</summary>
        /// <param name="hex">Any hex.</param>
        /// <returns>True when the hex is in the room.</returns>
        public bool Contains(Hex hex) => Hex.Distance(Center, hex) <= Radius;
    }
}
