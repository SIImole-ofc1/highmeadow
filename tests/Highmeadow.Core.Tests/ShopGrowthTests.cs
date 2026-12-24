using System.Text.Json;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The villagers getting on in the world: their ranks, what those bring, and that nobody can make gold out of nothing with it.</summary>
public class ShopGrowthTests
{
    static GameState New(int seed = 42, int rank = 1)
    {
        var s = GameState.NewGame(seed);
        foreach (var v in s.Everybody) v.Standing.Rank = rank;
        return s;
    }

    static Villager Who(GameState s, string key) => s.Somebody(key)!;

    static readonly string[] Trades = { "tobiah", "marigold", "hanne", "brannock", "dorran", "aldous", "ysolde", "bruno", "witch" };

    static readonly Season[] Seasons = Enum.GetValues<Season>();

    [Fact]
    public void In_a_new_world_every_shop_has_only_a_few_things()
    {
        var s = GameState.NewGame(42);
        Assert.Equal((0, 0), (s.Level, s.ShopLevel));
        foreach (var key in Trades)
        {
            Assert.True(ShopGrowth.Has(Who(s, key)), key);
            Assert.Equal(1, ShopGrowth.Rank(Who(s, key)));
        }
        foreach (var season in Seasons)
            foreach (var v in s.Villagers.Where(v => v.KeepsShop))
                for (int day = 1; day < 9; day++)
                    Assert.InRange(VillagerDb.Stock(v, season, day).Count, 2, 5);
        Assert.InRange(s.ShopStock().Count, 3, 5);
        Assert.Contains(s.ShopStock(), d => d.Kind == ItemKind.Seed);
        // And at the second rank a good deal more: everything that was there before, too.
        foreach (var v in s.Villagers.Where(v => v.KeepsShop))
            foreach (var season in Seasons)
            {
                v.Standing.Rank = 1;
                var little = VillagerDb.Stock(v, season, 3);
                v.Standing.Rank = 2;
                var more = VillagerDb.Stock(v, season, 3);
                Assert.True(more.Count >= little.Count + 4, $"{v.Name}, {season}: {little.Count}, then {more.Count}");
                Assert.All(little, d => Assert.Contains(d, more));
            }
        int few = s.ShopStock().Count;
        Who(s, "bruno").Standing.Rank = 2;
        Assert.True(s.ShopStock().Count >= few + 5);
    }

    /// <summary>The farmer comes up to this level, and the days go by until the shops have caught up. Returns who grew, day by day.</summary>
    static List<List<Villager>> Grow(GameState s, int level, List<Villager>? away = null)
    {
        var days = new List<List<Villager>>();
        s.Level = Math.Max(s.Level, level);
        while (s.ShopLevel < level)
        {
            days.Add(ShopGrowth.LevelUp(s, level, out var far));
            away?.AddRange(far);
            Assert.True(days.Count < 400);
            if (s.ShopLevel < level) s.Clock.NextDay();
        }
        return days;
    }

    [Fact]
    public void Nobody_without_a_trade_ever_gets_on_in_one()
    {
        for (int seed = 1; seed <= 12; seed++)
        {
            var s = GameState.NewGame(seed);
            s.Clock.Minutes = 10 * 60;
            for (int level = 1; level <= 40; level++)
            {
                s.Level = level;
                foreach (var v in ShopGrowth.LevelUp(s, level, out var far).Concat(far))
                {
                    Assert.False(v.Folk is "ilse" or "vesna", $"{v.Name} at level {level}");
                    Assert.True(ShopGrowth.SignOf(v).Length > 6 && ShopGrowth.SignOf(v) == ShopGrowth.SignOf(v).Trim(), $"\"{ShopGrowth.SignOf(v)}\"");
                }
                s.Clock.NextDay();
            }
            // Somebody whose world has already hung a board out for them is what they always were.
            Who(s, "vesna").Standing.Rank = 3;
            Assert.Equal(("Fiddler", "Lamplighter"), (Who(s, "vesna").Title, Who(s, "ilse").Title));
        }
    }

