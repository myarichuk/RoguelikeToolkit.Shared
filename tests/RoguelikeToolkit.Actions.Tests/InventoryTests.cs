namespace RoguelikeToolkit.Actions.Tests;

public sealed class InventoryTests
{
    [Fact]
    public void Add_FillsStacksFirstAndReturnsWhatFits()
    {
        var bag = new Inventory<string>(3);

        Assert.Equal(3, bag.Add("arrow", 3, maxStack: 5));
        Assert.Equal(1, bag.Add("sword"));
        Assert.Equal(7, bag.Add("arrow", 10, maxStack: 5));
        Assert.Equal(["arrow 5", "sword 1", "arrow 5"], Show(bag));
        Assert.Equal(0, bag.Add("sword"));
        Assert.Equal(10, bag.CountOf("arrow"));
        Assert.Equal(0, bag.CountOf("bow"));
    }

    [Fact]
    public void TryRemove_TakesAllOrNothing()
    {
        var bag = new Inventory<string>(3);
        bag.Add("arrow", 8, maxStack: 5);
        bag.Add("sword");

        Assert.False(bag.TryRemove("arrow", 9));
        Assert.Equal(["arrow 5", "arrow 3", "sword 1"], Show(bag));
        Assert.True(bag.TryRemove("arrow", 4));
        Assert.Equal(["arrow 4", "sword 1"], Show(bag));
        Assert.True(bag.TryRemove("arrow", 4));
        Assert.False(bag.TryRemove("arrow"));
        Assert.Equal(["sword 1"], Show(bag));
    }

    [Fact]
    public void Add_LeavesAStackAloneThatIsAlreadyTooBig()
    {
        // From a save of an older version of the game, that allowed more.
        var bag = new Inventory<string>(2);
        bag.Restore([new("arrow", 20)]);

        Assert.Equal(3, bag.Add("arrow", 3, maxStack: 5));
        Assert.Equal(["arrow 20", "arrow 3"], Show(bag));
    }

    [Fact]
    public void Restore_BringsBackTheSameSlots()
    {
        var bag = new Inventory<string>(3);
        bag.Add("arrow", 8, maxStack: 5);
        var loaded = new Inventory<string>(3);
        loaded.Add("old");

        loaded.Restore(bag.Stacks);

        Assert.Equal(Show(bag), Show(loaded));
    }

    [Fact]
    public void Restore_RejectsImpossibleValuesAndChangesNothing()
    {
        var bag = new Inventory<string>(1);
        bag.Add("sword");

        Assert.Throws<ArgumentNullException>(() => bag.Restore(null!));
        Assert.Throws<ArgumentException>(() => bag.Restore([new("a", 1), new("b", 1)]));
        Assert.Throws<ArgumentException>(() => bag.Restore([default]));
        Assert.Throws<ArgumentException>(() => bag.Restore([new("a", 0)]));
        Assert.Equal(["sword 1"], Show(bag));
    }

    [Fact]
    public void Arguments_AreChecked()
    {
        var bag = new Inventory<string>(0);

        Assert.Equal(0, bag.Slots);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Inventory<string>(-1));
        Assert.Throws<ArgumentNullException>(() => bag.Add(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => bag.Add("a", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => bag.Add("a", 1, maxStack: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => bag.TryRemove("a", 0));
    }

    private static IEnumerable<string> Show(Inventory<string> bag) => bag.Stacks.Select(stack => $"{stack.Item} {stack.Count}");
}
