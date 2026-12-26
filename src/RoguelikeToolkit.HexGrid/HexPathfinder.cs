#nullable enable

using System;
using System.Collections.Generic;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// Finds the cheapest path between two hexes with A*. It owns its scratch memory: reuse one instance per thread, and
    /// once warmed up a search allocates nothing.
    /// <para>
    /// Ties are part of the contract. The same map always gives the same path, on every platform, so replays match.
    /// </para>
    /// </summary>
    public sealed class HexPathfinder
    {
        // A node belongs to the current search when its mark equals the current generation, so a short search on a big map
        // does not pay for clearing the whole map.
        private readonly Node[] _nodes;
        private readonly HexQueue _open = new HexQueue();
        private int _generation;

        /// <summary>Creates a pathfinder.</summary>
        /// <param name="area">The map's area. Paths never leave it.</param>
        public HexPathfinder(HexArea area)
            : this(area, 0)
        {
        }

        internal HexPathfinder(HexArea area, int generation)
        {
            Area = area;
            _nodes = new Node[area.Count];
            _generation = generation;
        }

        /// <summary>Gets the map's area.</summary>
        public HexArea Area { get; }

        /// <summary>Finds the cheapest path. The cost of a path is the sum of the hexes entered, so not of the start.</summary>
        /// <typeparam name="T">The cost rule; make it a <c>readonly struct</c>.</typeparam>
        /// <param name="cost">Tells what each hex costs to enter. It is never asked about the start.</param>
        /// <param name="start">Where to leave from. It may be a hex that cannot be entered, such as the mover's own.</param>
        /// <param name="goal">Where to go. Without a path if it cannot be entered.</param>
        /// <param name="minimumCost">
        /// The lowest cost, at least 1, that the rule gives any hex that can be entered. The closer it is to the truth, the
        /// fewer hexes are searched; a value above it would give wrong paths, so that throws.
        /// </param>
        /// <param name="path">
        /// Receives the hexes to step on in order, replacing what it held: without the start, ending with the goal. Empty when
        /// there is no path, and when the start is the goal.
        /// </param>
        /// <param name="totalCost">The cost of the path, or 0 when there is none.</param>
        /// <returns>True when there is a path. The start always reaches itself.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="minimumCost"/> is below 1, or a hex is outside the area.</exception>
        /// <exception cref="InvalidOperationException">The rule gave a cost other than 0 below <paramref name="minimumCost"/>.</exception>
        /// <exception cref="OverflowException">The cost of a path does not fit an int.</exception>
        public bool TryFindPath<T>(in T cost, Hex start, Hex goal, int minimumCost, List<Hex> path, out int totalCost)
            where T : struct, IHexCost
        {
            if (path is null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (minimumCost < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumCost), minimumCost, "Must be at least 1.");
            }

            if (!Area.TryGetIndex(start, out var startIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(start), start, "Outside the area.");
            }

            if (!Area.TryGetIndex(goal, out var goalIndex))
            {
                throw new ArgumentOutOfRangeException(nameof(goal), goal, "Outside the area.");
            }

            path.Clear();
            totalCost = 0;
            if (start == goal)
            {
                return true;
            }

            // Otherwise a closed goal would only be found out after searching everything around the start.
            if (CostToEnter(cost, goal, minimumCost) == 0)
            {
                return false;
            }

            StartSearch();
            _nodes[startIndex] = new Node(_generation, 0, default);
            _open.Enqueue(new HexQueue.Entry(0, 0, startIndex));

            while (_open.TryDequeue(out var entry))
            {
                if (entry.Index == goalIndex)
                {
                    totalCost = _nodes[goalIndex].Cost;
                    WritePath(start, goal, path);
                    return true;
                }

                // A hex is queued again each time a cheaper way to it turns up. Only the last entry still counts.
                var costSoFar = _nodes[entry.Index].Cost;
                if (entry.Total - entry.Remaining != costSoFar)
                {
                    continue;
                }

                var hex = Area.HexAt(entry.Index);
                for (var direction = HexDirection.East; direction <= HexDirection.SouthEast; direction++)
                {
                    var next = hex.Neighbor(direction);
                    if (!Area.TryGetIndex(next, out var nextIndex))
                    {
                        continue;
                    }

                    var step = CostToEnter(cost, next, minimumCost);
                    if (step == 0)
                    {
                        continue;
                    }

                    var nextCost = checked(costSoFar + step);
                    ref var node = ref _nodes[nextIndex];
                    if (node.Generation == _generation && node.Cost <= nextCost)
                    {
                        continue;
                    }

                    node = new Node(_generation, nextCost, direction);
                    var remaining = (long)Hex.Distance(next, goal) * minimumCost;
                    _open.Enqueue(new HexQueue.Entry(nextCost + remaining, remaining, nextIndex));
                }
            }

            return false;
        }

        private static int CostToEnter<T>(in T cost, Hex hex, int minimumCost)
            where T : struct, IHexCost
        {
            var step = cost.CostToEnter(hex);
            if (step != 0 && step < minimumCost)
            {
                throw new InvalidOperationException(FormattableString.Invariant(
                    $"Entering {hex} costs {step}, which is below the minimum cost of {minimumCost}."));
            }

            return step;
        }

        private void StartSearch()
        {
            _open.Clear();
            if (_generation == int.MaxValue)
            {
                Array.Clear(_nodes, 0, _nodes.Length);
                _generation = 0;
            }

            _generation++;
        }

        private void WritePath(Hex start, Hex goal, List<Hex> path)
        {
            for (var hex = goal; hex != start;)
            {
                path.Add(hex);
                Area.TryGetIndex(hex, out var index);
                hex = hex.Neighbor((HexDirection)(((int)_nodes[index].Arrival + 3) % 6));
            }

            path.Reverse();
        }

        private readonly struct Node
        {
            public Node(int generation, int cost, HexDirection arrival)
            {
                Generation = generation;
                Cost = cost;
                Arrival = arrival;
            }

            public int Generation { get; }

            public int Cost { get; }

            /// <summary>Gets the direction of the step that entered this hex.</summary>
            public HexDirection Arrival { get; }
        }
    }
}
