using System.Collections.Generic;
using System.Linq;
using RoguelikeToolkit.Actions;
using RoguelikeToolkit.Determinism;
using RoguelikeToolkit.DungeonGeneration;
using RoguelikeToolkit.HexGrid;
using RoguelikeToolkit.Turns;

namespace GodotDungeon;

/// <summary>
/// The state of the game, and what happens over time. What creatures can do is in Actions.cs. Nothing in either file knows about
/// Godot, so they can be tested, or moved to another engine.
/// </summary>
public sealed class DungeonGame
{
    private const int SightRadius = 9;
    private const int MaxPotionsPerSlot = 5;

    private static readonly HexArea Area = new(60, 36);

    private readonly DeterministicRandom _random;
    private readonly DeterministicRandom _dice;
    private readonly HexVisibility _visible = new(Area);
    private readonly HexPathfinder _pathfinder = new(Area);
    private readonly HexGoalMap _wayToPlayer = new(Area);
    private readonly TurnQueue<Creature> _turns = new();
    private readonly List<Creature> _goblins = [];
    private readonly Dictionary<Hex, Item> _items = [];
    private readonly HashSet<Item> _placedGear = [];
    private readonly List<string> _messages = [];
    private HexGrid<bool> _explored = null!;
    private DungeonLayout _level = null!;

    public DungeonGame(ulong seed)
    {
        _random = new DeterministicRandom(seed);
        _dice = _random.Derive("dice");
        Bag.Add(Item.HealingPotion, count: 2, MaxPotionsPerSlot);
        Descend();
        _turns.Schedule(Player, 0);
    }

    public int Depth { get; private set; }

    /// <summary>The clock. It keeps running from level to level, because statuses do too.</summary>
    public long Now => _turns.Now;

    public Creature Player { get; } = new("player", default, health: 20, maxDamage: 3, actionTime: 100);

    /// <summary>What the player carries.</summary>
    public Inventory<Item> Bag { get; } = new(slots: 9);

    public IReadOnlyList<Creature> Goblins => _goblins;

    /// <summary>What lies on the floor.</summary>
    public IReadOnlyDictionary<Hex, Item> Items => _items;

    /// <summary>What happened, the oldest first.</summary>
    public IReadOnlyList<string> Messages => _messages;

    public bool IsOver => Player.Health.IsEmpty;

    public Hex Exit => _level.Exit;

    public HexGrid<DungeonCell> Cells => _level.Cells;

    public bool IsVisible(Hex hex) => _visible.IsVisible(hex);

    public bool IsExplored(Hex hex) => Area.TryGetIndex(hex, out _) && _explored[hex];

    /// <summary>Lets the player act, and then everyone whose turn comes before the player's next one.</summary>
    /// <returns>False when the player cannot do that, which takes no time.</returns>
    public bool TryAct(IGameAction<DungeonGame> action)
    {
        if (IsOver)
        {
            return false;
        }

        var result = action.Run(this);
        if (!result.IsDone)
        {
            if (result.Reason is not null)
            {
                Tell(result.Reason);
            }

            return false;
        }

        _turns.Schedule(Player, result.Time);
        LetOthersAct();
        return true;
    }

    /// <summary>Finds the way to a hex, over ground the player has seen.</summary>
    public bool TryFindPath(Hex target, List<Hex> path)
    {
        path.Clear();
        return IsExplored(target)
            && _pathfinder.TryFindPath(new KnownGround(this), Player.Position, target, minimumCost: 1, path, out _);
    }

    internal Creature? CreatureAt(Hex hex) =>
        Player.Position == hex ? Player : _goblins.Find(goblin => goblin.Position == hex);

    internal int Roll(int max) => _dice.NextInt(1, max + 1);

    internal void Tell(string message) => _messages.Add(message);

    internal void Hurt(Creature creature, int damage)
    {
        creature.Health.Reduce(damage);
        if (creature.Health.IsEmpty)
        {
            Tell($"The {creature.Name} dies.");
            _goblins.Remove(creature);
            _turns.Remove(creature);
        }
    }

