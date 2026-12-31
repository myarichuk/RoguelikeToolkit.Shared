namespace RoguelikeToolkit.Actions.Tests;

public sealed class ModifierSetTests
{
    [Fact]
    public void Amounts_ComeBeforePercentages_InAnyOrder()
    {
        (string Source, int Add, int Percent)[] all = [("sword", 2, 0), ("rage", 0, 50), ("bless", 1, 50), ("curse", -1, -25)];
        foreach (var order in new[] { all, all.Reverse().ToArray() })
        {
            var modifiers = new ModifierSet<string, string>();
            foreach (var (source, add, percent) in order)
            {
                modifiers.Set("damage", source, add, percent);
            }

            // (5 + 2) * 1.75 = 12.25
            Assert.Equal(12, modifiers.Apply("damage", 5));
            Assert.Equal(5, modifiers.Apply("speed", 5));
        }
    }

    [Fact]
    public void Set_ReplacesWhatTheSameSourceDidToTheSameStat()
    {
        var modifiers = new ModifierSet<string, string>();
        modifiers.Set("damage", "sword", add: 2);
        modifiers.Set("speed", "sword", add: 10);
        modifiers.Set("damage", "ring", add: 1);
        modifiers.Set("damage", "sword", add: 5);

        Assert.Equal(3, modifiers.Count);
        Assert.Equal(6, modifiers.Apply("damage", 0));
        Assert.Equal(10, modifiers.Apply("speed", 0));
    }

    [Fact]
    public void Remove_TakesEverythingOfASource()
    {
        var modifiers = new ModifierSet<string, string>();
        modifiers.Set("damage", "sword", add: 2);
        modifiers.Set("speed", "sword", add: 10);
        modifiers.Set("damage", "ring", add: 1);

        Assert.True(modifiers.Remove("sword"));
        Assert.False(modifiers.Remove("sword"));
        Assert.Equal(1, modifiers.Apply("damage", 0));
        Assert.Equal(0, modifiers.Apply("speed", 0));
    }

    [Theory]
    [InlineData(3, -5, 0, 0)]
    [InlineData(3, 0, -100, 0)]
    [InlineData(-3, -5, -200, 0)]
    [InlineData(3, 0, -50, 1)]
    [InlineData(int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue)]
    public void Results_AreRoundedDownAndNeverLeaveTheRange(int value, int add, int percent, int expected)
    {
        var modifiers = new ModifierSet<string, string>();
        modifiers.Set("x", "source", add, percent);

        Assert.Equal(expected, modifiers.Apply("x", value));
    }

    [Fact]
    public void Arguments_AreChecked()
    {
        var modifiers = new ModifierSet<string, string>();

        Assert.Throws<ArgumentNullException>(() => modifiers.Set(null!, "sword"));
        Assert.Throws<ArgumentNullException>(() => modifiers.Set("damage", null!));
    }
}
