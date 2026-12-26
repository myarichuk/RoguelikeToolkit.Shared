#nullable enable

using System;
using System.Collections.Generic;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// The cheapest way to the nearest goal from every hex at once, also known as a Dijkstra map. Twenty goblins chasing
    /// one player need one computation, not twenty searches.
    /// <para>
    /// Ties are part of the contract: the same map and goals always give the same steps, on every platform. Reuse one
    /// instance; once warmed up it allocates nothing.
    /// </para>
    /// </summary>
    public sealed class HexGoalMap
    {
        private readonly Node[] _nodes;
        private readonly HexQueue _open = new HexQueue();
        private readonly List<Goal> _goals = new List<Goal>();

        /// <summary>Creates a map without goals.</summary>
        /// <param name="area">The map's area. Paths never leave it.</param>
        public HexGoalMap(HexArea area)
        {
            Area = area;
            _nodes = new Node[area.Count];
        }

        private enum NodeKind : byte
        {
            Unreached = 0,
            Goal,
            OnTheWay,
        }

        /// <summary>Gets the map's area.</summary>
        public HexArea Area { get; }

        /// <summary>Forgets the goals and the last computation.</summary>
        public void Clear()
        {
            _goals.Clear();
            Array.Clear(_nodes, 0, _nodes.Length);
        }

        /// <summary>
        /// Adds a goal for the next <see cref="Compute{T}"/>. Goals stay until <see cref="Clear"/>, so a map whose walls
        /// changed can be computed again.
        /// </summary>
        /// <param name="hex">The hex to reach. The lowest value counts when it is added more than once.</param>
        /// <param name="value">
        /// Added to the cost of reaching this goal, so a higher value makes it less attractive. May be negative.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="hex"/> is outside the area.</exception>
        public void AddGoal(Hex hex, int value = 0)
        {
            if (!Area.TryGetIndex(hex, out var index))
            {
                throw new ArgumentOutOfRangeException(nameof(hex), hex, "Outside the area.");
            }

            _goals.Add(new Goal(index, value));
        }

        /// <summary>Works out the way to the goals from every hex, replacing the last computation.</summary>
        /// <typeparam name="T">The cost rule; make it a <c>readonly struct</c>.</typeparam>
        /// <param name="cost">
        /// Tells what each hex costs to enter. A goal that cannot be entered draws nobody, so when chasing someone the rule
        /// must let their hex be entered.
        /// </param>
        /// <exception cref="InvalidOperationException">The rule gave a negative cost.</exception>
        /// <exception cref="OverflowException">A total does not fit an int.</exception>
        public void Compute<T>(in T cost)
            where T : struct, IHexCost
        {
            Array.Clear(_nodes, 0, _nodes.Length);
            _open.Clear();
            foreach (var goal in _goals)
            {
                Improve(goal.Index, new Node(NodeKind.Goal, goal.Value, default));
            }

            // Runs backwards, from the goals outwards. So a step costs what it takes to enter the hex being expanded.
            while (_open.TryDequeue(out var entry))
            {
                var total = _nodes[entry.Index].Total;
                if (entry.Total != total)
                {
                    continue;
                }

                var hex = Area.HexAt(entry.Index);
                var step = cost.CostToEnter(hex);
                if (step < 0)
                {
                    throw new InvalidOperationException(FormattableString.Invariant($"Entering {hex} costs {step}, which is negative."));
                }

                // Nobody can pass through this hex, but whoever already stands on it can still leave.
                if (step == 0)
                {
                    continue;
                }

                var nextTotal = checked(total + step);
                for (var direction = HexDirection.East; direction <= HexDirection.SouthEast; direction++)
                {
                    if (Area.TryGetIndex(hex.Neighbor(direction), out var index))
                    {
                        var back = (HexDirection)(((int)direction + 3) % 6);
                        Improve(index, new Node(NodeKind.OnTheWay, nextTotal, back));
                    }
                }
            }
        }

        /// <summary>
        /// Returns the total cost of going from a hex to the goal that is cheapest to reach, including that goal's value.
        /// </summary>
        /// <param name="from">Any hex, also outside <see cref="Area"/>, or one that cannot be entered.</param>
        /// <param name="totalCost">The total, or 0 when no goal can be reached.</param>
        /// <returns>True when a goal can be reached from the hex, or it is one.</returns>
        public bool TryGetCost(Hex from, out int totalCost)
        {
            if (Area.TryGetIndex(from, out var index) && _nodes[index].Kind != NodeKind.Unreached)
            {
                totalCost = _nodes[index].Total;
                return true;
            }

            totalCost = 0;
            return false;
        }

        /// <summary>Returns the first step from a hex towards the goal that is cheapest to reach.</summary>
        /// <param name="from">Any hex, also outside <see cref="Area"/>, or one that cannot be entered.</param>
        /// <param name="next">The neighbor to step to, or <paramref name="from"/> itself when there is no step to take.</param>
        /// <returns>False when no goal can be reached, or when staying on this goal is cheapest.</returns>
        public bool TryGetNext(Hex from, out Hex next)
        {
            if (Area.TryGetIndex(from, out var index) && _nodes[index].Kind == NodeKind.OnTheWay)
            {
                next = from.Neighbor(_nodes[index].Next);
                return true;
            }

            next = from;
            return false;
        }

        private void Improve(int index, in Node candidate)
        {
            ref var node = ref _nodes[index];
            if (node.Kind == NodeKind.Unreached || candidate.Total < node.Total)
            {
                node = candidate;
                _open.Enqueue(new HexQueue.Entry(candidate.Total, 0, index));
            }
        }

        private readonly struct Goal
        {
            public Goal(int index, int value)
            {
                Index = index;
                Value = value;
            }

            public int Index { get; }

            public int Value { get; }
        }

        private readonly struct Node
        {
            private readonly byte _next;

            public Node(NodeKind kind, int total, HexDirection next)
            {
                Kind = kind;
                Total = total;
                _next = (byte)next;
            }

            public int Total { get; }

            public NodeKind Kind { get; }

            public HexDirection Next => (HexDirection)_next;
        }
    }
}
