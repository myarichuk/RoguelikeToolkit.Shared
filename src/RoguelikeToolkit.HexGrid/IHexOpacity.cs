#nullable enable

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// Tells the field of view which hexes block sight. Implement it as a <c>readonly struct</c>: calls are then direct,
    /// with no boxing and no defensive copies.
    /// </summary>
    public interface IHexOpacity
    {
        /// <summary>
        /// Returns whether a hex blocks sight. Only called for hexes inside the area, possibly more than once per
        /// computation, so the answer must not change while one runs.
        /// </summary>
        /// <param name="hex">The hex to test.</param>
        /// <returns>True for walls, closed doors and the like.</returns>
        bool BlocksSight(Hex hex);
    }
}
