using RoguelikeToolkit.HexGrid;

namespace GodotDungeon;

/// <summary>The player or a goblin.</summary>
public sealed class Creature(Hex position, int health, int actionTime)
{
    public Hex Position { get; set; } = position;

    public int Health { get; set; } = health;

    /// <summary>How long a step or an attack takes. The player needs 100, so a goblin with 150 acts twice for the player's three times.</summary>
    public int ActionTime { get; } = actionTime;

    /// <summary>Goblins do nothing until they notice the player.</summary>
    public bool IsAwake { get; set; }
}
