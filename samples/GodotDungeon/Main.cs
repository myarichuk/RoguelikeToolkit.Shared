using System.Collections.Generic;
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
        _player = GetNode<Node2D>("Player");
        _status = GetNode<Label>("Hud/Status");
        _map.TileSet = HexTiles.Create();
        _game = new DungeonGame(Seed);
        ShowGame();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Physical keys, so that the six keys lie around each other on every keyboard layout.
        if (@event is InputEventKey { Pressed: true } key && Keys.TryGetValue(key.PhysicalKeycode, out var direction))
        {
            _path.Clear();
            if (_game.TryStep(direction))
            {
                ShowGame();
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

        _player.Position = _map.MapToLocal(ToTile(_game.Player));
        if (isNewLevel)
        {
            GetNode<Camera2D>("Player/Camera").ResetSmoothing();
        }

        _status.Text = $"Depth {_game.Depth}\nQ E A D Z C: walk    Click: travel    Find the blue stairs";
    }

    private static Vector2I ToTile(Hex hex) => new(hex.Q, hex.R);
}