    [Theory]
    [InlineData(42)]
    [InlineData(7)]
    [InlineData(20261223)]
    public void Shops_grow_now_and_again_one_at_a_time_and_nobody_knows_the_order(int seed)
    {
        var s = GameState.NewGame(seed);
        s.Clock.Minutes = 10 * 60;
        var order = new List<(string Who, int Level)>();
        for (int level = 1; level <= 100; level++)
        {
            var before = s.Everybody.Where(ShopGrowth.Has).ToDictionary(v => v.Id + v.BondKey, ShopGrowth.Rank);
            var says = ShopGrowth.Turns.ToDictionary(k => k, k => ShopGrowth.LevelFor(s, Who(s, k)));
            s.Level = level;
            var grown = ShopGrowth.LevelUp(s, level, out var far);
            Assert.Equal(level, s.ShopLevel);
            // One of the shops at home at most, by one rank, just when it was told; and hardly anybody else that day.
            var here = grown.Where(ShopGrowth.TakesTurns).ToList();
            Assert.InRange(here.Count, 0, 1);
            Assert.InRange(grown.Count, 0, 1);
            foreach (var k in ShopGrowth.Turns) Assert.Equal(here.Any(v => v.Folk == k), says[k] == level);
            foreach (var v in s.Everybody.Where(ShopGrowth.Has))
                Assert.Equal(before[v.Id + v.BondKey] + (grown.Contains(v) || far.Contains(v) ? 1 : 0), ShopGrowth.Rank(v));
            Assert.All(far.GroupBy(v => v.Village), g => Assert.Single(g));
            if (here.Count == 1) order.Add((here[0].Folk!, level));
            // Nobody is left far behind, and those who get on in their own time don't run ahead.
            var ranks = ShopGrowth.Turns.Select(k => ShopGrowth.Rank(Who(s, k))).ToList();
            Assert.InRange(ranks.Max() - ranks.Min(), 0, 2);
            foreach (var v in s.Everybody.Where(v => ShopGrowth.Has(v) && !ShopGrowth.TakesTurns(v))) Assert.True(ShopGrowth.Rank(v) < ranks.Average() + 1);
            for (int d = 1; d < ShopGrowth.RestDays; d++) s.Clock.NextDay();
            DayCycle.EndDay(s, false);
            s.Clock.Minutes = 10 * 60;
        }
        Assert.Equal(("bruno", 2), order[0]);
        Assert.Equal(ShopGrowth.Turns.Count * (ShopGrowth.MaxRank - 1), order.Count);
        // On some levels none, and now and then on two in a row.
        var steps = order.Zip(order.Skip(1), (a, b) => b.Level - a.Level).ToList();
        Assert.Contains(1, steps);
        Assert.Contains(steps, d => d >= 4);
        // And they don't simply take turns.
        Assert.NotEqual(ShopGrowth.Turns, order.Take(7).Select(o => o.Who));
        Assert.All(ShopGrowth.Turns, k => Assert.Equal((ShopGrowth.MaxRank, null, 1f), (ShopGrowth.Rank(Who(s, k)), ShopGrowth.When(s, Who(s, k)), ShopGrowth.ToNext(s, Who(s, k)))));
        // The same level never counts twice.
        Assert.Empty(ShopGrowth.LevelUp(s, 100, out _));
    }

    [Fact]
    public void Another_world_has_another_order()
    {
        string Order(int seed)
        {
            var s = GameState.NewGame(seed);
            return string.Join(" ", Grow(s, 20).SelectMany(d => d).Where(ShopGrowth.TakesTurns).Select(v => v.Folk));
        }
        var all = Enumerable.Range(1, 8).Select(Order).ToList();
        Assert.True(all.Distinct().Count() >= 6, string.Join("\n", all));
        Assert.All(all, o => Assert.StartsWith("bruno", o));
        Assert.Equal(all[0], Order(1));
    }

