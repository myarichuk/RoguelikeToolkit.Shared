#nullable enable

using System;
using System.Collections.Generic;
using RoguelikeToolkit.Determinism;
using RoguelikeToolkit.HexGrid;

namespace RoguelikeToolkit.DungeonGeneration
{
    /// <summary>
    /// Generates dungeons of hexagonal rooms joined by corridors. Every room can be reached from every other.
    /// <para>
    /// The same area, options and random state give the same dungeon on every platform. That is part of the contract, so a
    /// save file can store the seed in place of the map.
    /// </para>
    /// </summary>
    public static class RoomsAndCorridors
    {
        private const int AttemptsPerRoom = 30;

        // What a corridor pays per hex. Following open ground is cheaper than digging, so corridors join up. Breaking through
        // a room's wall is dear, so they go straight through it, use doors that are already there, and do not run along it.
        private const int OpenCost = 1;
        private const int RockCost = 2;
        private const int RoomWallCost = 8;

        /// <summary>Generates a dungeon.</summary>
        /// <param name="area">The size of the map.</param>
        /// <param name="options">What to generate.</param>
        /// <param name="random">
        /// The source of randomness, which this advances. Pass a derived stream, such as <c>random.Derive("level:3")</c>, to
        /// keep levels independent of each other.
        /// </param>
        /// <returns>The dungeon.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">An option is out of range, or the smallest room does not fit the area.</exception>
        public static DungeonLayout Generate(HexArea area, RoomsAndCorridorsOptions options, DeterministicRandom random)
        {
            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (random is null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var largestThatFits = (Math.Min(area.Width, area.Height) - 3) / 2;
            Require(options.RoomCount >= 1, "RoomCount must be at least 1.");
            Require(options.MinRoomRadius >= 1, "MinRoomRadius must be at least 1.");
            Require(options.MaxRoomRadius >= options.MinRoomRadius, "MaxRoomRadius must not be below MinRoomRadius.");
            Require(options.LoopChance >= 0 && options.LoopChance <= 1, "LoopChance must be from 0 to 1.");
            Require(options.MinRoomRadius <= largestThatFits, "The area is too small for a room of MinRoomRadius and its walls.");

            var rooms = PlaceRooms(area, options, Math.Min(options.MaxRoomRadius, largestThatFits), random);
            var costs = CostsToDig(area, rooms);
            var pathfinder = new HexPathfinder(area);
            var path = new List<Hex>();
            var corridors = ChooseCorridors(rooms, options.LoopChance, random);
            for (var i = 0; i < corridors.Count; i++)
            {
                // The first ones connect the rooms. The rest are there to make loops, so they get no discount for following
                // a way that already exists.
                var openCost = i < rooms.Count - 1 ? OpenCost : RockCost;
                var (from, to) = corridors[i];

                // Always succeeds: everything but the outermost hexes can be dug, and those rows and columns are connected.
                pathfinder.TryFindPath(new Digging(costs, openCost), rooms[from].Center, rooms[to].Center, openCost, path, out _);
                foreach (var hex in path)
                {
                    costs[hex] = OpenCost;
                }
            }

            var cells = new HexGrid<DungeonCell>(area);
            for (var i = 0; i < area.Count; i++)
            {
                cells.Cells[i] = costs.Cells[i] == OpenCost ? DungeonCell.Floor : DungeonCell.Wall;
            }

            PlaceDoors(cells, rooms);

            // The two ends of a long walk: the hex farthest from anywhere, then the hex farthest from that one.
            var entrance = FarthestFrom(rooms[0].Center, cells, rooms);
            return new DungeonLayout(cells, rooms.AsReadOnly(), entrance, FarthestFrom(entrance, cells, rooms));
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new ArgumentException(message);
            }
        }

        private static List<DungeonRoom> PlaceRooms(
            HexArea area, RoomsAndCorridorsOptions options, int maxRadius, DeterministicRandom random)
        {
            var rooms = new List<DungeonRoom>();
            for (var attempt = 0L; attempt < (long)options.RoomCount * AttemptsPerRoom && rooms.Count < options.RoomCount; attempt++)
            {
                // A hexagon is never wider than its middle row, so keeping that row and the top and bottom rows inside the area
                // keeps all of it inside.
                var radius = random.NextInt(options.MinRoomRadius, maxRadius + 1);
                var margin = radius + 1;
                var column = random.NextInt(margin, area.Width - margin);
                var row = random.NextInt(margin, area.Height - margin);
                var room = new DungeonRoom(area.HexAt((row * area.Width) + column), radius);
                if (rooms.TrueForAll(other => WallsBetween(room, other) >= 1))
                {
                    rooms.Add(room);
                }
            }

            return rooms;
        }

        private static int WallsBetween(DungeonRoom a, DungeonRoom b) => Hex.Distance(a.Center, b.Center) - a.Radius - b.Radius - 1;

