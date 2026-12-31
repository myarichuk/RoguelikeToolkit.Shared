using RoguelikeToolkit.Actions;
using RoguelikeToolkit.DungeonGeneration;
using RoguelikeToolkit.HexGrid;
using Result = RoguelikeToolkit.Actions.ActionResult<GodotDungeon.DungeonGame>;

namespace GodotDungeon;

/// <summary>Lets the others act first.</summary>
public sealed record Wait(Creature Actor) : IGameAction<DungeonGame>
{
    public Result Perform(DungeonGame game) => Result.Done(Actor.ActionTime);
}

/// <summary>Walks to a neighboring hex. Whoever stands there gets attacked instead.</summary>
public sealed record Walk(Creature Actor, Hex To) : IGameAction<DungeonGame>
{
    public Result Perform(DungeonGame game)
    {
        if (Hex.Distance(Actor.Position, To) != 1 || game.Cells[To] == DungeonCell.Wall)
        {
            return Result.Impossible();
        }

        if (game.CreatureAt(To) is { } other)
        {
            return Result.Instead(new Attack(Actor, other));
        }

        var time = Actor.ActionTime;
        game.Move(Actor, To);
        return Result.Done(time);
    }
}

/// <summary>Hits a creature.</summary>
public sealed record Attack(Creature Actor, Creature Target) : IGameAction<DungeonGame>
{
    private const int PoisonDuration = 400;
    private const int PoisonPeriod = 100;

    public Result Perform(DungeonGame game)
    {
        var damage = Actor.Modifiers.Apply(Stat.DamageDealt, game.Roll(Actor.MaxDamage));
        damage = Target.Modifiers.Apply(Stat.DamageTaken, damage);
        game.Tell($"The {Actor.Name} hits the {Target.Name} for {damage}.");
        if (Actor.IsPoisonous && damage > 0)
        {
            Target.Statuses.Apply(Status.Poison, game.Now, PoisonDuration, PoisonPeriod);
        }

        game.Hurt(Target, damage);
        return Result.Done(Actor.ActionTime);
    }
}

/// <summary>Drinks a potion, or puts something on.</summary>
public sealed record UseItem(Creature Actor, int Slot) : IGameAction<DungeonGame>
{
    private const int HealingAmount = 12;
    private const int HasteDuration = 1000;

    public Result Perform(DungeonGame game)
    {
        if (Slot >= game.Bag.Stacks.Count)
        {
            return Result.Impossible("There is nothing in that slot.");
        }

        var item = game.Bag.Stacks[Slot].Item;
        var time = Actor.ActionTime;
        switch (item)
        {
            case Item.HealingPotion:
                if (Actor.Health.Current == Actor.Health.Max && !Actor.Statuses.Has(Status.Poison))
                {
                    return Result.Impossible("You are not hurt.");
                }

                Actor.Statuses.Remove(Status.Poison);
                game.Tell($"The potion heals {Actor.Health.Restore(HealingAmount)}, and any poison.");
                break;

            case Item.HastePotion:
                Actor.Statuses.Apply(Status.Haste, game.Now, HasteDuration, stacking: StatusStacking.AddTime);
                Actor.Modifiers.Set(Stat.ActionTime, Status.Haste, percent: -50);
                game.Tell("Everything around you slows down.");
                break;

            case Item.Sword:
                Actor.Modifiers.Set(Stat.DamageDealt, item, add: 2);
                game.Tell("You wield the sword: 2 more damage.");
                break;

            case Item.Armor:
                Actor.Modifiers.Set(Stat.DamageTaken, item, add: -1);
                game.Tell("You put on the armor: 1 less damage from every hit.");
                break;
        }

        game.Bag.TryRemove(item);
        return Result.Done(time);
    }
}