    [Fact]
    public void Many_levels_at_once_bring_the_shops_on_a_few_days_apart()
    {
        var s = GameState.NewGame(42);
        s.Clock.Minutes = 10 * 60;
        var away = new List<Villager>();
        var days = Grow(s, 100, away);
        Assert.All(days, d => Assert.InRange(d.Count(ShopGrowth.TakesTurns), 0, 1));
        Assert.All(days, d => Assert.InRange(d.Count, 0, 2));
        Assert.Equal(28, days.Sum(d => d.Count(ShopGrowth.TakesTurns)));
        var when = Enumerable.Range(0, days.Count).Where(i => days[i].Any(ShopGrowth.TakesTurns)).ToList();
        Assert.All(when.Zip(when.Skip(1)), p => Assert.True(p.Second - p.First >= ShopGrowth.RestDays));
        Assert.All(ShopGrowth.Turns, k => Assert.Equal(ShopGrowth.MaxRank, ShopGrowth.Rank(Who(s, k))));
    }

    /// <summary>In a world that was played, with a level a day, every shop was nearly at the top before the first summer was over.</summary>
    [Theory]
    [InlineData(42)]
    [InlineData(7)]
    [InlineData(20261223)]
    public void A_village_takes_its_time_however_fast_the_farmer_gets_on(int seed)
    {
        var s = GameState.NewGame(seed);
        s.Clock.Minutes = 10 * 60;
        double Here() => ShopGrowth.Turns.Average(k => ShopGrowth.Rank(Who(s, k)));
        for (int day = 1; day <= 112; day++)
        {
            s.Level = day;
            ShopGrowth.LevelUp(s, s.Level, out _);
            if (day == 28) Assert.InRange(Here(), 1.4, 2);
            if (day == 47) Assert.InRange(Here(), 1.8, 2.5);
            s.Clock.NextDay();
        }
        Assert.InRange(Here(), 3, 4.6);
    }

    [Fact]
    public void Everybody_else_gets_to_the_top_too_in_the_end()
    {
        var s = GameState.NewGame(42);
        s.Clock.Minutes = 10 * 60;
        for (int level = 1; level <= 160; level++)
        {
            Grow(s, level);
            s.Clock.NextDay();
        }
        Assert.All(s.Everybody.Where(ShopGrowth.Has), v => Assert.True(ShopGrowth.Rank(v) == ShopGrowth.MaxRank, $"{v.Name} of {v.Village}: {ShopGrowth.Rank(v)}"));
    }

    [Fact]
    public void Nothing_else_makes_a_shop_grow()
    {
        var s = GameState.NewGame(42);
        s.Gold = 1000000;
        var ev = new List<GameEvent>();
        for (int day = 0; day < 60; day++)
        {
            s.Inventory.Clear();
            s.BuyFrom(Who(s, "hanne"), "bread", 20, ev);
            s.Inventory.Add("pumpkin", 50);
            s.SellTo(Who(s, "tobiah"), "pumpkin", 50, ev);
            s.Shipped.Add(new ItemStack("pumpkin", 50));
            DayCycle.EndDay(s, false);
        }
        Assert.All(Trades, k => Assert.Equal(1, ShopGrowth.Rank(Who(s, k))));
    }

    [Fact]
    public void It_opens_again_the_same_day_or_the_next_when_its_late()
    {
        var s = GameState.NewGame(42);
        s.Clock.Minutes = 10 * 60;
        int today = s.Clock.TotalDays;
        var bruno = Assert.Single(ShopGrowth.LevelUp(s, 2, out _));
        Assert.Equal("bruno", bruno.Folk);
        Assert.True(ShopGrowth.OpensAgain(bruno, today));
        Assert.True(ShopGrowth.IsNew(bruno, "sprinkler", today));
        // Whoever is next waits for the day after, however many levels there are.
        Assert.DoesNotContain(ShopGrowth.LevelUp(s, 9, out _), ShopGrowth.TakesTurns);
        Assert.True(s.ShopLevel < 9);
        s.Level = 9;
        var waiting = ShopGrowth.Turns.Select(k => Who(s, k)).Single(v => ShopGrowth.LevelFor(s, v) == s.ShopLevel + 1);
        Assert.Equal($"Grows in {ShopGrowth.RestDays} days, or a little later", ShopGrowth.When(s, waiting));
        for (int d = 1; d < ShopGrowth.RestDays; d++)
        {
            DayCycle.EndDay(s, false);
            s.Clock.Minutes = 10 * 60;
            Assert.DoesNotContain(ShopGrowth.LevelUp(s, 9, out _), ShopGrowth.TakesTurns);
        }
        Assert.Equal("Grows any day now", ShopGrowth.When(s, waiting));
        DayCycle.EndDay(s, false);
        s.Clock.Minutes = 20 * 60;
        today = s.Clock.TotalDays;
        var second = Assert.Single(ShopGrowth.LevelUp(s, 9, out _), ShopGrowth.TakesTurns);
        Assert.Equal((waiting, 2), (second, ShopGrowth.Rank(second)));
        Assert.False(ShopGrowth.OpensAgain(second, today));
        DayCycle.EndDay(s, false);
        Assert.True(ShopGrowth.OpensAgain(second, s.Clock.TotalDays));
        Assert.False(ShopGrowth.OpensAgain(bruno, s.Clock.TotalDays));
    }

