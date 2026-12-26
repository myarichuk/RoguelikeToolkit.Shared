using RoguelikeToolkit.Determinism;
using RoguelikeToolkit.HexGrid;

namespace RoguelikeToolkit.DungeonGeneration.Tests;

public sealed class RoomsAndCorridorsTests
{
    private static readonly HexDirection[] Directions = Enum.GetValues<HexDirection>();

    public static TheoryData<int, int, RoomsAndCorridorsOptions> Settings => new()
    {
        { 60, 36, new RoomsAndCorridorsOptions() },
        { 60, 36, new RoomsAndCorridorsOptions { LoopChance = 0 } },
        { 40, 40, new RoomsAndCorridorsOptions { RoomCount = 500, MinRoomRadius = 1, MaxRoomRadius = 2, LoopChance = 1 } },
        { 90, 9, new RoomsAndCorridorsOptions { MinRoomRadius = 1, MaxRoomRadius = 50 } },
        { 9, 60, new RoomsAndCorridorsOptions { MinRoomRadius = 1, MaxRoomRadius = 50, LoopChance = 1 } },
        { 5, 5, new RoomsAndCorridorsOptions { MinRoomRadius = 1 } },
        { 12, 5, new RoomsAndCorridorsOptions { MinRoomRadius = 1, LoopChance = 1 } },
    };

    [Theory]
    [MemberData(nameof(Settings))]
    public void EveryDungeon_KeepsItsPromises(int width, int height, RoomsAndCorridorsOptions options)
    {
        var area = new HexArea(width, height);
        for (var seed = 0UL; seed < 50; seed++)
        {
            var dungeon = RoomsAndCorridors.Generate(area, options, new DeterministicRandom(seed));
            var cells = dungeon.Cells;
            var hexes = Enumerable.Range(0, area.Count).Select(area.HexAt).ToArray();

            // Rooms: open, within limits, and apart from each other.
            Assert.InRange(dungeon.Rooms.Count, 1, options.RoomCount);
            Assert.All(dungeon.Rooms, room => Assert.InRange(room.Radius, options.MinRoomRadius, options.MaxRoomRadius));
            var roomHexes = hexes.Where(hex => dungeon.Rooms.Any(room => room.Contains(hex))).ToHashSet();
            Assert.All(roomHexes, hex => Assert.Equal(DungeonCell.Floor, cells[hex]));
            Assert.Equal(dungeon.Rooms.Sum(room => 1 + (3 * room.Radius * (room.Radius + 1))), roomHexes.Count);
            Assert.DoesNotContain(
                roomHexes, hex => dungeon.Rooms.Any(room => Hex.Distance(room.Center, hex) == room.Radius + 1));

            // Edges and doors.
            Assert.All(
                hexes.Where(hex => Directions.Any(d => !area.TryGetIndex(hex.Neighbor(d), out _))),
                hex => Assert.Equal(DungeonCell.Wall, cells[hex]));
            foreach (var door in hexes.Where(hex => cells[hex] == DungeonCell.Door))
            {
                var around = Directions.Select(d => cells[door.Neighbor(d)]).ToArray();
                Assert.DoesNotContain(DungeonCell.Door, around);
                Assert.Equal(4, Enumerable.Range(0, 6).Count(i => around[i] != around[(i + 1) % 6]));
                Assert.Contains(dungeon.Rooms, room => Hex.Distance(room.Center, door) == room.Radius + 1);
            }

            // One flood fill from the entrance reaches everything that is open, and the exit is the farthest room hex.
            var steps = StepsFrom(dungeon.Entrance, cells);
            Assert.Equal(hexes.Count(hex => cells[hex] != DungeonCell.Wall), steps.Count);
            Assert.Contains(dungeon.Entrance, roomHexes);
            Assert.Contains(dungeon.Exit, roomHexes);
            Assert.NotEqual(dungeon.Entrance, dungeon.Exit);
            Assert.Equal(roomHexes.Max(hex => steps[hex]), steps[dungeon.Exit]);
        }
    }

    // Saves store the seed, not the map. If this drawing changes, old saves break: that takes a major version.
    [Fact]
    public void OneSeed_GivesOneDungeon_AsAContract()
    {
        var area = new HexArea(30, 18);
        var options = new RoomsAndCorridorsOptions { RoomCount = 6, MaxRoomRadius = 3 };

        var dungeon = RoomsAndCorridors.Generate(area, options, new DeterministicRandom(7));

        Assert.Equal(
            """
            ##############################
            ###>..#################<...###
            ###....################.....##
            ##.....+..+....#######......##
            ###....####.....######.......#
            ###...####......######......##
            ##########.......######.....##
            ##########......#######....###
            ###########.....#######+######
            ###########....######....#####
            ###########+#########.....####
            ##...#####...#######......####
            ##....####....+....+.......###
            #.....+.+.....######......####
            ##....####....#######.....####
            ##...#####...########....#####
            ##############################
            ##############################
            """.ReplaceLineEndings("\n"),
            Draw(dungeon));
    }

