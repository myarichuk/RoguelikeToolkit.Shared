namespace RoguelikeToolkit.Turns.Tests;

public sealed class TurnQueueTests
{
    [Fact]
    public void FasterActors_ActMoreOften()
    {
        var queue = new TurnQueue<string>();
        queue.Schedule("orc", 100);
        queue.Schedule("bat", 50);

        Assert.Equal(["bat@50", "orc@100", "bat@100", "bat@150", "orc@200", "bat@200"], Play(queue, 6));
    }

    [Fact]
    public void Ties_GoToWhoeverWasScheduledFirst()
    {
        var queue = new TurnQueue<string>();
        foreach (var name in new[] { "c", "a", "d", "b", "e" })
        {
            queue.Schedule(name, 10);
        }

        queue.Schedule("a", 10);

        Assert.Equal(["c", "d", "b", "e", "a"], queue.Capture().Turns.Select(turn => turn.Actor));
    }

    [Fact]
    public void ATurn_LastsUntilItIsEnded()
    {
        var queue = new TurnQueue<string>();
        queue.Schedule("player", 5);
        queue.Schedule("goblin", 5);

        Assert.Equal(0, queue.Now);
        Assert.True(queue.TryStartTurn(out var actor));
        Assert.Equal("player", actor);
        Assert.Equal(5, queue.Now);

        // Somebody arriving during the turn does not steal it.
        queue.Schedule("ghost", 0);
        Assert.True(queue.TryStartTurn(out actor));
        Assert.Equal("player", actor);
        Assert.Equal(3, queue.Count);

        queue.Schedule("player", 0);
        Assert.Equal(["goblin", "ghost", "player"], queue.Capture().Turns.Select(turn => turn.Actor));
    }

    [Fact]
    public void Remove_AlsoWorksDuringTheActorsOwnTurn()
    {
        var queue = new TurnQueue<string>();
        queue.Schedule("bomb", 1);
        queue.Schedule("player", 2);
        queue.TryStartTurn(out _);

        Assert.True(queue.Remove("bomb"));
        Assert.False(queue.Remove("bomb"));
        Assert.True(queue.TryStartTurn(out var actor));
        Assert.Equal("player", actor);
        Assert.True(queue.Remove("player"));
        Assert.False(queue.TryStartTurn(out actor));
        Assert.Null(actor);
        Assert.Equal(2, queue.Now);
    }

    // The oracle keeps a plain list and picks the best entry by looking at all of them.
    [Fact]
    public void AnySequenceOfCalls_MatchesASimpleList()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var random = new Random(seed);
            var queue = new TurnQueue<int>();
            var list = new List<(int Actor, long Time, int Order)>();
            var now = 0L;
            for (var order = 0; order < 500; order++)
            {
                var actor = random.Next(30);
                switch (random.Next(4))
                {
                    case 0:
                        Assert.Equal(list.RemoveAll(entry => entry.Actor == actor) == 1, queue.Remove(actor));
                        break;
                    case 1 when list.Count > 0:
                        var next = list.MinBy(entry => (entry.Time, entry.Order));
                        now = next.Time;
                        Assert.True(queue.TryStartTurn(out var started));
                        Assert.Equal(next.Actor, started);
                        break;
                    default:
                        var delay = random.Next(20);
                        list.RemoveAll(entry => entry.Actor == actor);
                        list.Add((actor, now + delay, order));
                        queue.Schedule(actor, delay);
                        break;
                }

                Assert.Equal(now, queue.Now);
                Assert.Equal(list.Count, queue.Count);
                if (order % 50 == 0)
                {
                    // Going through a snapshot must change nothing.
                    var copy = new TurnQueue<int>();
                    copy.Restore(queue.Capture());
                    queue = copy;
                }
            }

            Assert.Equal(
                list.OrderBy(entry => (entry.Time, entry.Order)).Select(entry => (entry.Actor, entry.Time)),
                queue.Capture().Turns.Select(turn => (turn.Actor, turn.Time)));
        }
    }

    [Fact]
    public void SavingMidTurn_ContinuesTheSameGame()
    {
        var original = new TurnQueue<string>();
        original.Schedule("orc", 100);
        original.Schedule("bat", 50);
        Play(original, 3);
        original.TryStartTurn(out _);

        var restored = new TurnQueue<string>();
        restored.Schedule("somebody else", 7);
        restored.Restore(original.Capture());

        Assert.Equal(original.Now, restored.Now);
        Assert.Equal(Play(original, 20), Play(restored, 20));
    }

    [Fact]
    public void Clear_StartsOver()
    {
        var queue = new TurnQueue<string>();
        queue.Schedule("orc", 100);
        queue.TryStartTurn(out _);

        queue.Clear();

        Assert.Equal(0, queue.Now);
        Assert.Equal(0, queue.Count);
        Assert.False(queue.TryStartTurn(out _));
    }

    [Fact]
    public void BadSnapshots_Throw_AndChangeNothing()
    {
        var queue = new TurnQueue<string>();
        queue.Schedule("orc", 100);

        Assert.All(
            new[]
            {
                default,
                Snapshot(5, ("a", 4)),
                Snapshot(0, ("a", 4), ("b", 3)),
                Snapshot(0, ("a", 4), ("a", 5)),
                Snapshot(0, ("a", 4), (null!, 5)),
            },
            snapshot => Assert.Throws<ArgumentException>(() => queue.Restore(snapshot)));
        Assert.Equal(["orc@100"], Play(queue, 1));
    }

    [Fact]
    public void BadArguments_Throw_AndChangeNothing()
    {
        var queue = new TurnQueue<string>();
        queue.Schedule("orc", 100);
        queue.TryStartTurn(out _);

        Assert.Throws<ArgumentNullException>(() => queue.Schedule(null!, 1));
        Assert.Throws<ArgumentNullException>(() => queue.Remove(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => queue.Schedule("orc", -1));
        Assert.Throws<OverflowException>(() => queue.Schedule("orc", long.MaxValue));
        Assert.Equal(["orc@100"], Play(queue, 1));
    }

    [Fact]
    public void WarmedUp_AllocatesNothing()
    {
        var queue = new TurnQueue<int>();
        for (var actor = 0; actor < 100; actor++)
        {
            queue.Schedule(actor, actor % 7);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            queue.TryStartTurn(out var actor);
            queue.Schedule(actor, 1 + (actor % 13));
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static TurnQueueSnapshot<string> Snapshot(long now, params (string Actor, long Time)[] turns) =>
        new(now, turns.Select(turn => new ScheduledTurn<string>(turn.Actor, turn.Time)).ToArray());

    /// <summary>Plays some turns, where a bat takes 50 per action and everyone else 100.</summary>
    private static List<string> Play(TurnQueue<string> queue, int turns)
    {
        var log = new List<string>();
        for (var i = 0; i < turns; i++)
        {
            Assert.True(queue.TryStartTurn(out var actor));
            log.Add($"{actor}@{queue.Now}");
            queue.Schedule(actor, actor == "bat" ? 50 : 100);
        }

        return log;
    }
}
