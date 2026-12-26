#nullable enable

using System;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>One value per hex of an area, in a single array.</summary>
    /// <typeparam name="T">The value stored for each hex.</typeparam>
    public sealed class HexGrid<T>
    {
        private readonly T[] _cells;

        /// <summary>Creates a grid with every hex at <c>default</c>.</summary>
        /// <param name="area">The hexes to cover.</param>
        public HexGrid(HexArea area)
        {
            Area = area;
            _cells = new T[area.Count];
        }

        /// <summary>Gets the hexes this grid covers.</summary>
        public HexArea Area { get; }

        /// <summary>Gets all values in <see cref="HexArea"/> index order, for saving and bulk work.</summary>
        public Span<T> Cells => _cells;

        /// <summary>Gets a reference to the value of a hex, so structs can be changed in place.</summary>
        /// <param name="hex">A hex inside <see cref="Area"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="hex"/> is outside <see cref="Area"/>.</exception>
        public ref T this[Hex hex]
        {
            get
            {
                if (!Area.TryGetIndex(hex, out var index))
                {
                    throw new ArgumentOutOfRangeException(nameof(hex), hex, "Outside the grid's area.");
                }

                return ref _cells[index];
            }
        }
    }
}