    [Fact]
    public void DifferentSeeds_GiveDifferentDungeons()
    {
        var drawings = Enumerable.Range(0, 50).Select(seed => Draw(Generate((ulong)seed, new RoomsAndCorridorsOptions())));

        Assert.Equal(50, drawings.Distinct().Count());
    }

    [Fact]
    public void LoopChance_AddsWaysAround()
    {
        var without = Enumerable.Range(0, 50).Sum(seed => Loops(Generate((ulong)seed, new RoomsAndCorridorsOptions { LoopChance = 0 })));
        var with = Enumerable.Range(0, 50).Sum(seed => Loops(Generate((ulong)seed, new RoomsAndCorridorsOptions { LoopChance = 1 })));

        Assert.InRange(without, 0, 5);
        Assert.True(with > 200, $"{with} loops in 50 dungeons");
    }

    [Fact]
    public void BadArguments_Throw()
    {
        var area = new HexArea(20, 20);
        var random = new DeterministicRandom(1);

        Assert.Throws<ArgumentNullException>(() => RoomsAndCorridors.Generate(area, null!, random));
        Assert.Throws<ArgumentNullException>(() => RoomsAndCorridors.Generate(area, new RoomsAndCorridorsOptions(), null!));
        Assert.All(
            new[]
            {
                new RoomsAndCorridorsOptions { RoomCount = 0 },
                new RoomsAndCorridorsOptions { MinRoomRadius = 0 },
                new RoomsAndCorridorsOptions { MinRoomRadius = 5, MaxRoomRadius = 4 },
                new RoomsAndCorridorsOptions { MinRoomRadius = 9, MaxRoomRadius = 9 },
                new RoomsAndCorridorsOptions { LoopChance = -0.1 },
                new RoomsAndCorridorsOptions { LoopChance = 1.1 },
                new RoomsAndCorridorsOptions { LoopChance = double.NaN },
            },
            options => Assert.Throws<ArgumentException>(() => RoomsAndCorridors.Generate(area, options, random)));
    }

    private static DungeonLayout Generate(ulong seed, RoomsAndCorridorsOptions options) =>
        RoomsAndCorridors.Generate(new HexArea(60, 36), options, new DeterministicRandom(seed));

    private static Dictionary<Hex, int> StepsFrom(Hex start, HexGrid<DungeonCell> cells)
    {
        var steps = new Dictionary<Hex, int> { [start] = 0 };
        var queue = new Queue<Hex>([start]);
        while (queue.TryDequeue(out var hex))
        {
            foreach (var next in Directions.Select(hex.Neighbor).Where(next => cells[next] != DungeonCell.Wall))
            {
                if (steps.TryAdd(next, steps[hex] + 1))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return steps;
    }

    // Euler's formula on the graph of open hexes: edges - hexes + 1 cycles, less one for every trio that all touch.
    private static int Loops(DungeonLayout dungeon)
    {
        var area = dungeon.Cells.Area;
        var loops = 1;
        foreach (var hex in Enumerable.Range(0, area.Count).Select(area.HexAt).Where(IsOpen))
        {
            var east = IsOpen(hex.Neighbor(HexDirection.East));
            var southEast = IsOpen(hex.Neighbor(HexDirection.SouthEast));
            var northEast = IsOpen(hex.Neighbor(HexDirection.NorthEast));
            loops += (east ? 1 : 0) + (southEast ? 1 : 0) + (northEast ? 1 : 0) - 1;
            loops -= (east && southEast ? 1 : 0) + (east && northEast ? 1 : 0);
        }

        return loops;

        bool IsOpen(Hex hex) => dungeon.Cells.Area.TryGetIndex(hex, out _) && dungeon.Cells[hex] != DungeonCell.Wall;
    }

    private static string Draw(DungeonLayout dungeon)
    {
        var area = dungeon.Cells.Area;
        var symbols = dungeon.Cells.Cells.ToArray().Select(cell => "#.+"[(int)cell]).ToArray();
        area.TryGetIndex(dungeon.Entrance, out var entrance);
        area.TryGetIndex(dungeon.Exit, out var exit);
        symbols[entrance] = '<';
        symbols[exit] = '>';
        return string.Join('\n', symbols.Chunk(area.Width).Select(row => new string(row)));
    }
}
