namespace RoguelikeToolkit.Actions.Tests;

public sealed class ActionTests
{
    [Fact]
    public void Run_FollowsAlternativesToTheLastResult()
    {
        var log = new List<string>();
        var attack = new Act("attack", ActionResult<List<string>>.Done(150));
        var open = new Act("open", ActionResult<List<string>>.Instead(attack));

        var result = new Act("walk", ActionResult<List<string>>.Instead(open)).Run(log);

        Assert.Equal(["walk", "open", "attack"], log);
        Assert.True(result.IsDone);
        Assert.Equal(150, result.Time);
        Assert.Null(result.Alternative);
        Assert.Null(result.Reason);
    }

    [Fact]
    public void Impossible_TakesNoTimeAndSaysWhy()
    {
        var result = new Act("walk", ActionResult<List<string>>.Impossible("A wall.")).Run([]);

        Assert.False(result.IsDone);
        Assert.Equal(0, result.Time);
        Assert.Equal("A wall.", result.Reason);
    }

    [Fact]
    public void TheDefaultResult_IsImpossible() => Assert.Equal(ActionResult<int>.Impossible(), default);

    [Fact]
    public void AFreeAction_IsDone() => Assert.True(ActionResult<int>.Done(0).IsDone);

    [Fact]
    public void ActionsThatPointAtEachOther_Throw() =>
        Assert.Contains("Circle", Assert.Throws<InvalidOperationException>(() => new Circle().Run(0)).Message);

    [Fact]
    public void Arguments_AreChecked()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ActionResult<int>.Done(-1));
        Assert.Throws<ArgumentNullException>(() => ActionResult<int>.Instead(null!));
        Assert.Throws<ArgumentNullException>(() => ((IGameAction<int>)null!).Run(0));
    }

    private sealed record Act(string Name, ActionResult<List<string>> Result) : IGameAction<List<string>>
    {
        public ActionResult<List<string>> Perform(List<string> game)
        {
            game.Add(Name);
            return Result;
        }
    }

    private sealed record Circle : IGameAction<int>
    {
        public ActionResult<int> Perform(int game) => ActionResult<int>.Instead(this);
    }
}
