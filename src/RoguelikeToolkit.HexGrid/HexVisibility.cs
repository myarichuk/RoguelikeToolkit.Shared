#nullable enable

using System;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// The hexes seen by the last <see cref="HexFieldOfView.Compute{T}"/> into it. Reuse one instance per viewer or per
    /// thread: clearing it is O(1) and computing into it allocates nothing.
    /// </summary>
    public sealed class HexVisibility
    {
        // A hex is visible when its mark equals the current generation, so clearing is just moving to the next one.
        private readonly int[] _marks;
        private int _generation;

        /// <summary>Creates an empty result.</summary>
        /// <param name="area">The map's area. Hexes outside it are never visible.</param>
        public HexVisibility(HexArea area)
            : this(area, 1)
        {
        }

        internal HexVisibility(HexArea area, int generation)
        {
            Area = area;
            _marks = new int[area.Count];
            _generation = generation;
        }

        /// <summary>Gets the map's area.</summary>
        public HexArea Area { get; }

        /// <summary>Returns whether a hex was seen.</summary>
        /// <param name="hex">Any hex, also outside <see cref="Area"/>.</param>
        /// <returns>True when the last computation revealed it.</returns>
        public bool IsVisible(Hex hex) => Area.TryGetIndex(hex, out var index) && _marks[index] == _generation;

        /// <summary>Forgets everything seen.</summary>
        public void Clear()
        {
            if (_generation == int.MaxValue)
            {
                Array.Clear(_marks, 0, _marks.Length);
                _generation = 0;
            }

            _generation++;
        }

        internal void Reveal(int index) => _marks[index] = _generation;
    }
}