        /// <summary>Joins all rooms with the shortest total length (Prim's algorithm), then adds the extra corridors.</summary>
        private static List<(int From, int To)> ChooseCorridors(List<DungeonRoom> rooms, double loopChance, DeterministicRandom random)
        {
            var corridors = new List<(int From, int To)>();
            var isJoined = new bool[rooms.Count];
            var nearest = new int[rooms.Count];
            isJoined[0] = true;
            while (corridors.Count < rooms.Count - 1)
            {
                var next = -1;
                for (var i = 0; i < rooms.Count; i++)
                {
                    if (!isJoined[i] && (next < 0 || Length(i) < Length(next)))
                    {
                        next = i;
                    }
                }

                corridors.Add((nearest[next], next));
                isJoined[next] = true;
                for (var i = 0; i < rooms.Count; i++)
                {
                    if (WallsBetween(rooms[i], rooms[next]) < Length(i))
                    {
                        nearest[i] = next;
                    }
                }
            }

            for (var from = 0; from < rooms.Count; from++)
            {
                if (!random.Chance(loopChance))
                {
                    continue;
                }

                var to = -1;
                for (var i = 0; i < rooms.Count; i++)
                {
                    if (i != from && !corridors.Contains((from, i)) && !corridors.Contains((i, from))
                        && (to < 0 || WallsBetween(rooms[from], rooms[i]) < WallsBetween(rooms[from], rooms[to])))
                    {
                        to = i;
                    }
                }

                if (to >= 0)
                {
                    corridors.Add((from, to));
                }
            }

            return corridors;

            int Length(int room) => WallsBetween(rooms[room], rooms[nearest[room]]);
        }

        private static HexGrid<int> CostsToDig(HexArea area, List<DungeonRoom> rooms)
        {
            var costs = new HexGrid<int>(area);
            for (var i = 0; i < area.Count; i++)
            {
                var column = i % area.Width;
                var row = i / area.Width;
                var isEdge = column == 0 || row == 0 || column == area.Width - 1 || row == area.Height - 1;
                costs.Cells[i] = isEdge ? 0 : RockCost;
            }

            foreach (var room in rooms)
            {
                foreach (var hex in Disc(room.Center, room.Radius + 1))
                {
                    ref var cost = ref costs[hex];
                    if (room.Contains(hex))
                    {
                        cost = OpenCost;
                    }
                    else if (cost != 0)
                    {
                        cost = RoomWallCost;
                    }
                }
            }

            return costs;
        }

        private static void PlaceDoors(HexGrid<DungeonCell> cells, List<DungeonRoom> rooms)
        {
            foreach (var room in rooms)
            {
                foreach (var hex in Disc(room.Center, room.Radius + 1))
                {
                    if (!room.Contains(hex) && cells[hex] == DungeonCell.Floor && IsDoorway(cells, hex))
                    {
                        cells[hex] = DungeonCell.Door;
                    }
                }
            }
        }

        /// <summary>
        /// A door fits where open ground lies on exactly two sides, with walls between them both ways round, and no other door
        /// is next to it.
        /// </summary>
        private static bool IsDoorway(HexGrid<DungeonCell> cells, Hex hex)
        {
            var openings = 0;
            var previous = cells[hex.Neighbor(HexDirection.SouthEast)];
            for (var direction = HexDirection.East; direction <= HexDirection.SouthEast; direction++)
            {
                var cell = cells[hex.Neighbor(direction)];
                if (cell == DungeonCell.Door)
                {
                    return false;
                }

                if (cell == DungeonCell.Floor && previous == DungeonCell.Wall)
                {
                    openings++;
                }

                previous = cell;
            }

            return openings == 2;
        }

        private static Hex FarthestFrom(Hex start, HexGrid<DungeonCell> cells, List<DungeonRoom> rooms)
        {
            var walk = new HexGoalMap(cells.Area);
            walk.AddGoal(start);
            walk.Compute(new Walking(cells));

            var farthest = start;
            var farthestCost = 0;
            foreach (var room in rooms)
            {
                foreach (var hex in Disc(room.Center, room.Radius))
                {
                    walk.TryGetCost(hex, out var cost);
                    if (cost > farthestCost)
                    {
                        farthest = hex;
                        farthestCost = cost;
                    }
                }
            }

            return farthest;
        }

        private static IEnumerable<Hex> Disc(Hex center, int radius)
        {
            for (var r = -radius; r <= radius; r++)
            {
                for (var q = Math.Max(-radius, -r - radius); q <= Math.Min(radius, -r + radius); q++)
                {
                    yield return center + new Hex(q, r);
                }
            }
        }

        private readonly struct Digging : IHexCost
        {
            private readonly HexGrid<int> _costs;
            private readonly int _openCost;

            public Digging(HexGrid<int> costs, int openCost)
            {
                _costs = costs;
                _openCost = openCost;
            }

            public int CostToEnter(Hex hex) => _costs[hex] == OpenCost ? _openCost : _costs[hex];
        }

        private readonly struct Walking : IHexCost
        {
            private readonly HexGrid<DungeonCell> _cells;

            public Walking(HexGrid<DungeonCell> cells) => _cells = cells;

            public int CostToEnter(Hex hex) => _cells[hex] == DungeonCell.Wall ? 0 : 1;
        }
    }
}
