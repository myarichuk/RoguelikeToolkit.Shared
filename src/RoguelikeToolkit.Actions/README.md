# RoguelikeToolkit.Actions

Building blocks for the rules of a turn-based game: actions, damage and healing, modifiers, status effects and inventories. Zero
dependencies, `netstandard2.1` (Unity 2021.2+), and no reference to any engine or entity system.

There is no `Damage` class with an armor formula in here. Those rules are your game. These are the parts that are the same in
every game, and easy to get subtly wrong.

## Actions

The player's input and the monsters' AI only choose an action. The action knows whether it is possible, does it, and says how long
it took.

```csharp
public sealed record Walk(Creature Actor, Hex To) : IGameAction<Game>
{
    public ActionResult<Game> Perform(Game game)
    {
        if (game.IsWall(To))
            return ActionResult<Game>.Impossible("There is a wall.");      // no time passes
        if (game.CreatureAt(To) is { } other)
            return ActionResult<Game>.Instead(new Attack(Actor, other));

        Actor.Position = To;
        return ActionResult<Game>.Done(time: 100);
    }
}

var result = new Walk(player, target).Run(game);                           // follows Instead
if (result.IsDone)
    turns.Schedule(player, result.Time);                                   // TurnQueue, from RoguelikeToolkit.Turns
```

## Damage, armor, speed

`ModifierSet` holds everything that changes a creature's numbers, by where it comes from. `Gauge` is an amount that stays between 0
and a maximum.

```csharp
player.Modifiers.Set(Stat.DamageDealt, sword, add: 2);
goblin.Modifiers.Set(Stat.DamageTaken, leather, add: -1);
goblin.Modifiers.Set(Stat.FireTaken, amulet, percent: -50);

var damage = player.Modifiers.Apply(Stat.DamageDealt, dice.Roll());
var lost = goblin.Health.Reduce(goblin.Modifiers.Apply(Stat.DamageTaken, damage));

player.Modifiers.Remove(sword);                                            // taken off: everything it did is gone
```

Fixed amounts are added up first, then percentages, so the order in which things were put on never matters. The result is a whole
number, rounded down and never negative.

## Status effects

```csharp
goblin.Statuses.Apply(Status.Poison, turns.Now, duration: 500, period: 100, stacking: StatusStacking.AddStrength);

// Before anyone acts:
while (goblin.Statuses.TryAdvance(turns.Now, out var happened))
{
    if (happened.HasEnded)
        goblin.Modifiers.Remove(happened.Status);
    else
        goblin.Health.Reduce(happened.Strength);
}
```

- What happened comes **in the order it happened**, also when a lot of time has passed.
- Getting a status again **does not put off its next tick**. Otherwise a fast attacker would make its own poison harmless.
- `Apply` throws when something is due that you have not asked for yet, instead of bringing an ended status back to life.
- Use **one clock for the whole game**. A clock that starts at 0 on every level would make old statuses last far too long.

## Inventory

```csharp
var bag = new Inventory<Item>(slots: 9);
var taken = bag.Add(potion, count: 3, maxStack: 5);                        // how many fit
if (bag.TryRemove(potion))
    player.Health.Restore(8);
```

## Saving

Save `Statuses.Active`, `Bag.Stacks` and the two numbers of each `Gauge`, and give them back with `Restore` or the constructor.
Modifiers are not saved. Set them again from what the creature wears and suffers from, so that they cannot disagree with it.

Apache-2.0.
