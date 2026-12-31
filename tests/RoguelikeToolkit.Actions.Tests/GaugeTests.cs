namespace RoguelikeToolkit.Actions.Tests;

public sealed class GaugeTests
{
    [Fact]
    public void ReduceAndRestore_StayInBoundsAndReturnTheRealChange()
    {
        var health = new Gauge(10);

        Assert.Equal(7, health.Reduce(7));
        Assert.False(health.IsEmpty);
        Assert.Equal(3, health.Reduce(int.MaxValue));
        Assert.True(health.IsEmpty);
        Assert.Equal(4, health.Restore(4));
        Assert.Equal("4/10", health.ToString());
        Assert.Equal(6, health.Restore(int.MaxValue));
        Assert.Equal(10, health.Current);
    }

    [Fact]
    public void SetMax_LosesWhatNoLongerFits()
    {
        var health = new Gauge(8, 10);

        health.SetMax(5);
        Assert.Equal((5, 5), (health.Current, health.Max));
        health.SetMax(20);
        Assert.Equal((5, 20), (health.Current, health.Max));
    }

    [Fact]
    public void Arguments_AreChecked()
    {
        var health = new Gauge(5);

        Assert.Throws<ArgumentOutOfRangeException>(() => new Gauge(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Gauge(-1, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Gauge(6, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => health.Reduce(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => health.Restore(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => health.SetMax(-1));
        Assert.Equal("5/5", health.ToString());
    }
}
