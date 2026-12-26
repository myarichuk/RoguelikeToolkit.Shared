#nullable enable

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// The six neighbors of a hex, counter-clockwise from east. The numeric order is a contract: adding 3 modulo 6
    /// gives the opposite direction, and saved values stay valid.
    /// </summary>
    public enum HexDirection
    {
        /// <summary>Q + 1.</summary>
        East = 0,

        /// <summary>Q + 1, R - 1.</summary>
        NorthEast = 1,

        /// <summary>R - 1.</summary>
        NorthWest = 2,

        /// <summary>Q - 1.</summary>
        West = 3,

        /// <summary>Q - 1, R + 1.</summary>
        SouthWest = 4,

        /// <summary>R + 1.</summary>
        SouthEast = 5,
    }
}
