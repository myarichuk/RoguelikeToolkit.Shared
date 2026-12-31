using System.Collections.Generic;
using System.Linq;
using Godot;
using RoguelikeToolkit.HexGrid;

namespace GodotDungeon;

/// <summary>Shows a <see cref="DungeonGame"/> and turns input into steps. It holds no rules.</summary>
public partial class Main : Node2D
{
    private const double SecondsPerStep = 0.07;

    private static readonly Dictionary<Key, HexDirection> Keys = new()
    {
        [Key.Q] = HexDirection.NorthWest,
        [Key.E] = HexDirection.NorthEast,
        [Key.A] = HexDirection.West,
        [Key.D] = HexDirection.East,
        [Key.Z] = HexDirection.SouthWest,
        [Key.C] = HexDirection.SouthEast,
    };

    private static readonly Dictionary<Item, Color> ItemColors = new()
    {
        [Item.HealingPotion] = Colors.HotPink,
        [Item.HastePotion] = Colors.DeepSkyBlue,
        [Item.Sword] = Colors.White,
        [Item.Armor] = Colors.Orange,
    };

    private readonly List<Hex> _path = [];
    private DungeonGame _game = null!;
    private TileMapLayer _map = null!;
    private Node2D _items = null!;
    private Node2D _goblins = null!;
    private Node2D _player = null!;
    private Label _status = null!;
    private int _shownDepth;
    private int _nextStep;
    private double _untilNextStep;

    /// <summary>The seed of the whole dungeon. The same seed always gives the same levels.</summary>
    [Export]
    public ulong Seed { get; set; } = 1;

    public override void _Ready()
    {
        _map = GetNode<TileMapLayer>("Map");
        _items = GetNode<Node2D>("Items");
        _goblins = GetNode<Node2D>("Goblins");
        _player = GetNode<Node2D>("Player");
        _status = GetNode<Label>("Hud/Status");
        _map.TileSet = HexTiles.Create();
        StartGame();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Physical keys, so that the six keys lie around each other on every keyboard layout.
        if (@event is InputEventKey { Pressed: true } key)
        {
            _path.Clear();
            if (Keys.TryGetValue(key.PhysicalKeycode, out var direction))
            {
                _game.TryAct(new Walk(_game.Player, _game.Player.Position.Neighbor(direction)));
                ShowGame();
            }
            else if (key.PhysicalKeycode == Key.S)
            {
                _game.TryAct(new Wait(_game.Player));
                ShowGame();
            }
            else if (key.PhysicalKeycode is >= Key.Key1 and <= Key.Key9)
            {
                _game.TryAct(new UseItem(_game.Player, (int)(key.PhysicalKeycode - Key.Key1)));
                ShowGame();
            }
            else if (key.PhysicalKeycode == Key.R && _game.IsOver)
            {
                StartGame();
            }
        }
        else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            var tile = _map.LocalToMap(_map.GetLocalMousePosition());
            _game.TryFindPath(new Hex(tile.X, tile.Y), _path);
            _nextStep = 0;
            _untilNextStep = 0;
        }
    }

    public override void _Process(double delta)
    {
        _untilNextStep -= delta;
        if (_nextStep >= _path.Count || _untilNextStep > 0)
        {
            return;
        }

        _untilNextStep = SecondsPerStep;
        _game.TryAct(new Walk(_game.Player, _path[_nextStep++]));
        if (_game.Goblins.Any(goblin => _game.IsVisible(goblin.Position)))
        {
            // With a goblin in sight, every step should be a decision.
            _path.Clear();
        }

        ShowGame();
    }

    private void StartGame()
    {
        _game = new DungeonGame(Seed);
        _shownDepth = 0;
        ShowGame();
    }

    private void ShowGame()
    {
        var isNewLevel = _shownDepth != _game.Depth;
        if (isNewLevel)
        {
            _shownDepth = _game.Depth;
            _path.Clear();
            _map.Clear();
        }

        ShowMap();
        ShowItems();
        ShowGoblins();

        _player.Position = _map.MapToLocal(ToTile(_game.Player.Position));
        if (isNewLevel)
        {
            GetNode<Camera2D>("Player/Camera").ResetSmoothing();
        }

        _status.Text = _game.IsOver
            ? $"You died on level {_game.Depth}. R: try again\n{DescribeMessages()}"
            : $"Depth {_game.Depth}    Health {_game.Player.Health}    {DescribeStatuses()}\n"
                + $"{DescribeBag()}\n"
                + "Q E A D Z C: walk or attack    S: wait    Click: travel    Find the blue stairs\n\n"
                + DescribeMessages();
    }

    private string DescribeStatuses() => string.Join(
        "    ", _game.Player.Statuses.Active.Select(status => $"{status.Status} ({status.EndsAt - _game.Now})"));

    private string DescribeBag() => _game.Bag.Stacks.Count == 0
        ? "Your bag is empty"
        : string.Join("    ", _game.Bag.Stacks.Select((stack, slot) => $"{slot + 1}: {stack.Item.Name()} x{stack.Count}"));

    private string DescribeMessages() => string.Join("\n", _game.Messages.TakeLast(5));

    private void ShowMap()
    {
        var area = _game.Cells.Area;
        for (var i = 0; i < area.Count; i++)
        {
            var hex = area.HexAt(i);
            if (_game.IsExplored(hex))
            {
                var kind = hex == _game.Exit ? 3 : (int)_game.Cells[hex];
                _map.SetCell(ToTile(hex), HexTiles.SourceId, new Vector2I(kind, _game.IsVisible(hex) ? 0 : 1));
            }
        }
    }

    private void ShowItems()
    {
        var seen = _game.Items.Where(item => _game.IsExplored(item.Key));
        ShowShapes(_items, [new(0, -6), new(6, 0), new(0, 6), new(-6, 0)], seen.Select(item => (item.Key, ItemColors[item.Value])));
    }

    private void ShowGoblins()
    {
        var visible = _game.Goblins.Where(goblin => _game.IsVisible(goblin.Position));
        ShowShapes(
            _goblins,
            [new(0, -10), new(9, 7), new(-9, 7)],
            visible.Select(goblin => (goblin.Position, goblin.IsPoisonous ? Colors.LimeGreen : Colors.DarkRed)));
    }

    // Reuses the nodes from last time, and hides the ones that are too many.
    private void ShowShapes(Node2D parent, Vector2[] polygon, IEnumerable<(Hex Position, Color Color)> shapes)
    {
        var used = 0;
        foreach (var (position, color) in shapes)
        {
            if (used == parent.GetChildCount())
            {
                parent.AddChild(new Polygon2D { Polygon = polygon });
            }

            var shape = parent.GetChild<Polygon2D>(used++);
            shape.Visible = true;
            shape.Color = color;
            shape.Position = _map.MapToLocal(ToTile(position));
        }

        for (; used < parent.GetChildCount(); used++)
        {
            parent.GetChild<Polygon2D>(used).Visible = false;
        }
    }

    private static Vector2I ToTile(Hex hex) => new(hex.Q, hex.R);
}
