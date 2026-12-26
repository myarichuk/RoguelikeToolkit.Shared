namespace RoguelikeToolkit.HexGrid.Tests;

public sealed class HexPathfinderTests
{
    private static readonly HexArea Area = new(20, 20);

    // The oracle relaxes every hex until nothing changes. It shares no queue, heuristic or tie rule with the real thing.
    [Theory]
    [InlineData(1, 6)]
    [InlineData(3, 6)]
    [InlineData(5, 5)]
    public void Path_IsWalkable_AndAsCheapAsTheBruteForceAnswer(int lowest, int highest)
    {
        var pathfinder = new HexPathfinder(Area);
        var path = new List<Hex>();
        var found = 0;
        var blocked = 0;
        for (var seed = 0; seed < 100; seed++)
        {
            var random = new Random(seed);
            var costs = Costs.Random(Area, random, 35, lowest, highest);
            var start = Area.HexAt(random.Next(Area.Count));
            var goal = Area.HexAt(random.Next(Area.Count));
            var expected = Costs.BruteForce(costs, (goal, 0))[start];

            var success = pathfinder.TryFindPath(new Costs(costs), start, goal, lowest, path, out var total);

            Assert.Equal(expected.HasValue, success);
            Assert.Equal(expected ?? 0, total);
            if (!success)
            {
                blocked++;
                Assert.Empty(path);
                continue;
            }

            found++;
            Assert.Equal(total, path.Sum(hex => costs[hex]));
            Assert.Equal(goal, path.Prepend(start).Last());
            Assert.All(path.Prepend(start).Zip(path), step => Assert.Equal(1, Hex.Distance(step.First, step.Second)));
            Assert.All(path, hex => Assert.NotEqual(0, costs[hex]));
        }

        Assert.True(found > 20 && blocked > 20, $"{found} found, {blocked} blocked");
    }

    // Replays store decisions, not paths, so which of several equal paths wins may only change in a major version.
    [Fact]
    public void Ties_AreAContract()
    {
        var path = new List<Hex>();

        new HexPathfinder(Area).TryFindPath(new Costs(Costs.Open(Area)), new Hex(2, 2), new Hex(4, 5), 1, path, out _);

        Assert.Equal(new[] { new Hex(3, 2), new Hex(4, 2), new Hex(4, 3), new Hex(4, 4), new Hex(4, 5) }, path);
    }

    [Fact]
    public void EarlierSearches_DoNotChangeTheResult()
    {
        var reused = new HexPathfinder(Area, int.MaxValue - 5);
        var path = new List<Hex>();
        var expected = new List<Hex>();
        for (var seed = 0; seed < 20; seed++)
        {
            var random = new Random(seed);
            var costs = new Costs(Costs.Random(Area, random, 20, 1, 4));
            var start = Area.HexAt(random.Next(Area.Count));
            var goal = Area.HexAt(random.Next(Area.Count));

            var success = reused.TryFindPath(costs, start, goal, 1, path, out var total);

            Assert.Equal(new HexPathfinder(Area).TryFindPath(costs, start, goal, 1, expected, out var expectedTotal), success);
            Assert.Equal(expectedTotal, total);
            Assert.Equal(expected, path);
        }
    }

