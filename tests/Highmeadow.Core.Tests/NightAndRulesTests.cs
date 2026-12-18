using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Staying up all night, and the world choices on the "The valley" page.</summary>
public class NightAndRulesTests
{
    [Fact]
    public void The_small_hours_pass_at_the_night_pace_and_the_sky_stays_dark()
    {
        var c = new GameClock { Minutes = GameClock.PassOutTime };
        double t = 0;
        while (!c.NightOver)
        {
            c.Advance(0.5);
            t += 0.5;
        }
        // Four more hours at spring's night pace (8⅓ s a tick).
        Assert.InRange(t, 199, 201);

        // The light keeps going smoothly from 2 am to 6 am, and joins the next morning.
        float at2 = GameClock.ToSolar(26, Season.Spring), at4 = GameClock.ToSolar(28, Season.Spring);
        float at5 = GameClock.ToSolar(29, Season.Spring), at6 = GameClock.ToSolar(30, Season.Spring);
        Assert.InRange(at2, 1.9f, 2.1f);
        Assert.InRange(at4, 3.9f, 4.1f);
        Assert.True(at5 > at4 && at6 > at5);
        Assert.InRange(at6 - GameClock.ToSolar(6, Season.Spring), -0.01f, 0.01f);
    }

    [Fact]
    public void Staying_up_all_night_turns_the_day_over_without_mending()
    {
        var s = GameState.NewGame(1234);
        s.Health = 40;
        s.Energy = 10;
        int day = s.Clock.Day;

        var r = DayCycle.EndDay(s, passedOut: false, stayedUp: true);

        Assert.True(r.StayedUp);
        Assert.False(r.PassedOut);
        Assert.Equal(0, r.GoldLost);
        Assert.Equal(day + 1, s.Clock.Day);
        Assert.Equal(GameClock.DayStart, s.Clock.Minutes);
        Assert.Equal(40, s.Health);
        Assert.Equal(s.MaxEnergy / 2f, s.Energy);

        s.Energy = 90;
        DayCycle.EndDay(s, passedOut: false, stayedUp: true);
        Assert.Equal(90, s.Energy);
    }

    [Fact]
    public void A_save_made_in_the_small_hours_keeps_its_time()
    {
        var s = GameState.NewGame(1234);
        s.Clock.Minutes = 28 * 60;
        Assert.Equal(28 * 60, SaveSystem.FromData(SaveSystem.ToData(s)).Clock.Minutes);
    }

    [Theory]
    [InlineData(10, 2.0 / 3)]
    [InlineData(15, 1.0)]
    [InlineData(30, 2.0)]
    public void The_day_length_sets_the_clock_pace_and_survives_a_save(int minutes, double pace)
    {
        var s = GameState.NewGame(1234, rules: new WorldRules { DayMinutes = minutes });
        Assert.Equal(pace, s.Clock.Pace, 3);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(minutes, back.Rules.DayMinutes);
        Assert.Equal(pace, back.Clock.Pace, 3);

        double t = 0;
        while (!back.Clock.IsNight)
        {
            back.Clock.Advance(0.5);
            t += 0.5;
        }
        Assert.InRange(t, 600 * pace - 1, 600 * pace + 1);
    }

    [Fact]
    public void Old_worlds_without_the_new_choices_play_as_before()
    {
        var r = new WorldRules();
        Assert.Equal(15, r.DayMinutes);
        Assert.Equal(Growth.Normal, r.CropGrowth);
        Assert.Equal(100, r.PricePercent);
        Assert.Equal(Rainfall.Normal, r.Rain);
        Assert.False(r.HandyStart);
        Assert.Equal(1f, r.ShippingPays);
        Assert.Equal(1.0, r.ClockPace);
    }

    [Fact]
    public void Selling_prices_scale_the_shipping_bin()
    {
        var s = GameState.NewGame(1234, rules: new WorldRules { PricePercent = 150 });
        s.Shipped.Add(new ItemStack("radish", 10));
        int price = ItemDb.Get("radish").SellPrice, gold = s.Gold;
        Assert.Equal((int)MathF.Round(10 * price * 1.5f), s.ShippedValue);
        DayCycle.EndDay(s, passedOut: false);
        Assert.Equal(gold + (int)MathF.Round(10 * price * 1.5f), s.Gold);

        var hard = new WorldRules { PricePercent = 50, Difficulty = Difficulty.Hard };
        Assert.Equal(0.4f, hard.ShippingPays, 3);
    }

    [Fact]
    public void Fast_crops_often_grow_two_steps_and_slow_ones_sometimes_none()
    {
        int Grown(Growth g)
        {
            var s = GameState.NewGame(77, rules: new WorldRules { CropGrowth = g });
            var w = s.Outdoors;
            int planted = 0;
            for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H && planted < 40; y++)
                for (int x = w.Farm.X; x < w.Farm.X + w.Farm.W && planted < 40; x++)
                    if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y))
                    {
                        w.SetGround(x, y, Ground.Tilled);
                        w.Crops[w.Idx(x, y)] = new Crop("pumpkin");
                        w.Watered[w.Idx(x, y)] = true;
                        planted++;
                    }
            DayCycle.EndDay(s, passedOut: false);
            return w.Crops.Where(c => c != null).Sum(c => c!.Stage * 10 + c.DaysInStage);
        }
        int slow = Grown(Growth.Slow), normal = Grown(Growth.Normal), fast = Grown(Growth.Fast);
        Assert.True(slow < normal, $"slow {slow} vs normal {normal}");
        Assert.True(fast > normal, $"fast {fast} vs normal {normal}");
    }

    [Fact]
    public void Wet_worlds_rain_more_than_dry_ones()
    {
        int Rainy(double wet)
        {
            var rng = new Random(9);
            return Enumerable.Range(0, 1000).Count(i => DayCycle.RollWeather(Season.Spring, rng, 2 + i % 20, wet) == Weather.Rain);
        }
        Assert.True(Rainy(0.45) < Rainy(1));
        Assert.True(Rainy(1.7) > Rainy(1));
    }

    [Fact]
    public void A_handy_start_brings_a_copper_hoe_wood_and_stone_but_the_plain_can()
    {
        var s = GameState.NewGame(1234, rules: new WorldRules { HandyStart = true });
        Assert.Equal(1, s.Inventory.Count("copper_hoe"));
        Assert.Equal(0, s.Inventory.Count("copper_can"));
        Assert.Equal(1, s.Inventory.Count("watering_can")); // the can waters one patch at a time until it's upgraded
        Assert.Equal(0, s.Inventory.Count("hoe"));
        Assert.Equal(30, s.Inventory.Count("wood"));
        Assert.Equal(30, s.Inventory.Count("stone"));

        var plain = GameState.NewGame(1234);
        Assert.Equal(1, plain.Inventory.Count("hoe"));
        Assert.Equal(0, plain.Inventory.Count("copper_hoe"));
    }
}
