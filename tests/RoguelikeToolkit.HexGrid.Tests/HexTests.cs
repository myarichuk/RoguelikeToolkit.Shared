using System.Runtime.InteropServices;

namespace RoguelikeToolkit.HexGrid.Tests;

public sealed class HexTests
{
    public static TheoryData<HexDirection> Directions => new(Enum.GetValues<HexDirection>());

    [Fact]
    public void S_CompletesTheCubeCoordinate() => Assert.Equal(-7, new Hex(3, 4).S);

    [Theory]
    [MemberData(nameof(Directions))]
    public void Neighbor_IsOneStepAway_AndTheOppositeDirectionReturns(HexDirection direction)
    {
        var hex = new Hex(5, -3);
        var neighbor = hex.Neighbor(direction);

        Assert.Equal(1, Hex.Distance(hex, neighbor));
        Assert.Equal(hex, neighbor.Neighbor((HexDirection)(((int)direction + 3) % 6)));
    }

    [Fact]
    public void Neighbor_GivesSixDifferentHexes()
    {
        var hex = new Hex(0, 0);

        Assert.Equal(6, Enum.GetValues<HexDirection>().Select(d => hex.Neighbor(d)).Distinct().Count());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void Neighbor_UndefinedDirection_Throws(int direction) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Hex(0, 0).Neighbor((HexDirection)direction));

    [Theory]
    [InlineData(0, 0, 0, 0, 0)]
    [InlineData(0, 0, 3, -3, 3)]
    [InlineData(0, 0, 2, 3, 5)]
    [InlineData(-2, 5, 4, 1, 6)]
    public void Distance_CountsSteps_BothWays(int q1, int r1, int q2, int r2, int expected)
    {
        Assert.Equal(expected, Hex.Distance(new Hex(q1, r1), new Hex(q2, r2)));
        Assert.Equal(expected, Hex.Distance(new Hex(q2, r2), new Hex(q1, r1)));
    }

    [Fact]
    public void Arithmetic_AndEquality()
    {
        var a = new Hex(1, 2);
        var b = new Hex(4, -6);

        Assert.Equal(new Hex(5, -4), a + b);
        Assert.Equal(new Hex(-3, 8), a - b);
        Assert.True(a == new Hex(1, 2));
        Assert.True(a != b);
        Assert.True(a.Equals((object)new Hex(1, 2)));
        Assert.False(a.Equals("(1, 2)"));
        Assert.Equal(a.GetHashCode(), new Hex(1, 2).GetHashCode());
        Assert.Equal("(1, 2)", a.ToString());
    }
}

public sealed class HexAreaTests
{
    [Fact]
    public void Indexes_RoundTrip_ForEveryHex()
    {
        var area = new HexArea(7, 6);

        Assert.Equal(42, area.Count);
        for (var i = 0; i < area.Count; i++)
        {
            Assert.True(area.TryGetIndex(area.HexAt(i), out var index));
            Assert.Equal(i, index);
        }
    }

    // Save files store cells by index, so this layout may only change in a major version.
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(3, 3, 0)]
    [InlineData(4, 0, 1)]
    [InlineData(8, -1, 2)]
    [InlineData(12, -1, 3)]
    [InlineData(19, 1, 4)]
    public void IndexOrder_IsAContract(int index, int q, int r) => Assert.Equal(new Hex(q, r), new HexArea(4, 5).HexAt(index));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(4, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 5)]
    [InlineData(-2, 2)]
    [InlineData(int.MaxValue, 4)]
    [InlineData(int.MinValue, int.MinValue)]
    [InlineData(int.MinValue, int.MaxValue)]
    public void TryGetIndex_Outside_ReturnsFalse(int q, int r)
    {
        Assert.False(new HexArea(4, 5).TryGetIndex(new Hex(q, r), out var index));
        Assert.Equal(-1, index);
    }

    [Fact]
    public void DefaultArea_IsEmpty()
    {
        Assert.Equal(0, default(HexArea).Count);
        Assert.False(default(HexArea).TryGetIndex(default, out _));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 0)]
    [InlineData(-1, 5)]
    [InlineData(65536, 65536)]
    public void BadSize_Throws(int width, int height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new HexArea(width, height));

    [Theory]
    [InlineData(-1)]
    [InlineData(20)]
    public void HexAt_Outside_Throws(int index) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new HexArea(4, 5).HexAt(index));

    [Fact]
    public void Equality()
    {
        var area = new HexArea(4, 5);

        Assert.True(area == new HexArea(4, 5));
        Assert.True(area != new HexArea(5, 4));
        Assert.True(area.Equals((object)new HexArea(4, 5)));
        Assert.False(area.Equals(null));
        Assert.Equal(area.GetHashCode(), new HexArea(4, 5).GetHashCode());
    }
}

public sealed class HexGridTests
{
    [Fact]
    public void Indexer_ReturnsAReference_AndCellsShareTheStorage()
    {
        var grid = new HexGrid<int>(new HexArea(4, 5));
        var hex = new Hex(-1, 2);

        grid[hex] = 5;
        grid[hex]++;

        Assert.Equal(6, grid[hex]);
        Assert.Equal(6, grid.Cells[8]);
        Assert.Equal(new HexArea(4, 5), grid.Area);
    }

    [Fact]
    public void Cells_RoundTripThroughBytes()
    {
        var grid = new HexGrid<int>(new HexArea(3, 3));
        grid[new Hex(1, 1)] = 42;
        var saved = MemoryMarshal.AsBytes(grid.Cells).ToArray();

        var loaded = new HexGrid<int>(new HexArea(3, 3));
        saved.CopyTo(MemoryMarshal.AsBytes(loaded.Cells));

        Assert.Equal(42, loaded[new Hex(1, 1)]);
    }

    [Fact]
    public void Indexer_Outside_Throws()
    {
        var grid = new HexGrid<int>(new HexArea(4, 5));

        Assert.Throws<ArgumentOutOfRangeException>(() => grid[new Hex(4, 0)]);
    }
}
