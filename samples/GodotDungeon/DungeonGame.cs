using System.Collections.Generic;
using System.Linq;
using RoguelikeToolkit.Determinism;
using RoguelikeToolkit.DungeonGeneration;
using RoguelikeToolkit.HexGrid;
using RoguelikeToolkit.Turns;

namespace GodotDungeon;

/// <summary>The rules of the game. Nothing in here knows about Godot, so it can be tested, or moved to another engine.</summary>
public sealed class DungeonGame
{
    private const int SightRadius = 9;
    private const int PlayerHealth = 20;

    private static readonly HexArea Area = new(60, 36);

    private readonly DeterministicRandom _random;
    private readonly HexVisibility _visible = new(Area);
    private readonly HexPathfinder _pathfinder = new(Area);
    private readonly HexGoalMap _wayToPlayer = new(Area);
    private readonly TurnQueue<Creature> _turns = new();
    private readonly List<Creature> _goblins = [];
    private HexGrid<bool> _explored = null!;
    private DungeonLayout _level = null!;

    public DungeonGame(ulong seed)
    {
        _random = new DeterministicRandom(seed);
        Descend();
    }

    public int Depth { get; private set; }

    public Creature Player { get; } = new(default, PlayerHealth, actionTime: 100);

    public IReadOnlyList<Creature> Goblins => _goblins;

    public bool IsOver => Player.Health <= 0;

    public Hex Exit => _level.Exit;

    public HexGrid<DungeonCell> Cells => _level.Cells;

    public bool IsVisible(Hex hex) => _visible.IsVisible(hex);

    public bool IsExplored(Hex hex) => Area.TryGetIndex(hex, out _) && _explored[hex];

    /// <summary>
    /// Walks to a neighboring hex, or attacks the goblin that stands there. Then everyone acts whose turn comes before the
    /// player's next one. Stepping on the exit leads to the next level
    /// and heals.
    /// </summary>
    /// <returns>False when the player cannot do that, which takes no time.</returns>
    public bool TryStepTo(Hex hex)
    {
        if (IsOver || Hex.Distance(Player.Position, hex) != 1 || Cells[hex] == DungeonCell.Wall)
        {
            return false;
        }

        if (GoblinAt(hex) is { } goblin)
        {
            Attack(goblin);
            EndPlayerTurn();
        }
        else if (hex == Exit)
        {
            Descend();
        }
        else
        {
            Player.Position = hex;
            LookAround();
            EndPlayerTurn();
        }

        return true;
    }

    /// <summary>Lets the others act first.</summary>
    public void Wait()
    {
        if (!IsOver)
        {
            EndPlayerTurn();
        }
    }

    /// <summary>Finds the way to a hex, over ground the player has seen.</summary>
    public bool TryFindPath(Hex target, List<Hex> path)
    {
        path.Clear();
        return IsExplored(target)
            && _pathfinder.TryFindPath(new KnownGround(this), Player.Position, target, minimumCost: 1, path, out _);
    }

    private void Descend()
    {
        Depth++;
        var random = _random.Derive($"level:{Depth}");
        _level = RoomsAndCorridors.Generate(Area, new RoomsAndCorridorsOptions(), random);
        _explored = new HexGrid<bool>(Area);
        _turns.Clear();
        _goblins.Clear();

        Player.Position = _level.Entrance;
        Player.Health = PlayerHealth;
        _turns.Schedule(Player, 0);
        foreach (var room in _level.Rooms.Where(room => !room.Contains(_level.Entrance) && room.Center != _level.Exit))
        {
            var goblin = new Creature(room.Center, health: 2, actionTime: random.NextInt(110, 160));
            _goblins.Add(goblin);
            _turns.Schedule(goblin, goblin.ActionTime);
        }

        LookAround();
    }

    private void EndPlayerTurn()
    {
        // One map serves every goblin. It ignores the goblins themselves, who sort that out when they step.
        _wayToPlayer.Clear();
        _wayToPlayer.AddGoal(Player.Position);
        _wayToPlayer.Compute(new OpenGround(Cells));

        _turns.Schedule(Player, Player.ActionTime);
        while (!IsOver && _turns.TryStartTurn(out var creature) && creature != Player)
        {
            Act(creature);
            _turns.Schedule(creature, creature.ActionTime);
        }
    }

    private void Act(Creature goblin)
    {
        // Sight is mutual, so the player's field of view also tells who sees the player.
        goblin.IsAwake |= IsVisible(goblin.Position);
        if (!goblin.IsAwake)
        {
            return;
        }

        if (Hex.Distance(goblin.Position, Player.Position) == 1)
        {
            Attack(Player);
            return;
        }

        // Usually the next hex on the way. When another goblin stands there, any other that is no farther from the player, so
        // that they spread out around the player instead of queueing up.
        _wayToPlayer.TryGetCost(goblin.Position, out var best);
        var target = goblin.Position;
        for (var direction = HexDirection.East; direction <= HexDirection.SouthEast; direction++)
        {
            var next = goblin.Position.Neighbor(direction);
            if (Cells[next] != DungeonCell.Wall && GoblinAt(next) is null
                && _wayToPlayer.TryGetCost(next, out var cost)
                && (cost < best || (cost == best && target == goblin.Position)))
            {
                best = cost;
                target = next;
            }
        }

        goblin.Position = target;
    }

    private void Attack(Creature target)
    {
        target.Health--;
        if (target.Health <= 0 && _goblins.Remove(target))
        {
            _turns.Remove(target);
        }
    }

    private Creature? GoblinAt(Hex hex) => _goblins.Find(goblin => goblin.Position == hex);

    private void LookAround()
    {
        HexFieldOfView.Compute(new Opacity(Cells), Player.Position, SightRadius, _visible);
        for (var i = 0; i < Area.Count; i++)
        {
            _explored.Cells[i] |= _visible.IsVisible(Area.HexAt(i));
        }
    }

    private readonly struct Opacity(HexGrid<DungeonCell> cells) : IHexOpacity
    {
        // Doors are closed, but whoever stands in one sees out.
        public bool BlocksSight(Hex hex) => cells[hex] != DungeonCell.Floor;
    }

    private readonly struct OpenGround(HexGrid<DungeonCell> cells) : IHexCost
    {
        public int CostToEnter(Hex hex) => cells[hex] == DungeonCell.Wall ? 0 : 1;
    }

    private readonly struct KnownGround(DungeonGame game) : IHexCost
    {
        public int CostToEnter(Hex hex) => game._explored[hex] && game.Cells[hex] != DungeonCell.Wall ? 1 : 0;
    }
}
