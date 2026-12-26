#nullable enable

using System;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// A block of hexes that looks rectangular on screen: every odd row is shifted half a hex to the east. The area starts
    /// at hex (0, 0), its top-left corner.
    /// <para>
    /// Indexes run row by row from the top-left. That order is part of the contract, because save files depend on it.
    /// </para>
    /// </summary>
    public readonly struct HexArea : IEquatable<HexArea>
    {
        /// <summary>Creates an area.</summary>
        /// <param name="width">Hexes per row, at least 1.</param>
        /// <param name="height">Number of rows, at least 1.</param>
        /// <exception cref="ArgumentOutOfRangeException">A side is below 1, or the area has more hexes than an array can index.</exception>
        public HexArea(int width, int height)
        {
            if (width < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "Must be at least 1.");
            }

            if (height < 1 || (long)width * height > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "Must be at least 1, and width * height must fit an int.");
            }

            Width = width;
            Height = height;
        }

        /// <summary>Gets the number of hexes per row.</summary>
        public int Width { get; }

        /// <summary>Gets the number of rows.</summary>
        public int Height { get; }

        /// <summary>Gets the number of hexes; valid indexes are <c>0..Count-1</c>.</summary>
        public int Count => Width * Height;

        /// <summary>Compares two areas.</summary>
        /// <param name="left">The first area.</param>
        /// <param name="right">The second area.</param>
        /// <returns>True when both have the same size.</returns>
        public static bool operator ==(HexArea left, HexArea right) => left.Equals(right);

        /// <summary>Compares two areas.</summary>
        /// <param name="left">The first area.</param>
        /// <param name="right">The second area.</param>
        /// <returns>True when the sizes differ.</returns>
        public static bool operator !=(HexArea left, HexArea right) => !left.Equals(right);

        /// <summary>Converts a hex to its index.</summary>
        /// <param name="hex">The hex to look up.</param>
        /// <param name="index">The index, or -1 when the hex is outside.</param>
        /// <returns>True when the hex is inside the area.</returns>
        public bool TryGetIndex(Hex hex, out int index)
        {
            var column = (long)hex.Q + (hex.R >> 1);
            if (hex.R < 0 || hex.R >= Height || column < 0 || column >= Width)
            {
                index = -1;
                return false;
            }

            index = (hex.R * Width) + (int)column;
            return true;
        }

        /// <summary>Converts an index back to its hex.</summary>
        /// <param name="index">An index in <c>0..Count-1</c>.</param>
        /// <returns>The hex at that index.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is outside the area.</exception>
        public Hex HexAt(int index)
        {
            if (index < 0 || index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "Outside the area.");
            }

            var row = index / Width;
            return new Hex((index % Width) - (row >> 1), row);
        }

        /// <inheritdoc/>
        public bool Equals(HexArea other) => Width == other.Width && Height == other.Height;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is HexArea other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Width, Height);
    }
}