    [Fact]
    public void The_bar_fills_with_the_farmers_levels()
    {
        var s = GameState.NewGame(42);
        var hanne = Who(s, "hanne");
        int at = ShopGrowth.LevelFor(s, hanne)!.Value;
        Assert.InRange(at, 3, 40);
        Assert.Equal($"Grows at your level {at}", ShopGrowth.When(s, hanne));
        Assert.Equal((null, "Gets on in good time"), (ShopGrowth.LevelFor(s, Who(s, "aldous")), ShopGrowth.When(s, Who(s, "aldous"))));
        float full = ShopGrowth.ToNext(s, hanne);
        Assert.Equal(0, full);
        var ev = new List<GameEvent>();
        while (s.Level < at - 1)
        {
            s.GainXp(20, 0, 0, ev);
            Grow(s, s.Level);
            float now = ShopGrowth.ToNext(s, hanne);
            Assert.True(now >= full && now < 1, $"{full} to {now} at level {s.Level}");
            full = now;
        }
        Assert.True(full > 0.8f);
    }

    static GameState SaveAndLoad(GameState s, Action<SaveData>? change = null)
    {
        var data = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options), SaveSystem.Options)!;
        change?.Invoke(data);
        return SaveSystem.FromData(data);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(20)]
    [InlineData(83)]
    public void In_an_older_world_nobody_loses_anything_and_the_level_counts(int level)
    {
        var s = GameState.NewGame(42);
        s.Level = level;
        Who(s, "hanne").Standing.Rank = 4;      // (she'd come further already, by the old rules)
        var back = SaveAndLoad(s, d => (d.ShopLevel, d.ShopGoal) = (null, 0));
        Assert.Equal(4, ShopGrowth.Rank(Who(back, "hanne")));
        Assert.All(back.Everybody.Where(ShopGrowth.Has), v => Assert.InRange(ShopGrowth.Rank(v), 2, 4));
        // Only once: from here on it goes by the levels.
        var ranks = Trades.Select(k => ShopGrowth.Rank(Who(back, k))).ToList();
        Assert.Equal(ranks, Trades.Select(k => ShopGrowth.Rank(Who(SaveAndLoad(back), k))));
        // What the farmer's level is worth comes by and by, never two on a day.
        var days = Grow(back, level);
        Assert.All(days, d => Assert.InRange(d.Count(ShopGrowth.TakesTurns), 0, 1));
        if (level >= 83) Assert.All(ShopGrowth.Turns, k => Assert.Equal(ShopGrowth.MaxRank, ShopGrowth.Rank(Who(back, k))));
        if (level < 5) Assert.Empty(days.SelectMany(d => d));
    }

    [Fact]
    public void A_world_where_everybody_is_royal_stays_as_it_is()
    {
        var s = New(rank: 5);
        (s.Level, s.ShopLevel) = (83, 83);
        var back = SaveAndLoad(s);
        Assert.All(back.Everybody.Where(ShopGrowth.Has), v => Assert.Equal(5, ShopGrowth.Rank(v)));
        Assert.Empty(ShopGrowth.LevelUp(back, 90, out var far));
        Assert.Empty(far);
    }

    [Fact]
    public void Ranks_are_kept_with_the_world_brunos_and_the_witchs_too()
    {
        var s = GameState.NewGame(42);
        Grow(s, 30);
        s.ShopGoal = 33;
        var back = SaveAndLoad(s);
        Assert.Equal((30, 33), (back.ShopLevel, back.ShopGoal));
        foreach (var key in Trades)
        {
            Assert.Equal((ShopGrowth.Rank(Who(s, key)), Who(s, key).Standing.GrewOn), (ShopGrowth.Rank(Who(back, key)), Who(back, key).Standing.GrewOn));
            Assert.Equal(ShopGrowth.LevelFor(s, Who(s, key)), ShopGrowth.LevelFor(back, Who(back, key)));
        }
        Assert.True(ShopGrowth.Rank(Who(back, "bruno")) >= 2);
    }

    [Fact]
    public void Every_rank_brings_something_and_its_better_dearer_and_rarer()
    {
        foreach (var o in ShopGrowth.AllOffers)
        {
            Assert.True(ItemDb.Exists(o.Id), o.Id);
            Assert.InRange(o.Rank, 2, ShopGrowth.MaxRank);
        }
        foreach (var id in ShopGrowth.OwnWares) Assert.True(ItemDb.Exists(id), id);
        var s = New(rank: 5);
        foreach (var key in new[] { "hanne", "dorran", "brannock", "marigold" })
        {
            var v = Who(s, key);
            int dearest = 0;
            var rarest = Rarity.Common;
            for (int rank = 2; rank <= ShopGrowth.MaxRank; rank++)
            {
                var brings = ShopGrowth.OffersOf(v).Where(o => o.Rank == rank).ToList();
                Assert.NotEmpty(brings);
                int top = brings.Max(o => VillagerDb.PriceAt(v, ItemDb.Get(o.Id)));
                var rare = brings.Max(o => ShopGrowth.RarityOf(ItemDb.Get(o.Id)));
                Assert.True(top > dearest, $"{key}'s best at rank {rank} costs {top}, no more than {dearest} before it");
                Assert.True(rare >= rarest, $"{key}'s best at rank {rank} is {rare}, after {rarest}");
                (dearest, rarest) = (top, rare);
            }
            Assert.Equal(Rarity.Legendary, rarest);
        }
        // Nobody sells what they haven't come to yet, and everything they have come to.
        for (int rank = 1; rank <= ShopGrowth.MaxRank; rank++)
        {
            foreach (var v in s.Villagers.Where(v => v.KeepsShop)) v.Standing.Rank = rank;
            foreach (var v in s.Villagers.Where(v => v.KeepsShop))
            {
                var stock = VillagerDb.Stock(v, Season.Summer, 5).Select(d => d.Id).ToHashSet();
                foreach (var o in ShopGrowth.OffersOf(v)) Assert.Equal(o.Rank <= rank, stock.Contains(o.Id));
            }
        }
    }

    [Fact]
    public void Nothing_can_be_bought_and_sold_again_for_more()
    {
        var s = New(rank: 5);
        s.Inventory.Clear();
        for (int day = 1; day <= 28; day++)
            foreach (var season in Enum.GetValues<Season>())
            {
                (s.Clock.Season, s.Clock.Day) = (season, day);
                foreach (var v in s.Villagers.Where(v => v.KeepsShop).DistinctBy(v => (v.Role, v.Folk)))
                    foreach (var def in VillagerDb.Stock(v, season, s.Clock.TotalDays))
                    {
                        if (s.LeftAt(v, def) == 0) continue;
                        int cost = s.Cost(VillagerDb.PriceAt(v, def), v);
                        foreach (var to in s.Villagers.Where(o => o.KeepsShop || o.KeepsStand).DistinctBy(o => (o.Role, o.Folk)))
                            Assert.True(s.OfferFor(to, def) < cost, $"{def.Name}: {cost}g at {v.Name}'s, and {to.Name} gives {s.OfferFor(to, def)}g for it");
                    }
            }
    }

    [Fact]
    public void Fine_things_run_out_for_the_day()
    {
        var s = New(rank: 5);
        s.Gold = 1000000;
        var hanne = Who(s, "hanne");
        var ev = new List<GameEvent>();
        var crown = ItemDb.Get("crown_cake");
        Assert.Equal(1, s.LeftAt(hanne, crown));
        Assert.True(s.BuyFrom(hanne, "crown_cake", 3, ev));
        Assert.Equal(1, s.Inventory.Count("crown_cake"));
        Assert.Equal(0, s.LeftAt(hanne, crown));
        Assert.False(s.BuyFrom(hanne, "crown_cake", 1, ev));
        s.Clock.Day++;
        Assert.Equal(1, s.LeftAt(hanne, crown));
    }

    [Fact]
    public void The_day_a_shop_opens_again_everything_costs_less()
    {
        var s = New(rank: 3);
        var dorran = Who(s, "dorran");
        int usual = s.Cost(1000, dorran);
        dorran.Standing.GrewOn = s.Clock.TotalDays;
        Assert.InRange(s.Cost(1000, dorran), usual * 0.89, usual * 0.91);
        Assert.True(ShopGrowth.IsNew(dorran, "gold_sword", s.Clock.TotalDays));
        Assert.False(ShopGrowth.IsNew(dorran, "iron_sword", s.Clock.TotalDays));
        s.Clock.Day++;
        Assert.Equal(usual, s.Cost(1000, dorran));
        s.Clock.Day += 4;
        Assert.False(ShopGrowth.IsNew(dorran, "gold_sword", s.Clock.TotalDays));
    }

    [Fact]
    public void Tobiah_pays_more_for_what_the_city_wants_and_marigold_has_none_of_it()
    {
        var s = New(rank: 1);
        var tobiah = Who(s, "tobiah");
        var marigold = Who(s, "marigold");
        Assert.Empty(ShopGrowth.Wanted(tobiah, Season.Summer, 40));
        (tobiah.Standing.Rank, marigold.Standing.Rank) = (3, 2);
        s.Clock.Season = Season.Summer;
        int met = 0;
        for (s.Clock.Day = 1; s.Clock.Day <= 28; s.Clock.Day++)
        {
            var wanted = Assert.Single(ShopGrowth.Wanted(tobiah, s.Clock.Season, s.Clock.TotalDays));
            var def = ItemDb.Get(wanted);
            Assert.True(def.SellPrice > 0);
            Assert.True(s.IsWanted(tobiah, def));
            Assert.True(s.OfferFor(tobiah, def) > def.SellPrice * 1.3f - 1);
            if (VillagerDb.Stock(marigold, s.Clock.Season, s.Clock.TotalDays).All(d => d.Id != wanted)) continue;
            met++;
            Assert.Equal(0, s.LeftAt(marigold, def));
            var ev = new List<GameEvent>();
            s.Gold = 1000;
            Assert.False(s.BuyFrom(marigold, wanted, 1, ev));
            Assert.Contains(ev, e => e.Text?.Contains("city") == true);
        }
        Assert.True(met > 5);
    }

    [Fact]
    public void Shops_pay_more_and_land_gets_cheaper()
    {
        var s = New(rank: 1);
        var dorran = Who(s, "dorran");
        var bar = ItemDb.Get("gold_bar");
        int first = s.OfferFor(dorran, bar);
        dorran.Standing.Rank = 5;
        Assert.True(s.OfferFor(dorran, bar) > first);
        var plot = new TileRect(120, 8, 10, 10);
        int land = s.LandPrice(plot);
        Who(s, "aldous").Standing.Rank = 5;
        Assert.InRange(s.LandPrice(plot), land * 0.83, land * 0.85);
        foreach (var key in Trades)
        {
            var v = Who(s, key);
            v.Standing.Rank = 1;
            Assert.Null(ShopGrowth.Does(v));
            for (int r = 1; r <= ShopGrowth.MaxRank; r++)
            {
                v.Standing.Rank = r;
                Assert.False(string.IsNullOrWhiteSpace(v.Title));
                Assert.False(string.IsNullOrWhiteSpace(ShopGrowth.SignOf(v)));
                if (r > 1) Assert.False(string.IsNullOrWhiteSpace(ShopGrowth.Does(v)));
                if (r < ShopGrowth.MaxRank) Assert.True(ShopGrowth.Coming(v).Any() || ShopGrowth.Promise(v).Length > 0);
                Assert.False(string.IsNullOrWhiteSpace(ShopGrowth.News(v)));
                Assert.False(string.IsNullOrWhiteSpace(ShopGrowth.Proud(v)));
            }
        }
    }

    [Fact]
    public void Brunos_rare_seeds_come_with_his_ranks_and_grow()
    {
        var s = New(rank: 1);
        var bruno = Who(s, "bruno");
        s.Clock.Season = CropDb.Get("starmelon").GrowsIn(Season.Summer) ? Season.Summer : Season.Fall;
        Assert.DoesNotContain(s.ShopStock(), d => d.CropId != null && CropDb.Get(d.CropId).Rank > 0);
        bruno.Standing.Rank = 3;
        Assert.Contains(s.ShopStock(), d => d.Id == "starmelon_seeds");
        Assert.DoesNotContain(s.ShopStock(), d => d.Id == "emberfruit_seeds");
        bruno.Standing.Rank = 5;
        Assert.Contains(Enum.GetValues<Season>(), season =>
        {
            s.Clock.Season = season;
            return s.ShopStock().Any(d => d.Id == "emberfruit_seeds");
        });
        // They pay for themselves, or nobody would sow them.
        foreach (var c in CropDb.All.Where(c => c.Rank > 0))
            Assert.True(ItemDb.Get(c.Id).SellPrice * c.Yield > ItemDb.Get(c.SeedId).BuyPrice, c.Id);
    }

    [Fact]
    public void A_treat_works_like_a_potion_even_on_a_full_stomach()
    {
        var s = New();
        foreach (var t in ShopGrowth.Treats)
        {
            Assert.True(ItemDb.Exists(t.Id), t.Id);
            Assert.Contains(t.Effect.TrimEnd((char)46), ItemDb.Get(t.Id).Description, StringComparison.OrdinalIgnoreCase);
        }
        s.Inventory.Clear();
        s.Inventory.Add("hunters_platter", 1);
        s.Inventory.Selected = Array.FindIndex(s.Inventory.Slots, st => st?.Id == "hunters_platter");
        float before = s.Bonus(Boost.MeleeDamage);
        var ev = new List<GameEvent>();
        s.UseSelected(0, 0, ev);
        Assert.Contains(ev, e => e.Kind == Fx.Eat);
        Assert.Equal(before + 2, s.Bonus(Boost.MeleeDamage));
        Assert.Equal(0, s.Inventory.Count("hunters_platter"));
    }

    [Fact]
    public void A_shop_is_furnished_again_when_its_keeper_has_come_up()
    {
        var s = New(rank: 1);
        var b = s.Outdoors.BuildingById(Who(s, "hanne").HomeId)!;
        var room = s.InteriorOf(b);
        Assert.Equal(1, room.ShopRank);
        Assert.Same(room, s.InteriorOf(b));
        Who(s, "hanne").Standing.Rank = 4;
        var after = s.InteriorOf(b);
        Assert.NotSame(room, after);
        Assert.Equal(4, after.ShopRank);
        int cases = 0;
        for (int y = 0; y < after.Height; y++)
            for (int x = 0; x < after.Width; x++)
                if (after.ObjectAt(x, y).Item == ShopRooms.Showcase) cases++;
        Assert.Equal(2, cases);
    }

    [Fact]
    public void The_telescope_tells_the_weather_and_the_music_box_plays()
    {
        var s = New();
        var w = s.World;
        var at = Enumerable.Range(0, w.Width * w.Height).Select(i => (X: i % w.Width, Y: i / w.Width)).First(p => p.X > 60 && w.InBounds(p.X, p.Y) && w.ObjectAt(p.X, p.Y).IsEmpty && w.GroundAt(p.X, p.Y) == Ground.Grass && !w.IsSolid(p.X, p.Y));
        foreach (var (id, says) in new[] { (ShopGrowth.Telescope, true), (ShopGrowth.MusicBox, false) })
        {
            w.ObjectAt(at.X, at.Y) = WorldObject.Placed(id);
            var ev = new List<GameEvent>();
            Assert.True(s.CanInteract(at.X, at.Y));
            Assert.Equal(InteractResult.Handled, s.Interact(at.X, at.Y, ev));
            var e = Assert.Single(ev, e => e.Kind == Fx.Keepsake && e.ItemId == id);
            Assert.Equal(says, e.Text?.Contains("tomorrow", StringComparison.OrdinalIgnoreCase) == true);
        }
    }
}
