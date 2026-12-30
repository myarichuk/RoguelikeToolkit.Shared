using System.Collections.Generic;
using RoguelikeToolkit.Determinism;
using RoguelikeToolkit.DungeonGeneration;
using RoguelikeToolkit.HexGrid;

namespace GodotDungeon;

/// <summary>The rules of the game. Nothing in here knows about Godot, so it can be tested, or moved to another engine.</summary>
public sealed class DungeonGame
{
    private const int SightRadius = 9;

    private static readonly HexArea Area = new(60, 36);

    private readonly DeterministicRandom _random;
    private readonly HexVisibility _visible = new(Area);
    private readonly HexPathfinder _pathfinder = new(Area);
    private HexGrid<bool> _explored = null!;
    private DungeonLayout _level = null!;

    public DungeonGame(ulong seed)
    {
        _random = new DeterministicRandom(seed);
        Descend();
    }

    public int Depth { get; private set; }

    public Hex Player { get; private set; }

    public Hex Exit => _level.Exit;

    public HexGrid<DungeonCell> Cells => _level.Cells;

    public bool IsVisible(Hex hex) => _visible.IsVisible(hex);

    public bool IsExplored(Hex hex) => Area.TryGetIndex(hex, out _) && _explored[hex];

    /// <summary>Walks one step. Stepping on the exit leads to the next level.</summary>
    public bool TryStep(HexDirection direction) => TryStepTo(Player.Neighbor(direction));

    /// <summary>Walks to a neighboring hex, such as the next one of a path.</summary>
    public bool TryStepTo(Hex hex)
    {
        if (Hex.Distance(Player, hex) != 1 || Cells[hex] == DungeonCell.Wall)
        {
            return false;
        }

        Player = hex;
        if (hex == Exit)
        {
            Descend();
        }
        else
        {
            Look();
        }

        return true;
    }

    /// <summary>Finds the way to a hex, over ground the player has seen.</summary>
    public bool TryFindPath(Hex target, List<Hex> path)
    {
        path.Clear();
        return IsExplored(target) && _pathfinder.TryFindPath(new KnownGround(this), Player, target, minimumCost: 1, path, out _);
    }

    private void Descend()
    {
        Depth++;
        _level = RoomsAndCorridors.Generate(Area, new RoomsAndCorridorsOptions(), _random.Derive($"level:{Depth}"));
        _explored = new HexGrid<bool>(Area);
        Player = _level.Entrance;
        Look();
    }

    private void Look()
    {
        HexFieldOfView.Compute(new Opacity(Cells), Player, SightRadius, _visible);
        for (var i = 0; i < Area.Count; i++)
        {
            _explored.Cells[i] |= _visible.IsVisible(Area.HexAt(i));
        }
    }

    private readonly struct Opacity(HexGrid<DungeonCell> cells) : IHexOpacity
    {
        // Doors are closed, but the player sees out while standing in one.
        public bool BlocksSight(Hex hex) => cells[hex] != DungeonCell.Floor;
    }

    private readonly struct KnownGround(DungeonGame game) : IHexCost
    {
        public int CostToEnter(Hex hex) => game._explored[hex] && game.Cells[hex] != DungeonCell.Wall ? 1 : 0;
    }
}
