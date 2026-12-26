namespace RoguelikeToolkit.HexGrid.Tests;

public sealed class HexFieldOfViewTests
{
    private static readonly HexArea Area = new(33, 33);
    private static readonly Hex Center = Area.HexAt((16 * 33) + 16);

    // ---- contracts, on random maps --------------------------------------------------------------------------------

    [Theory]
    [InlineData(5)]
    [InlineData(20)]
    [InlineData(35)]
    [InlineData(50)]
    public void Sight_IsMutual_BetweenAllOpenHexes(int wallPercent)
    {
        for (var seed = 0; seed < 3; seed++)
        {
            var walls = RandomWalls(seed, wallPercent);
            var open = Enumerable.Range(0, Area.Count).Where(i => !walls.Cells[i]).Select(Area.HexAt).ToArray();
            var sees = new HashSet<(Hex From, Hex To)>();
            var result = new HexVisibility(Area);
            foreach (var from in open)
            {
                HexFieldOfView.Compute(new Walls(walls), from, 9, result);
                sees.UnionWith(open.Where(result.IsVisible).Select(to => (from, to)));
            }

            Assert.NotEmpty(sees);
            Assert.DoesNotContain(sees, pair => !sees.Contains((pair.To, pair.From)));
        }
    }

    // Shadowcasting is clever; this oracle is not. It walks the center-to-center line row by row and looks at the walls.
    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(40)]
    public void OpenHexes_AreVisible_ExactlyWhenTheCenterLineIsClear(int wallPercent)
    {
        for (var seed = 100; seed < 120; seed++)
        {
            var walls = RandomWalls(seed, wallPercent);
            walls[Center] = false;
            var result = Compute(walls, Center, 14);

            for (var i = 0; i < Area.Count; i++)
            {
                var target = Area.HexAt(i);
                if (walls[target] || Hex.Distance(Center, target) > 14)
                {
                    continue;
                }

                Assert.True(
                    LineIsClear(walls, Center, target) == result.IsVisible(target),
                    $"seed {seed}: {target} visible = {result.IsVisible(target)}");
            }
        }
    }

    [Fact]
    public void OnlyHexesWithinTheRadius_AreVisible()
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var result = Compute(RandomWalls(seed, 15), Center, 6);

            Assert.All(Visible(result), hex => Assert.InRange(Hex.Distance(Center, hex), 0, 6));
        }
    }

    // ---- shapes ---------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 7)]
    [InlineData(10, 331)]
    public void OpenMap_ShowsTheWholeDisc(int radius, int expected) =>
        Assert.Equal(expected, Visible(Compute(NoWalls(), Center, radius)).Count);

    [Fact]
    public void HugeRadius_StopsAtTheEdge() =>
        Assert.Equal(Area.Count, Visible(Compute(NoWalls(), Center, int.MaxValue)).Count);

    [Theory]
    [InlineData(HexDirection.East)]
    [InlineData(HexDirection.NorthEast)]
    [InlineData(HexDirection.NorthWest)]
    [InlineData(HexDirection.West)]
    [InlineData(HexDirection.SouthWest)]
    [InlineData(HexDirection.SouthEast)]
    public void Pillar_IsSeen_AndHidesWhatIsStraightBehindIt(HexDirection direction)
    {
        var walls = NoWalls();
        var pillar = Center.Neighbor(direction).Neighbor(direction);
        walls[pillar] = true;

        var result = Compute(walls, Center, 6);

        Assert.True(result.IsVisible(Center.Neighbor(direction)));
        Assert.True(result.IsVisible(pillar));
        for (var hex = pillar.Neighbor(direction); Hex.Distance(Center, hex) <= 6; hex = hex.Neighbor(direction))
        {
            Assert.False(result.IsVisible(hex));
        }
    }

    [Fact]
    public void ClosedRoom_ShowsAllItsWallsFromEverywhereInside_AndNothingBeyond()
    {
        var walls = NoWalls();
        for (var i = 0; i < Area.Count; i++)
        {
            walls.Cells[i] = Hex.Distance(Center, Area.HexAt(i)) == 5;
        }

        for (var i = 0; i < Area.Count; i++)
        {
            var viewer = Area.HexAt(i);
            if (Hex.Distance(Center, viewer) < 5)
            {
                Assert.Equal(91, Visible(Compute(walls, viewer, 20)).Count);
            }
        }
    }

    [Fact]
    public void ViewerInsideAWall_StillSeesOut()
    {
        var walls = NoWalls();
        walls[Center] = true;

        Assert.Equal(37, Visible(Compute(walls, Center, 3)).Count);
    }

    // ---- the result object ----------------------------------------------------------------------------------------

    [Fact]
    public void Compute_ReplacesThePreviousResult()
    {
        var result = new HexVisibility(Area);
        Assert.Empty(Visible(result));

        HexFieldOfView.Compute(new Walls(NoWalls()), new Hex(0, 0), 2, result);
        HexFieldOfView.Compute(new Walls(NoWalls()), Center, 0, result);
        Assert.Equal(new[] { Center }, Visible(result));

        result.Clear();
        Assert.Empty(Visible(result));
        Assert.False(result.IsVisible(new Hex(-50, -50)));
        Assert.Equal(Area, result.Area);
    }

    [Fact]
    public void Clear_StillWorks_WhenTheGenerationCounterRunsOut()
    {
        var result = new HexVisibility(Area, int.MaxValue - 1);
        for (var i = 0; i < 4; i++)
        {
            HexFieldOfView.Compute(new Walls(NoWalls()), Center, 1, result);
            Assert.Equal(7, Visible(result).Count);
            result.Clear();
            Assert.Empty(Visible(result));
        }
    }

    [Fact]
    public void Compute_AllocatesNothing()
    {
        var map = new Walls(RandomWalls(1, 20));
        var result = new HexVisibility(Area);
        HexFieldOfView.Compute(map, Center, 10, result);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
        {
            HexFieldOfView.Compute(map, Center, 10, result);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void BadArguments_Throw()
    {
        var map = new Walls(NoWalls());
        var result = new HexVisibility(Area);

        Assert.Throws<ArgumentNullException>(() => HexFieldOfView.Compute(map, Center, 1, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexFieldOfView.Compute(map, Center, -1, result));
        Assert.Throws<ArgumentOutOfRangeException>(() => HexFieldOfView.Compute(map, new Hex(-1, 0), 1, result));
    }

    // ---- helpers --------------------------------------------------------------------------------------------------

    private static HexGrid<bool> NoWalls() => new(Area);

    private static HexGrid<bool> RandomWalls(int seed, int percent)
    {
        var random = new Random(seed);
        var walls = NoWalls();
        foreach (ref var cell in walls.Cells)
        {
            cell = random.Next(100) < percent;
        }

        return walls;
    }

    private static HexVisibility Compute(HexGrid<bool> walls, Hex origin, int radius)
    {
        var result = new HexVisibility(Area);
        HexFieldOfView.Compute(new Walls(walls), origin, radius, result);
        return result;
    }

    private static List<Hex> Visible(HexVisibility result) =>
        Enumerable.Range(0, Area.Count).Select(Area.HexAt).Where(result.IsVisible).ToList();

    // A wall is the segment through its center, parallel to the far edge of its sector and one hex wide. The line is blocked
    // when it crosses a wall. It may brush past the ends of walls on one side, but not on both: that gap has no width.
    private static bool LineIsClear(HexGrid<bool> walls, Hex from, Hex to)
    {
        var delta = to - from;
        var distance = Hex.Distance(from, to);
        for (var i = 0; i < 6 && distance > 0; i++)
        {
            var spoke = new Hex(0, 0).Neighbor((HexDirection)i);
            var along = new Hex(0, 0).Neighbor((HexDirection)((i + 2) % 6));

            // delta = distance * spoke + column * along, for a column in 0..distance, in the sector that holds the target.
            var column = Enumerable.Range(0, distance + 1).Cast<int?>().FirstOrDefault(c =>
                new Hex((spoke.Q * distance) + (along.Q * c!.Value), (spoke.R * distance) + (along.R * c.Value)) == delta);
            if (column is null)
            {
                continue;
            }

            var blockedBelow = false;
            var blockedAbove = false;
            for (var row = 1; row < distance; row++)
            {
                // Offsets are in units of 1 / (2 * distance): hex c is centered at 0 and ends at -distance and +distance.
                for (var c = 0; c <= row; c++)
                {
                    var offset = (2 * row * column.Value) - (2 * c * distance);
                    var hex = from + new Hex((spoke.Q * row) + (along.Q * c), (spoke.R * row) + (along.R * c));
                    if (Math.Abs(offset) <= distance && walls[hex])
                    {
                        blockedBelow |= offset > -distance;
                        blockedAbove |= offset < distance;
                    }
                }
            }

            return !(blockedBelow && blockedAbove);
        }

        return true;
    }

    private readonly struct Walls(HexGrid<bool> walls) : IHexOpacity
    {
        public bool BlocksSight(Hex hex) => walls[hex];
    }
}
