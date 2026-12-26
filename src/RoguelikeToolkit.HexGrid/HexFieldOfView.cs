#nullable enable

using System;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// Symmetric field of view: if one hex that does not block sight sees another, the other sees it too. Hexes that do
    /// block sight are revealed when any part of them is in view.
    /// <para>
    /// This is Albert Ford's symmetric shadowcasting (https://www.albertford.com/shadowcasting/, CC0) with six 60-degree
    /// sectors in place of four quadrants. Slopes are exact integer fractions, so every platform gets the same answer.
    /// </para>
    /// </summary>
    public static class HexFieldOfView
    {
        private const int Sectors = 6;

        /// <summary>Replaces <paramref name="result"/> with what is visible from a hex.</summary>
        /// <typeparam name="T">The opacity rule; make it a <c>readonly struct</c>.</typeparam>
        /// <param name="map">Tells which hexes block sight. The edge of the area always does.</param>
        /// <param name="origin">The viewer's hex. Always visible, even when it blocks sight itself.</param>
        /// <param name="radius">How many steps the viewer sees; 0 is only its own hex.</param>
        /// <param name="result">Receives the visible hexes. Its area is the map's area.</param>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="radius"/> is negative, or <paramref name="origin"/> is outside the area.</exception>
        public static void Compute<T>(in T map, Hex origin, int radius, HexVisibility result)
            where T : struct, IHexOpacity
        {
            if (result is null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (radius < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "Must not be negative.");
            }

            if (!result.Area.TryGetIndex(origin, out var originIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(origin), origin, "Outside the area.");
            }

            result.Clear();
            result.Reveal(originIndex);

            var center = default(Hex);
            for (var i = 0; i < Sectors; i++)
            {
                // Row d of a sector starts d steps along one spoke and runs d steps parallel to the sector's outer edge,
                // ending on the next spoke. The slope of its column c is c / d, from 0 to 1.
                var spoke = center.Neighbor((HexDirection)i);
                var along = center.Neighbor((HexDirection)((i + 2) % Sectors));
                Scan(map, new Sector(origin, spoke, along), radius, result, 1, new Slope(0, 1), new Slope(1, 1));
            }
        }

        private static void Scan<T>(
            in T map, in Sector sector, int radius, HexVisibility result, int firstRow, Slope start, Slope end)
            where T : struct, IHexOpacity
        {
            // start < end always holds: both are only ever moved to column edges strictly inside the current view. A view with
            // some width touches at least one column of every row, so the inner loop always runs.
            //
            // Written as "row - 1 < radius" so that a radius of int.MaxValue cannot overflow the counter.
            for (var row = firstRow; row - 1 < radius; row++)
            {
                var first = start.FirstColumn(row);
                var last = end.LastColumn(row);

                var hasPrevious = false;
                var previousBlocks = false;
                for (var column = first; column <= last; column++)
                {
                    var hex = sector.HexAt(row, column);
                    var inside = result.Area.TryGetIndex(hex, out var index);
                    var blocks = !inside || map.BlocksSight(hex);

                    // A blocking hex shows as soon as part of it is in view. Any other needs its center in view, which is
                    // what makes sight mutual.
                    if (inside && (blocks || (start.IsAtOrBefore(row, column) && end.IsAtOrAfter(row, column))))
                    {
                        result.Reveal(index);
                    }

                    if (hasPrevious && previousBlocks && !blocks)
                    {
                        start = Slope.LeadingEdge(row, column);
                    }

                    if (hasPrevious && !previousBlocks && blocks)
                    {
                        Scan(map, sector, radius, result, row + 1, start, Slope.LeadingEdge(row, column));
                    }

                    hasPrevious = true;
                    previousBlocks = blocks;
                }

                if (previousBlocks)
                {
                    return;
                }
            }
        }

        private readonly struct Sector
        {
            private readonly Hex _origin;
            private readonly Hex _spoke;
            private readonly Hex _along;

            public Sector(Hex origin, Hex spoke, Hex along)
            {
                _origin = origin;
                _spoke = spoke;
                _along = along;
            }

            public Hex HexAt(int row, int column) => new Hex(
                _origin.Q + (_spoke.Q * row) + (_along.Q * column),
                _origin.R + (_spoke.R * row) + (_along.R * column));
        }

        /// <summary>An exact, non-negative fraction with a positive denominator.</summary>
        private readonly struct Slope
        {
            private readonly long _numerator;
            private readonly long _denominator;

            public Slope(long numerator, long denominator)
            {
                _numerator = numerator;
                _denominator = denominator;
            }

            /// <summary>The slope of the edge a hex shares with the previous column: (column - 1/2) / row.</summary>
            public static Slope LeadingEdge(int row, int column) => new Slope((2L * column) - 1, 2L * row);

            /// <summary>row * slope rounded to the nearest column, ties up.</summary>
            public int FirstColumn(int row) => (int)(((2L * row * _numerator) + _denominator) / (2 * _denominator));

            /// <summary>row * slope rounded to the nearest column, ties down.</summary>
            public int LastColumn(int row) =>
                (int)(((2L * row * _numerator) + _denominator - 1) / (2 * _denominator));

            public bool IsAtOrBefore(int row, int column) => row * _numerator <= column * _denominator;

            public bool IsAtOrAfter(int row, int column) => row * _numerator >= column * _denominator;
        }
    }
}
