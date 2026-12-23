using Highmeadow.Core;
using Xunit;

namespace Highmeadow.Core.Tests;

public class PrizeTests
{
    [Fact]
    public void Every_achievement_has_a_prize_and_the_big_ones_give_more()
    {
        foreach (var a in Achievements.All)
        {
            var p = Achievements.PrizeFor(a.Id);
            Assert.True(p.Gold > 0 && p.Xp > 0, a.Id);
            Assert.True(p.Item == null || ItemDb.Exists(p.Item), a.Id);
        }
        Assert.True(Achievements.PrizeFor("millionaire").Gold > Achievements.PrizeFor("first_sale").Gold);
        Assert.Equal(1, Achievements.PrizeFor("millionaire").Points);
    }

    [Fact]
    public void A_prize_is_given_once_with_the_perk_bonus()
    {
        var s = GameState.NewGame(1);
        var a = Achievements.All.First(x => x.Id == "bumper");
        int gold = s.Gold, bars = s.Inventory.Count("gold_bar");
        var ev = new List<GameEvent>();
        var p = s.ClaimPrize(a, ev);
        Assert.True(s.Gold >= gold + p.Gold); // the XP may bring a level, and its gift too
        Assert.True(s.Inventory.Count("gold_bar") >= bars + 2);
        Assert.True(s.PrizeClaimed("bumper"));
        int after = s.Gold;
        s.ClaimPrize(a, ev);
        Assert.Equal(after, s.Gold);
        Assert.Equal(440, Achievements.PrizeFor("bumper", 0.1f).Gold);
    }

    [Fact]
    public void Levels_bring_gifts_and_every_tenth_a_diamond()
    {
        Assert.Null(Achievements.GiftFor(3).Item);
        Assert.Equal("gold_bar", Achievements.GiftFor(5).Item);
        var ten = Achievements.GiftFor(10);
        Assert.Equal(("diamond", 1, 1), (ten.Item, ten.Count, ten.Points));
        var s = GameState.NewGame(1);
        int gold = s.Gold;
        var ev = new List<GameEvent>();
        s.GainXp(Skills.XpToNext(s.Level), -1, -1, ev);
        Assert.Equal(gold + Achievements.GiftFor(s.Level).Gold, s.Gold);
        Assert.Contains(ev, e => e.Kind == Fx.LevelUp && e.Text!.EndsWith("g"));
    }
}