    [Fact]
    public void Start_IsNeverAsked_ButTheGoalMustBeOpen()
    {
        var costs = Costs.Open(Area);
        var closed = new Hex(3, 3);
        var open = new Hex(4, 3);
        costs[closed] = 0;
        var pathfinder = new HexPathfinder(Area);
        var path = new List<Hex> { default };

        Assert.True(pathfinder.TryFindPath(new Costs(costs), closed, open, 1, path, out var total));
        Assert.Equal(1, total);
        Assert.Equal(new[] { open }, path);

        Assert.False(pathfinder.TryFindPath(new Costs(costs), open, closed, 1, path, out total));
        Assert.Equal(0, total);
        Assert.Empty(path);

        path.Add(open);
        Assert.True(pathfinder.TryFindPath(new Costs(costs), closed, closed, 1, path, out total));
        Assert.Equal(0, total);
        Assert.Empty(path);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void CostBelowTheMinimum_Throws(int cost)
    {
        var costs = Costs.Open(Area);
        costs.Cells.Fill(2);
        costs[new Hex(3, 2)] = cost;

        Assert.Throws<InvalidOperationException>(() =>
            new HexPathfinder(Area).TryFindPath(new Costs(costs), new Hex(2, 2), new Hex(8, 2), 2, new List<Hex>(), out _));
    }

    [Fact]
    public void HugeCosts_ThrowInsteadOfWrappingAround()
    {
        var costs = Costs.Open(Area);
        costs.Cells.Fill(int.MaxValue);
        var pathfinder = new HexPathfinder(Area);
        var path = new List<Hex>();

        Assert.True(pathfinder.TryFindPath(new Costs(costs), new Hex(2, 2), new Hex(3, 2), int.MaxValue, path, out var total));
        Assert.Equal(int.MaxValue, total);
        Assert.Throws<OverflowException>(() =>
            pathfinder.TryFindPath(new Costs(costs), new Hex(2, 2), new Hex(4, 2), int.MaxValue, path, out _));
    }

    [Fact]
    public void WarmedUp_AllocatesNothing()
    {
        var costs = new Costs(Costs.Open(Area));
        var pathfinder = new HexPathfinder(Area);
        var path = new List<Hex>();
        pathfinder.TryFindPath(costs, new Hex(0, 0), Area.HexAt(Area.Count - 1), 1, path, out _);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            pathfinder.TryFindPath(costs, new Hex(0, 0), Area.HexAt(Area.Count - 1), 1, path, out _);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void BadArguments_Throw()
    {
        var costs = new Costs(Costs.Open(Area));
        var pathfinder = new HexPathfinder(Area);
        var path = new List<Hex>();
        var inside = new Hex(0, 0);
        var outside = new Hex(-1, 0);

        Assert.Equal(Area, pathfinder.Area);
        Assert.Throws<ArgumentNullException>(() => pathfinder.TryFindPath(costs, inside, inside, 1, null!, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => pathfinder.TryFindPath(costs, inside, inside, 0, path, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => pathfinder.TryFindPath(costs, outside, inside, 1, path, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => pathfinder.TryFindPath(costs, inside, outside, 1, path, out _));
    }
}

public sealed class HexGoalMapTests
{
    private static readonly HexArea Area = new(20, 20);

    [Fact]
    public void EveryHex_HasTheBruteForceCost_AndFollowingTheStepsPaysExactlyThat()
    {
        var map = new HexGoalMap(Area);
        for (var seed = 0; seed < 40; seed++)
        {
            var random = new Random(seed);
            var costs = Costs.Random(Area, random, 35, 1, 6);
            var goals = Enumerable.Range(0, 4).Select(_ => (Hex: Area.HexAt(random.Next(Area.Count)), Value: random.Next(-10, 11))).ToArray();
            var expected = Costs.BruteForce(costs, goals);

            map.Clear();
            foreach (var goal in goals)
            {
                map.AddGoal(goal.Hex, goal.Value);
            }

            map.Compute(new Costs(costs));

            for (var i = 0; i < Area.Count; i++)
            {
                var from = Area.HexAt(i);
                Assert.Equal(expected[from].HasValue, map.TryGetCost(from, out var total));
                Assert.Equal(expected[from] ?? 0, total);

                var paid = 0;
                var hex = from;
                while (map.TryGetNext(hex, out var next))
                {
                    Assert.Equal(1, Hex.Distance(hex, next));
                    Assert.NotEqual(0, costs[next]);
                    paid += costs[next];
                    hex = next;
                }

                if (expected[from].HasValue)
                {
                    Assert.Contains((hex, total - paid), goals);
                }
            }
        }
    }

    [Fact]
    public void Ties_AreAContract()
    {
        var map = new HexGoalMap(Area);
        map.AddGoal(new Hex(4, 5));
        map.Compute(new Costs(Costs.Open(Area)));

        var steps = new List<Hex>();
        for (var hex = new Hex(2, 2); map.TryGetNext(hex, out hex);)
        {
            steps.Add(hex);
        }

        Assert.Equal(new[] { new Hex(3, 2), new Hex(4, 2), new Hex(4, 3), new Hex(4, 4), new Hex(4, 5) }, steps);
    }

    [Fact]
    public void Goals_StayUntilCleared()
    {
        var costs = Costs.Open(Area);
        var goal = new Hex(5, 5);
        var from = new Hex(8, 5);
        var map = new HexGoalMap(Area);
        map.AddGoal(goal);
        Assert.False(map.TryGetCost(from, out _));

        map.Compute(new Costs(costs));
        Assert.True(map.TryGetCost(from, out var total));
        Assert.Equal(3, total);

        costs[new Hex(6, 5)] = 10;
        map.Compute(new Costs(costs));
        Assert.True(map.TryGetCost(from, out total));
        Assert.Equal(4, total);

        map.Clear();
        Assert.False(map.TryGetCost(from, out _));
        map.Compute(new Costs(costs));
        Assert.False(map.TryGetCost(goal, out _));
    }

    [Fact]
    public void OnAGoal_ThereIsNoStep()
    {
        var goal = new Hex(5, 5);
        var map = new HexGoalMap(Area);
        map.AddGoal(goal);
        map.Compute(new Costs(Costs.Open(Area)));

        Assert.False(map.TryGetNext(goal, out var next));
        Assert.Equal(goal, next);
        Assert.True(map.TryGetCost(goal, out var total));
        Assert.Equal(0, total);
    }

    [Fact]
    public void ClosedHexes_CanBeLeft_ButAClosedGoalDrawsNobody()
    {
        var costs = Costs.Open(Area);
        var goal = new Hex(5, 5);
        var goblin = new Hex(8, 5);
        costs[goblin] = 0;
        var map = new HexGoalMap(Area);
        map.AddGoal(goal);

        map.Compute(new Costs(costs));
        Assert.True(map.TryGetNext(goblin, out var next));
        Assert.Equal(new Hex(7, 5), next);

        costs[goal] = 0;
        map.Compute(new Costs(costs));
        Assert.False(map.TryGetNext(goblin, out _));
    }

    [Fact]
    public void OutsideTheArea_NothingIsReached_AndNoGoalFits()
    {
        var outside = new Hex(-1, 0);
        var map = new HexGoalMap(Area);

        Assert.Equal(Area, map.Area);
        Assert.False(map.TryGetCost(outside, out _));
        Assert.False(map.TryGetNext(outside, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => map.AddGoal(outside));
    }

    [Fact]
    public void BadCosts_Throw()
    {
        var costs = Costs.Open(Area);
        var map = new HexGoalMap(Area);
        map.AddGoal(new Hex(5, 5), 1);

        costs.Cells.Fill(-1);
        Assert.Throws<InvalidOperationException>(() => map.Compute(new Costs(costs)));
        costs.Cells.Fill(int.MaxValue);
        Assert.Throws<OverflowException>(() => map.Compute(new Costs(costs)));
    }

    [Fact]
    public void WarmedUp_AllocatesNothing()
    {
        var costs = new Costs(Costs.Open(Area));
        var map = new HexGoalMap(Area);
        map.AddGoal(new Hex(5, 5));
        map.Compute(costs);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            map.Compute(costs);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}

internal readonly struct Costs(HexGrid<int> costs) : IHexCost
{
    public int CostToEnter(Hex hex) => costs[hex];

    public static HexGrid<int> Open(HexArea area)
    {
        var costs = new HexGrid<int>(area);
        costs.Cells.Fill(1);
        return costs;
    }

    public static HexGrid<int> Random(HexArea area, Random random, int wallPercent, int lowest, int highest)
    {
        var costs = new HexGrid<int>(area);
        foreach (ref var cell in costs.Cells)
        {
            cell = random.Next(100) < wallPercent ? 0 : random.Next(lowest, highest + 1);
        }

        return costs;
    }

    /// <summary>The cost of going from each hex to its cheapest goal, or null. Bellman-Ford: slow, and hard to get wrong.</summary>
    public static HexGrid<int?> BruteForce(HexGrid<int> costs, params (Hex Hex, int Value)[] goals)
    {
        var best = new HexGrid<int?>(costs.Area);
        foreach (var (hex, value) in goals)
        {
            best[hex] = Math.Min(best[hex] ?? int.MaxValue, value);
        }

        for (var changed = true; changed;)
        {
            changed = false;
            for (var i = 0; i < costs.Area.Count; i++)
            {
                foreach (var direction in Enum.GetValues<HexDirection>())
                {
                    var next = costs.Area.HexAt(i).Neighbor(direction);
                    if (costs.Area.TryGetIndex(next, out var index)
                        && costs.Cells[index] > 0
                        && best.Cells[index] + costs.Cells[index] is { } total
                        && (best.Cells[i] is not { } known || total < known))
                    {
                        best.Cells[i] = total;
                        changed = true;
                    }
                }
            }
        }

        return best;
    }
}