    internal void Move(Creature creature, Hex to)
    {
        creature.Position = to;
        if (creature != Player)
        {
            return;
        }

        if (to == Exit)
        {
            Descend();
            return;
        }

        if (_items.TryGetValue(to, out var item)
            && Bag.Add(item, maxStack: item is Item.HealingPotion or Item.HastePotion ? MaxPotionsPerSlot : 1) > 0)
        {
            _items.Remove(to);
            Tell($"You find: {item.Name()}.");
        }

        LookAround();
    }

    private void Descend()
    {
        Depth++;
        var random = _random.Derive($"level:{Depth}");
        _level = RoomsAndCorridors.Generate(Area, new RoomsAndCorridorsOptions(), random);
        _explored = new HexGrid<bool>(Area);
        _items.Clear();

        // Not Clear, which would also set the clock back to 0 and make the player's statuses last far too long.
        _goblins.ForEach(goblin => _turns.Remove(goblin));
        _goblins.Clear();

        Player.Position = _level.Entrance;
        foreach (var room in _level.Rooms.Where(room => !room.Contains(_level.Entrance) && room.Center != _level.Exit))
        {
            var isPoisonous = random.Chance(0.25);
            var goblin = new Creature(
                isPoisonous ? "poisoner" : "goblin",
                room.Center,
                health: 3 + (Depth / 2),
                maxDamage: 2 + (Depth / 3),
                actionTime: random.NextInt(110, 160))
            {
                IsPoisonous = isPoisonous,
            };
            _goblins.Add(goblin);
            _turns.Schedule(goblin, goblin.ActionTime);

            // Every goblin sits on something, which it has to leave behind to chase you.
            // One sword and one armor are enough.
            var item = (Item)random.WeightedIndex([5, 2, 1, 1]);
            _items[room.Center] = (item is Item.Sword or Item.Armor) && !_placedGear.Add(item) ? Item.HealingPotion : item;
        }

        LookAround();
    }

    private void LetOthersAct()
    {
        // One map serves every goblin. It ignores the goblins themselves, who sort that out when they step.
        _wayToPlayer.Clear();
        _wayToPlayer.AddGoal(Player.Position);
        _wayToPlayer.Compute(new OpenGround(Cells));

        while (_turns.TryStartTurn(out var creature))
        {
            // Everyone, so that things happen in the right order, and the poison may even be faster than the goblin whose turn it is.
            foreach (var other in _goblins.Append(Player).ToList())
            {
                AdvanceStatuses(other);
            }

            if (IsOver || creature == Player)
            {
                return;
            }

            if (_goblins.Contains(creature))
            {
                var result = ChooseAction(creature).Run(this);
                _turns.Schedule(creature, result.Time);
            }
        }
    }

    private void AdvanceStatuses(Creature creature)
    {
        while (creature.Statuses.TryAdvance(Now, out var happened))
        {
            if (happened.HasEnded)
            {
                creature.Modifiers.Remove(happened.Status);
                Tell($"{happened.Status} wears off.");
            }
            else if (happened.Status == Status.Poison)
            {
                Tell($"Poison hurts the {creature.Name} for {happened.Strength}.");
                Hurt(creature, happened.Strength);
            }
        }
    }

    private IGameAction<DungeonGame> ChooseAction(Creature goblin)
    {
        // Sight is mutual, so the player's field of view also tells who sees the player.
        goblin.IsAwake |= IsVisible(goblin.Position);
        if (!goblin.IsAwake)
        {
            return new Wait(goblin);
        }

        // Usually the next hex on the way, which in the end is the player's, and walking there is an attack. When another goblin is
        // in the way, any other hex that is no farther from the player, so that they spread out instead of queueing up.
        _wayToPlayer.TryGetCost(goblin.Position, out var best);
        var target = goblin.Position;
        for (var direction = HexDirection.East; direction <= HexDirection.SouthEast; direction++)
        {
            var next = goblin.Position.Neighbor(direction);
            if (Cells[next] != DungeonCell.Wall && (CreatureAt(next) ?? Player) == Player
                && _wayToPlayer.TryGetCost(next, out var cost)
                && (cost < best || (cost == best && target == goblin.Position)))
            {
                best = cost;
                target = next;
            }
        }

        return target == goblin.Position ? new Wait(goblin) : new Walk(goblin, target);
    }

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
