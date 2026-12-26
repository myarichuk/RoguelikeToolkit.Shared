#nullable enable

using System;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// A hex in axial coordinates. <see cref="Q"/> grows to the east and <see cref="R"/> to the south-east, for hexes
    /// drawn with a point at the top and the y axis pointing down.
    /// </summary>
    public readonly struct Hex : IEquatable<Hex>
    {
        /// <summary>Creates a hex from its axial coordinates.</summary>
        /// <param name="q">The column axis.</param>
        /// <param name="r">The row axis.</param>
        public Hex(int q, int r)
        {
            Q = q;
            R = r;
        }

        /// <summary>Gets the column axis.</summary>
        public int Q { get; }

        /// <summary>Gets the row axis.</summary>
        public int R { get; }

        /// <summary>Gets the third cube coordinate, always <c>-Q - R</c>.</summary>
        public int S => -Q - R;

        /// <summary>Adds two hexes as vectors.</summary>
        /// <param name="left">The first hex.</param>
        /// <param name="right">The second hex.</param>
        /// <returns>The component-wise sum.</returns>
        public static Hex operator +(Hex left, Hex right) => new Hex(left.Q + right.Q, left.R + right.R);

        /// <summary>Subtracts two hexes as vectors.</summary>
        /// <param name="left">The first hex.</param>
        /// <param name="right">The second hex.</param>
        /// <returns>The component-wise difference.</returns>
        public static Hex operator -(Hex left, Hex right) => new Hex(left.Q - right.Q, left.R - right.R);

        /// <summary>Compares two hexes.</summary>
        /// <param name="left">The first hex.</param>
        /// <param name="right">The second hex.</param>
        /// <returns>True when both have the same coordinates.</returns>
        public static bool operator ==(Hex left, Hex right) => left.Equals(right);

        /// <summary>Compares two hexes.</summary>
        /// <param name="left">The first hex.</param>
        /// <param name="right">The second hex.</param>
        /// <returns>True when the coordinates differ.</returns>
        public static bool operator !=(Hex left, Hex right) => !left.Equals(right);

        /// <summary>Counts the steps between two hexes on an open map.</summary>
        /// <param name="a">The first hex.</param>
        /// <param name="b">The second hex.</param>
        /// <returns>The number of steps, 0 for the same hex.</returns>
        public static int Distance(Hex a, Hex b)
        {
            var delta = a - b;
            return Math.Max(Math.Abs(delta.Q), Math.Max(Math.Abs(delta.R), Math.Abs(delta.S)));
        }

        /// <summary>Returns the adjacent hex in a direction.</summary>
        /// <param name="direction">The direction to step in.</param>
        /// <returns>The hex one step away.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="direction"/> is not a defined direction.</exception>
        public Hex Neighbor(HexDirection direction)
        {
            switch (direction)
            {
                case HexDirection.East: return new Hex(Q + 1, R);
                case HexDirection.NorthEast: return new Hex(Q + 1, R - 1);
                case HexDirection.NorthWest: return new Hex(Q, R - 1);
                case HexDirection.West: return new Hex(Q - 1, R);
                case HexDirection.SouthWest: return new Hex(Q - 1, R + 1);
                case HexDirection.SouthEast: return new Hex(Q, R + 1);
                default: throw new ArgumentOutOfRangeException(nameof(direction), direction, "Not a hex direction.");
            }
        }

        /// <inheritdoc/>
        public bool Equals(Hex other) => Q == other.Q && R == other.R;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Hex other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Q, R);

        /// <inheritdoc/>
        public override string ToString() => FormattableString.Invariant($"({Q}, {R})");
    }
}
