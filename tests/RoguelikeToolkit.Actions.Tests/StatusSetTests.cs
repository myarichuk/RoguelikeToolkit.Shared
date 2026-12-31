namespace RoguelikeToolkit.Actions.Tests;

public sealed class StatusSetTests
{
    private const long Never = StatusSet<string>.Never;

    [Fact]
    public void Events_ComeInTheOrderTheyHappened()
    {
        var statuses = new StatusSet<string>();
        statuses.Apply("poison", now: 0, duration: 300, period: 100, strength: 2);
        statuses.Apply("haste", now: 50, duration: 200);
        statuses.Apply("burn", now: 50, duration: 150, period: 50);

        Assert.Empty(Advance(statuses, 99));
        Assert.Equal(["poison 2@100", "burn 1@100", "burn 1@150", "poison 2@200", "burn 1@200", "burn 1 ends@200"], Advance(statuses, 249));
        Assert.True(statuses.Has("haste"));
        Assert.Equal(["haste 1 ends@250", "poison 2@300", "poison 2 ends@300"], Advance(statuses, 100_000));
        Assert.Empty(statuses.Active);
    }

    [Fact]
    public void AStatus_IsGoneWhenItsEndIsReported()
    {
        var statuses = new StatusSet<string>();
        statuses.Apply("haste", 0, 10);

        Assert.True(statuses.Has("haste"));
        Assert.True(statuses.TryAdvance(10, out var happened));
        Assert.True(happened.HasEnded);
        Assert.False(statuses.Has("haste"));

        // So the game can give it again right away.
        statuses.Apply("haste", 10, 10);
        Assert.True(statuses.Has("haste"));
    }

    [Theory]
    [InlineData(StatusStacking.KeepBest, 3, 100, 3, 150)]
    [InlineData(StatusStacking.KeepBest, 1, 10, 2, 100)]
    [InlineData(StatusStacking.AddTime, 1, 10, 2, 110)]
    [InlineData(StatusStacking.AddTime, 3, 10, 3, 110)]
    [InlineData(StatusStacking.AddStrength, 3, 10, 5, 100)]
    [InlineData(StatusStacking.AddStrength, int.MaxValue, 100, int.MaxValue, 150)]
    [InlineData(StatusStacking.AddTime, 1, Never, 2, Never)]
    public void Stacking(StatusStacking stacking, int strength, long duration, int expectedStrength, long expectedEnd)
    {
        var statuses = new StatusSet<string>();
        statuses.Apply("x", 0, 100, strength: 2);

        statuses.Apply("x", 50, duration, strength: strength, stacking: stacking);

        var status = Assert.Single(statuses.Active);
        Assert.Equal((expectedStrength, expectedEnd), (status.Strength, status.EndsAt));
    }

    [Fact]
    public void GettingAStatusAgain_DoesNotPutOffItsNextTick()
    {
        var statuses = new StatusSet<string>();
        for (var now = 0; now < 300; now += 60)
        {
            Advance(statuses, now);
            statuses.Apply("poison", now, 300, period: 100);
        }

        Assert.Equal(300, Assert.Single(statuses.Active).NextTickAt);
    }

    [Fact]
    public void GettingAStatusAgain_CanChangeThePeriod()
    {
        var statuses = new StatusSet<string>();
        statuses.Apply("burn", 0, 200, period: 100);
        statuses.Apply("burn", 10, 100, period: 20);
        Assert.Equal(["burn 1@30", "burn 1@50"], Advance(statuses, 50));

        statuses.Apply("burn", 50, 100, period: 0);
        Assert.Equal(["burn 1 ends@200"], Advance(statuses, 1000));
    }

    [Fact]
    public void Apply_RefusesToSkipWhatIsDue()
    {
        var statuses = new StatusSet<string>();
        statuses.Apply("haste", 0, 100);

        Assert.Throws<InvalidOperationException>(() => statuses.Apply("haste", 100, 100));
        Advance(statuses, 100);
        statuses.Apply("haste", 100, 100);
        Assert.Equal(200, Assert.Single(statuses.Active).EndsAt);
    }

    [Fact]
    public void AStatusWithoutEnd_StaysUntilRemoved()
    {
        var statuses = new StatusSet<string>();
        statuses.Apply("curse", 5, Never);
        statuses.Apply("regeneration", 5, Never, period: Never - 10);

        Assert.Equal([$"regeneration 1@{Never - 5}"], Advance(statuses, Never));
        Assert.True(statuses.Remove("curse"));
        Assert.False(statuses.Remove("curse"));
        Assert.True(statuses.Has("regeneration"));
        statuses.Clear();
        Assert.Empty(statuses.Active);
    }

    [Fact]
    public void Restore_ContinuesExactlyWhereItWasSaved()
    {
        var original = new StatusSet<string>();
        original.Apply("poison", 0, 500, period: 70, strength: 3);
        original.Apply("haste", 20, 400);
        original.Apply("curse", 20, Never);
        Advance(original, 100);

        var loaded = new StatusSet<string>();
        loaded.Apply("old", 0, 10);
        loaded.Restore(original.Active);

        Assert.Equal(Advance(original, 1000), Advance(loaded, 1000));
        Assert.Equal(["curse"], loaded.Active.Select(status => status.Status));
    }

    [Fact]
    public void Restore_RejectsImpossibleValuesAndChangesNothing()
    {
        ActiveStatus<string> good = new("x", 1, 100, 0, Never);
        ActiveStatus<string>[][] bad =
        [
            [default],
            [good, good],
            [new("x", 0, 100, 0, Never)],
            [new("x", 1, -1, 0, Never)],
            [new("x", 1, 100, -1, Never)],
            [new("x", 1, 100, 10, -1)],
            [new("x", 1, 100, 0, 50)],
        ];
        var statuses = new StatusSet<string>();
        statuses.Apply("haste", 0, 10);

        foreach (var saved in bad)
        {
            Assert.Throws<ArgumentException>(() => statuses.Restore(saved));
        }

        Assert.Throws<ArgumentNullException>(() => statuses.Restore(null!));
        Assert.Equal("haste", Assert.Single(statuses.Active).Status);
    }

    [Fact]
    public void Arguments_AreChecked()
    {
        var statuses = new StatusSet<string>();

        Assert.Throws<ArgumentNullException>(() => statuses.Apply(null!, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => statuses.Apply("x", -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => statuses.Apply("x", 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => statuses.Apply("x", 0, 1, period: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => statuses.Apply("x", 0, 1, strength: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => statuses.Apply("x", 0, 1, stacking: (StatusStacking)3));
        Assert.Throws<ArgumentOutOfRangeException>(() => statuses.Apply("x", 0, 1, stacking: (StatusStacking)(-1)));
        Assert.Empty(statuses.Active);
    }

    private static List<string> Advance(StatusSet<string> statuses, long now)
    {
        var log = new List<string>();
        while (statuses.TryAdvance(now, out var happened))
        {
            log.Add($"{happened.Status} {happened.Strength}{(happened.HasEnded ? " ends" : string.Empty)}@{happened.Time}");
        }

        return log;
    }
}
