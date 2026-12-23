using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>How big a boss's fall is made.</summary>
public class VictoryTests
{
    const int Full = 100;
    static readonly FightRecord Fair = new(60, 30, 40, 60), Easy = new(8, 6, 0, Full), Close = new(90, 40, 95, 5);
    static IEnumerable<MonsterKind> Bosses => Enum.GetValues<MonsterKind>().Where(Monsters.IsBoss);

    [Fact]
    public void There_are_bosses_of_every_rank()
    {
        Assert.Equal(26, Bosses.Count());
        foreach (int rank in new[] { Victories.Good, Victories.Great, Victories.Legend })
            Assert.True(Bosses.Count(k => Victories.Rank(k) == rank) >= 5, $"rank {rank} has {Bosses.Count(k => Victories.Rank(k) == rank)}");
        Assert.Equal(Victories.Legend, Victories.Rank(MonsterKind.King));
        Assert.Equal(Victories.Good, Victories.Rank(MonsterKind.Golem));
    }

    [Fact]
    public void The_harder_the_boss_and_the_world_the_bigger()
    {
        foreach (var kind in Bosses)
        {
            int normal = Victories.Size(kind, Difficulty.Normal, 3, Fair, Full);
            Assert.Equal(Victories.Rank(kind), normal);
            Assert.InRange(Victories.Size(kind, Difficulty.Hard, 3, Fair, Full), normal, Victories.Legend);
            Assert.True(Victories.Size(kind, Difficulty.Normal, 3, Close, Full) >= normal);
            Assert.True(Victories.Size(kind, Difficulty.Normal, 3, Easy, Full) <= normal);
            // The first of each kind always gets its page in the book.
            Assert.True(Victories.Size(kind, Difficulty.Relaxed, 0, Easy, Full) >= Victories.Great);
        }
        Assert.Equal(Victories.Legend, Victories.Size(MonsterKind.Golem, Difficulty.Hard, 5, Close, Full));
        Assert.Equal(Victories.Good, Victories.Size(MonsterKind.Golem, Difficulty.Normal, 5, Easy, Full));
    }

    [Fact]
    public void It_says_how_the_fight_went()
    {
        Assert.Equal("without a scratch", Victories.Verdict(Easy, 1, Full));
        Assert.Equal("by a hair's breadth", Victories.Verdict(Close, 3, Full));
        Assert.Equal("side by side", Victories.Verdict(Fair with { Friends = 2 }, 2, Full));
        Assert.Equal("one for the songs", Victories.Verdict(Fair, 3, Full));
        Assert.Equal("in 1:00 minutes, with 30 blows", Victories.Tale(Fair));
        Assert.Equal("in 8 seconds, with 6 blows", Victories.Tale(Easy));
        Assert.Equal("in 1 second, with a single blow", Victories.Tale(new FightRecord(0.2f, 1, 0, Full)));
        Assert.Equal("in 1:00 minutes, all together", Victories.Tale(Fair with { Friends = 1 }));
    }
}
