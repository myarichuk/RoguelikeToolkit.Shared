using RoguelikeToolkit.Actions;
using RoguelikeToolkit.HexGrid;

namespace GodotDungeon;

/// <summary>The numbers that items and statuses can change.</summary>
public enum Stat
{
    DamageDealt,
    DamageTaken,
    ActionTime,
}

/// <summary>What a creature can suffer from, or enjoy, for a while.</summary>
public enum Status
{
    Poison,
    Haste,
}

/// <summary>The player or a goblin.</summary>
public sealed class Creature(string name, Hex position, int health, int maxDamage, int actionTime)
{
    public string Name { get; } = name;

    public Hex Position { get; set; } = position;

    public Gauge Health { get; } = new(health);

    /// <summary>An attack does 1 to this much damage, before modifiers.</summary>
    public int MaxDamage { get; } = maxDamage;

    /// <summary>Goblins with a poisoned blade also poison whom they hit.</summary>
    public bool IsPoisonous { get; init; }

    public StatusSet<Status> Statuses { get; } = new();

    /// <summary>What items and statuses change. The source is the <see cref="Item"/> or the <see cref="Status"/>.</summary>
    public ModifierSet<Stat, object> Modifiers { get; } = new();

    /// <summary>
    /// How long a step or an attack takes. The player needs 100, so a goblin with 150 acts twice for the player's three times.
    /// </summary>
    public int ActionTime => Modifiers.Apply(Stat.ActionTime, actionTime);

    /// <summary>Goblins do nothing until they notice the player.</summary>
    public bool IsAwake { get; set; }
}
