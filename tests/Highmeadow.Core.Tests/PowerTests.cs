using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The superpowers: nobody begins with one; sparks learn and better them, and four at most are on the keys.</summary>
public class PowerTests
{
    static GameState Farm(int level = 1)
    {
        var s = GameState.NewGame(5);
        s.Level = level;
        return s;
    }

    [Fact]
    public void Nobody_begins_with_a_power_or_with_a_second_jump()
    {
        var s = Farm();
        Assert.Empty(s.PowersKnown);
        Assert.All(s.PowerSlots, p => Assert.Null(p));
        Assert.Equal(0, s.Sparks);
        Assert.False(s.Has("light_feet"));
        Assert.All(Powers.All, d => Assert.False(s.LearnPower(d.Kind)));
        Assert.Empty(s.PowersKnown);
    }

    [Fact]
    public void There_are_ten_and_more_each_with_a_name_and_a_place_of_its_own()
    {
        Assert.True(Powers.All.Length >= 10);
        Assert.Equal(Enum.GetValues<Power>().Length, Powers.All.Length);
        for (int i = 0; i < Powers.All.Length; i++) Assert.Equal((Power)i, Powers.All[i].Kind);
        Assert.Equal(Powers.All.Length, Powers.All.Select(d => d.Name).Distinct().Count());
        Assert.Equal(Powers.All.Length, Powers.All.Select(d => d.Id).Distinct().Count());
        foreach (var d in Powers.All)
            for (int strong = 0; strong <= Powers.MostStrong; strong++)
            {
                Assert.InRange(Powers.Says(d.Kind, strong).Length, 30, 130);
                if (strong < Powers.MostStrong)
                {
                    Assert.InRange(Powers.Stronger(d.Kind, strong).Length, 5, 32);
                    // Every step does more of something.
                    Assert.True(Powers.Might(d.Kind, strong + 1) > Powers.Might(d.Kind, strong) || Powers.Reach(d.Kind, strong + 1) > Powers.Reach(d.Kind, strong)
                        || Powers.Lasts(d.Kind, strong + 1) > Powers.Lasts(d.Kind, strong) || d.Kind == Power.Heal && Powers.Mends(strong + 1) > Powers.Mends(strong), d.Id);
                }
            }
    }

    [Fact]
    public void A_level_brings_a_spark_and_so_does_the_first_boss_of_each_kind()
    {
        var s = Farm(6);
        Assert.Equal(5, s.Sparks);
        var boss = Enum.GetValues<MonsterKind>().First(Monsters.IsBoss);
        s.Counters["beast:" + boss.ToString().ToLowerInvariant()] = 1;
        Assert.Equal(6, s.Sparks);
        s.Counters["beast:" + boss.ToString().ToLowerInvariant()] = 4;
        Assert.Equal(6, s.Sparks);
        s.Counters["beast:slime"] = 40;
        Assert.Equal(6, s.Sparks);
    }

    [Fact]
    public void It_rests_a_minute_at_first_and_twenty_seconds_at_best()
    {
        var s = Farm(60);
        Assert.False(s.Quicken(Power.Fire));
        Assert.False(s.Strengthen(Power.Fire));
        Assert.True(s.LearnPower(Power.Fire));
        Assert.False(s.LearnPower(Power.Fire));
        Assert.Equal(60, s.RestOf(Power.Fire));
        float last = 60;
        for (int i = 0; i < Powers.MostQuick; i++)
        {
            int had = s.Sparks, cost = Powers.QuickCost(i);
            Assert.True(s.Quicken(Power.Fire));
            Assert.Equal(had - cost, s.Sparks);
            Assert.True(s.RestOf(Power.Fire) < last);
            last = s.RestOf(Power.Fire);
        }
        Assert.Equal(20, last);
        Assert.False(s.Quicken(Power.Fire));
        for (int i = 0; i < Powers.MostStrong; i++) Assert.True(s.Strengthen(Power.Fire));
        Assert.False(s.Strengthen(Power.Fire));
        Assert.Equal(s.SparksEarned - Powers.Spent(Powers.MostQuick, Powers.MostStrong), s.Sparks);
        // The others haven't changed.
        Assert.True(s.LearnPower(Power.Rain));
        Assert.Equal(60, s.RestOf(Power.Rain));
    }

    [Fact]
    public void No_spark_is_spent_that_isnt_there()
    {
        var s = Farm(3);
        Assert.True(s.LearnPower(Power.Heal));
        Assert.True(s.Quicken(Power.Heal));
        Assert.Equal(0, s.Sparks);
        Assert.False(s.Quicken(Power.Heal));
        Assert.False(s.Strengthen(Power.Heal));
        Assert.False(s.LearnPower(Power.Frost));
        Assert.Equal(50, s.RestOf(Power.Heal));
    }

