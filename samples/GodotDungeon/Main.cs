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

    private readonly List<Hex> _path = [];
    private DungeonGame _game = null!;
    private TileMapLayer _map = null!;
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
                _game.TryStepTo(_game.Player.Position.Neighbor(direction));
                ShowGame();
            }
            else if (key.PhysicalKeycode == Key.S)
            {
                _game.Wait();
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
        _game.TryStepTo(_path[_nextStep++]);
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
        ShowGoblins();

        _player.Position = _map.MapToLocal(ToTile(_game.Player.Position));
        if (isNewLevel)
        {
            GetNode<Camera2D>("Player/Camera").ResetSmoothing();
        }

        _status.Text = _game.IsOver
            ? $"The goblins got you on level {_game.Depth}. R: try again"
            : $"Depth {_game.Depth}    Health {_game.Player.Health}\n"
                + "Q E A D Z C: walk or attack    S: wait    Click: travel    Find the blue stairs";
    }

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

    private void ShowGoblins()
    {
        var visible = _game.Goblins.Where(goblin => _game.IsVisible(goblin.Position)).ToList();
        while (_goblins.GetChildCount() < visible.Count)
        {
            _goblins.AddChild(new Polygon2D { Color = Colors.DarkRed, Polygon = [new(0, -10), new(9, 7), new(-9, 7)] });
        }

        for (var i = 0; i < _goblins.GetChildCount(); i++)
        {
            var shape = _goblins.GetChild<Polygon2D>(i);
            shape.Visible = i < visible.Count;
            if (shape.Visible)
            {
                shape.Position = _map.MapToLocal(ToTile(visible[i].Position));
            }
        }
    }

    private static Vector2I ToTile(Hex hex) => new(hex.Q, hex.R);
}
