#nullable enable

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// Tells the pathfinding what each hex costs. A walking and a flying monster are two rules over the same map.
    /// Implement it as a <c>readonly struct</c>: calls are then direct, with no boxing and no defensive copies.
    /// </summary>
    public interface IHexCost
    {
        /// <summary>
        /// Returns the cost of stepping into a hex from any neighbor. Only called for hexes inside the area, possibly more
        /// than once per computation, so the answer must not change while one runs.
        /// </summary>
        /// <param name="hex">The hex to enter.</param>
        /// <returns>A positive cost, or 0 when the hex cannot be entered.</returns>
        int CostToEnter(Hex hex);
    }
}