    [Fact]
    public void Four_at_most_are_on_the_keys_and_none_on_two()
    {
        var s = Farm(20);
        foreach (var p in new[] { Power.Fire, Power.Frost, Power.Bolt, Power.Quake, Power.Dash }) Assert.True(s.LearnPower(p));
        Assert.Equal(new Power?[] { Power.Fire, Power.Frost, Power.Bolt, Power.Quake }, s.PowerSlots);
        // A fifth takes somebody's place.
        Assert.True(s.PutOnKey(Power.Dash, 1));
        Assert.Equal(new Power?[] { Power.Fire, Power.Dash, Power.Bolt, Power.Quake }, s.PowerSlots);
        // Two change places.
        Assert.True(s.PutOnKey(Power.Quake, 0));
        Assert.Equal(new Power?[] { Power.Quake, Power.Dash, Power.Bolt, Power.Fire }, s.PowerSlots);
        // Put where it is, it comes off.
        Assert.True(s.PutOnKey(Power.Bolt, 2));
        Assert.Null(s.PowerSlots[2]);
        Assert.False(s.PutOnKey(Power.Stars, 2));
        Assert.False(s.PutOnKey(Power.Fire, 4));
        Assert.False(s.PutOnKey(Power.Fire, -1));
    }

    [Fact]
    public void They_are_saved_and_an_old_world_has_none_but_its_sparks()
    {
        var s = Farm(30);
        s.LearnPower(Power.Stars);
        s.LearnPower(Power.Wind);
        s.Quicken(Power.Stars);
        s.Quicken(Power.Stars);
        s.Strengthen(Power.Wind);
        s.PutOnKey(Power.Wind, 3);
        var data = SaveSystem.ToData(s);
        var back = SaveSystem.FromData(data);
        Assert.Equal(s.PowersKnown.OrderBy(p => p.Key), back.PowersKnown.OrderBy(p => p.Key));
        Assert.Equal(s.PowerSlots, back.PowerSlots);
        Assert.Equal(s.Sparks, back.Sparks);

        data.Powers = null;
        data.PowerSlots = null;
        var old = SaveSystem.FromData(data);
        Assert.Empty(old.PowersKnown);
        Assert.All(old.PowerSlots, p => Assert.Null(p));
        Assert.Equal(29, old.Sparks);
    }

    [Fact]
    public void Nonsense_in_a_save_does_no_harm()
    {
        var data = SaveSystem.ToData(Farm(5));
        data.Powers = new() { "fire:99:-3", "nothing:1:1", "", "frost", "rain:x:y" };
        data.PowerSlots = new() { "fire", "fire", "stars", "frost", "rain", "rain" };
        var s = SaveSystem.FromData(data);
        Assert.Equal((Powers.MostQuick, 0), s.PowersKnown[Power.Fire]);
        Assert.Equal((0, 0), s.PowersKnown[Power.Frost]);
        Assert.Equal((0, 0), s.PowersKnown[Power.Rain]);
        Assert.Equal(3, s.PowersKnown.Count);
        Assert.Equal(new Power?[] { Power.Fire, null, null, Power.Frost }, s.PowerSlots);
        Assert.Equal(0, s.Sparks);
    }

    [Fact]
    public void The_harvest_wind_picks_what_is_ripe_and_the_rain_song_waters_the_beds()
    {
        var s = Farm(5);
        var ev = new List<GameEvent>();
        var (x, y) = Field(s);
        int beds = 0;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                s.World.SetGround(x + dx, y + dy, Ground.Tilled);
                s.World.Crops[s.World.Idx(x + dx, y + dy)] = Crop.Ripe(CropDb.Get("radish")!);
                beds++;
            }
        Assert.Equal(beds, s.RainSong(x, y, 7, ev));
        Assert.Equal(0, s.RainSong(x, y, 7, ev));
        Assert.Equal(beds, s.WindHarvest(x, y, 5, ev));
        Assert.Equal(0, s.WindHarvest(x, y, 5, ev));
    }

    /// <summary>The middle of an open stretch of ground.</summary>
    static (int X, int Y) Field(GameState s)
    {
        for (int y = 10; y < s.World.Height - 10; y++)
            for (int x = 10; x < s.World.Width - 10; x++)
            {
                bool open = true;
                for (int dy = -2; dy <= 2 && open; dy++)
                    for (int dx = -2; dx <= 2 && open; dx++)
                        open = s.World.GroundAt(x + dx, y + dy) == Ground.Grass && s.World.IsClear(x + dx, y + dy);
                if (open) return (x, y);
            }
        throw new InvalidOperationException("no open ground");
    }

    [Fact]
    public void The_healing_light_gives_back_a_share_and_never_too_much()
    {
        var s = Farm();
        s.Health = 1;
        int got = s.Mend(0.4f);
        Assert.Equal(1 + got, s.Health);
        Assert.InRange(got, s.MaxHealth * 0.35f, s.MaxHealth * 0.45f + 1);
        s.Mend(1);
        Assert.Equal(s.MaxHealth, s.Health);
    }
}
