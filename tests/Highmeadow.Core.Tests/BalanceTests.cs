using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>That everything there is to do is worth doing: cooking against selling raw, one crop against another, levels, bosses, and what late gold is for.</summary>
public class BalanceTests
{
    /// <summary>What would be had for the parts of something; of "any meat" the cheapest there is, or as much as one's worth on the whole.</summary>
    static float Worth(Need n, bool cheapest)
    {
        if (!n.IsTag) return n.Count * ItemDb.Get(n.Item).SellPrice;
        var all = ItemDb.All.Where(d => n.Matches(d) && d.SellPrice > 0).Select(d => (float)d.SellPrice).DefaultIfEmpty(0);
        return n.Count * (cheapest ? all.Min() : all.Average());
    }

    [Fact]
    public void Everything_cooked_is_worth_more_than_what_went_into_it_and_nothing_absurdly_more()
    {
        var wrong = new List<string>();
        // (Not the witch's brews: those are for drinking.)
        foreach (var r in RecipeDb.All.Where(r => r.Def.Kind == ItemKind.Food && r.Def.SellPrice > 0 && r.Station != Station.Cauldron))
        {
            float parts = r.Needs.Sum(n => Worth(n, true)), most = r.Needs.Sum(n => Worth(n, false)), whole = r.Def.SellPrice * r.Count;
            if (whole < parts * 1.1f || whole > Math.Max(most * 3f, most + 45)) wrong.Add($"{r.Output}: {parts} -> {whole}");
        }
        Assert.True(wrong.Count == 0, string.Join("; ", wrong));
    }

    /// <summary>What a patch brings in a season, seeds paid, sown again as often as there's time.</summary>
    static int InASeason(CropDef c)
    {
        int gold = 0, t = 0;
        while (t + c.DaysToMature <= 27)
        {
            t += c.DaysToMature;
            gold += c.SellPrice * c.Yield - c.SeedPrice;
            if (!c.Regrows) continue;
            for (; t + c.RegrowDays <= 27; t += c.RegrowDays) gold += c.SellPrice * c.Yield;
            break;
        }
        return gold;
    }

    [Fact]
    public void No_everyday_crop_leaves_the_others_standing()
    {
        var plain = CropDb.All.Where(c => c.Rank <= 1).ToList();
        Assert.All(plain, c => Assert.True(InASeason(c) > 60, $"{c.Id}: {InASeason(c)}"));
        var sorted = plain.Select(InASeason).OrderBy(g => g).ToList();
        Assert.True(sorted[^1] <= sorted[sorted.Count / 2] * 2.6f, $"best {sorted[^1]}, middle {sorted[sorted.Count / 2]}");
    }

    static (GameState S, Villager Tobiah, ItemDef Radish) Market()
    {
        var s = GameState.NewGame(42);
        var t = s.Somebody("tobiah")!;
        // Something he isn't asking for today.
        var def = CropDb.All.Select(c => ItemDb.Get(c.Id)).First(d => d.SellPrice is > 20 and < 60 && !s.IsWanted(t, d) && s.FullOfferFor(t, d) > 0);
        s.Inventory.Add(def.Id, 500);
        return (s, t, def);
    }

    [Fact]
    public void The_first_of_a_thing_fetch_the_full_price_then_each_less_and_in_the_morning_its_all_as_before()
    {
        var (s, t, def) = Market();
        var ev = new List<GameEvent>();
        int full = s.FullOfferFor(t, def);
        Assert.Equal(full, s.OfferFor(t, def));
        Assert.Equal(full * 5, s.OfferFor(t, def, 5));
        int last = full;
        bool fell = false;
        for (int i = 0; i < 12; i++)
        {
            int before = s.Gold, offer = s.OfferFor(t, def, 20);
            Assert.True(s.SellTo(t, def.Id, 20, ev));
            Assert.Equal(offer, s.Gold - before);
            int now = s.OfferFor(t, def);
            Assert.True(now <= last);
            Assert.True(now >= (int)(full * GameState.PaysAtLeast), $"{now} of {full}");
            fell |= now < last;
            last = now;
        }
        Assert.True(fell);
        Assert.Equal((int)MathF.Round(full * GameState.PaysAtLeast), last);
        // Something else still fetches what it's worth.
        var other = ItemDb.Get("egg");
        Assert.Equal(s.FullOfferFor(t, other), s.OfferFor(t, other));
        DayCycle.EndDay(s, false);
        if (!s.IsWanted(t, def)) Assert.Equal(s.FullOfferFor(t, def), s.OfferFor(t, def));
    }

    [Fact]
    public void Selling_one_by_one_or_all_at_once_comes_to_the_same()
    {
        var (a, ta, def) = Market();
        var (b, tb, _) = Market();
        var ev = new List<GameEvent>();
        int ga = a.Gold, gb = b.Gold;
        a.SellTo(ta, def.Id, 90, ev);
        for (int i = 0; i < 90; i++) b.SellTo(tb, def.Id, 1, ev);
        Assert.Equal(a.Gold - ga, b.Gold - gb);
    }

    [Fact]
    public void The_crate_goes_the_same_way_as_what_Tobiah_buys()
    {
        var (s, t, def) = Market();
        var ev = new List<GameEvent>();
        s.Shipped.Add(new ItemStack(def.Id, 10));
        int fresh = s.CrateSales().Sum(l => l.Total);
        s.SellTo(t, def.Id, 200, ev);
        Assert.True(s.CrateSales().Sum(l => l.Total) < fresh);
    }

    [Fact]
    public void A_days_trade_makes_friends_once_and_not_with_every_stone()
    {
        var (s, t, def) = Market();
        var ev = new List<GameEvent>();
        int before = t.Friendship;
        for (int i = 0; i < 40; i++) s.SellTo(t, def.Id, 1, ev);
        Assert.InRange(t.Friendship - before, 1, 3);
    }

    [Fact]
    public void Levels_come_quickly_at_first_and_last_through_the_first_year()
    {
        int To(int level) => Enumerable.Range(0, level).Sum(Skills.XpToNext);
        for (int l = 0; l < 200; l++) Assert.True(Skills.XpToNext(l + 1) > Skills.XpToNext(l));
        Assert.InRange(To(10), 1000, 1600);     // a few days
        Assert.InRange(To(25), 7000, 11000);    // about the first month
        Assert.InRange(To(50), 42000, 50000);   // well into the second year
        // What a farm that sells well gets from its levels is a present, not its living.
        Assert.InRange(Enumerable.Range(1, 20).Sum(l => Achievements.GiftFor(l).Gold), 2000, 4000);
    }

    [Fact]
    public void Bosses_are_a_fight_at_every_level_and_nobody_needs_a_hundred_blows_for_a_slime()
    {
        // (The level, and the sword somebody has by then, with what they've learned.)
        foreach (var (level, year, blow) in new[] { (3, 1, 4), (10, 1, 6), (20, 1, 9), (30, 1, 13), (45, 1, 18), (60, 2, 24), (85, 3, 28) })
        {
            float slime = Monsters.MaxHp(MonsterKind.Slime, year) * Monsters.HealthGrowth(MonsterKind.Slime, level) / blow;
            Assert.InRange(slime, 0, 3);
            float brute = Monsters.MaxHp(MonsterKind.Skeleton, year) * Monsters.HealthGrowth(level) * Monsters.Toughness(SkeletonType.Brute) / blow;
            Assert.InRange(brute, 1, 12);
            foreach (var boss in Monsters.VaultBosses.Append(MonsterKind.King).Concat(Summons.All.Select(d => d.Boss)))
                Assert.InRange(Monsters.MaxHp(boss, year) * Monsters.HealthGrowth(boss, level) / blow, 14, 70);
        }
    }

    // ───────────────────────── The village's works ─────────────────────────

    [Fact]
    public void Gold_goes_towards_a_work_and_no_more_than_is_missing()
    {
        var s = GameState.NewGame(42);
        Assert.True(VillageWorks.Open(s));
        s.Gold = 5_000;
        Assert.Equal(1_000, VillageWorks.Give(s, VillageWorks.Lamps, 1_000));
        Assert.Equal(4_000, VillageWorks.Give(s, VillageWorks.Lamps, int.MaxValue));   // all they have
        Assert.Equal((0, 5_000, 1_000), (s.Gold, VillageWorks.Given(s, VillageWorks.Lamps), VillageWorks.Missing(s, VillageWorks.Lamps)));
        Assert.Equal(0, VillageWorks.Give(s, VillageWorks.Lamps, 100));
        s.Gold = 9_000;
        Assert.Equal(1_000, VillageWorks.Give(s, VillageWorks.Lamps, int.MaxValue));   // all that's missing
        Assert.Equal(8_000, s.Gold);
        Assert.True(VillageWorks.Done(s, VillageWorks.Lamps));
        Assert.False(VillageWorks.Done(s, VillageWorks.Garden));
    }

    static GameState Rich(int seed = 42)
    {
        var s = GameState.NewGame(seed);
        foreach (var b in HouseGrowth.Ours(s)) b.Grown = HouseGrowth.Most;
        foreach (var w in VillageWorks.All)
        {
            VillageWorks.Fill(s, w.Id);
            VillageWorks.Finish(s, w.Id, new Appearance { HairStyle = 3 }, "Robin");
        }
        return s;
    }

    static int Count(GameState s, Func<WorldObject, bool> what) => s.Outdoors.Objects.Count(what);

    [Theory]
    [InlineData(42)]
    [InlineData(7)]
    [InlineData(20261)]
    public void What_has_been_paid_for_stands_there_and_stays(int seed)
    {
        var before = GameState.NewGame(seed);
        var s = Rich(seed);
        int lamps = Count(s, o => o.Type == ObjType.Lantern);
        Assert.True(lamps >= Count(before, o => o.Type == ObjType.Lantern) + 3, $"{lamps} lamps");
        Assert.NotNull(VillageWorks.Line(s));
        Assert.Equal(1, Count(s, o => o is { Type: ObjType.Placed, Item: VillageWorks.StatueItem }));
        Assert.True(Count(s, o => o is { Type: ObjType.Placed, Item: "planter" }) >= 2);
        // Another morning puts nothing up twice, and nobody's door is blocked.
        VillageWorks.PutUpAll(s);
        Assert.Equal(lamps, Count(s, o => o.Type == ObjType.Lantern));
        Assert.Equal(1, Count(s, o => o is { Type: ObjType.Placed, Item: VillageWorks.StatueItem }));
        foreach (var b in s.Outdoors.Buildings)
            if (before.Outdoors.BuildingById(b.Id) is { } old && !before.Outdoors.IsSolid(old.DoorFront.X, old.DoorFront.Y))
                Assert.False(s.Outdoors.IsSolid(b.DoorFront.X, b.DoorFront.Y), $"{b.Kind} at {b.X}");
        // It's the village's: no pickaxe carries it off.
        var (x, y) = VillageWorks.StatueAt(s.Outdoors)!.Value;
        Assert.True(VillageWorks.Owns(s, x, y));
    }

    [Fact]
    public void Each_work_does_the_farm_some_good()
    {
        var plain = GameState.NewGame(42);
        var s = Rich();
        Assert.Equal(plain.Bonus(Boost.Friendship) + 1, s.Bonus(Boost.Friendship));
        Assert.Equal(plain.Bonus(Boost.XpGain) + 0.1f, s.Bonus(Boost.XpGain), 3);
        Assert.True(s.Appetite(null) > plain.Appetite(null));
        s.Clock.SetTo(1, Season.Spring, 6, 600, 0);
        Assert.False(VillageWorks.FeteToday(s));
        float usual = s.ShipRate;
        s.Clock.SetTo(1, Season.Spring, 7, 600, 0);
        Assert.True(VillageWorks.FeteToday(s));
        Assert.True(s.ShipRate > usual);
        // Even then nobody can buy a thing in the village and sell it again at a gain.
        foreach (var v in s.Everybody) v.Standing.Rank = ShopGrowth.MaxRank;
        foreach (var keeper in s.Villagers.Where(v => v.KeepsShop))
            foreach (var def in VillagerDb.Stock(keeper, s.Clock.Season, s.Clock.TotalDays))
                foreach (var buyer in s.Villagers.Where(v => v.Buys && !s.IsWanted(v, def)))
                    Assert.True(s.OfferFor(buyer, def) <= s.Cost(VillagerDb.PriceAt(keeper, def), keeper), $"{def.Id}: {keeper.Name} to {buyer.Name}");
    }

    [Fact]
    public void They_are_saved_and_friends_hear_of_them()
    {
        var s = Rich();
        s.Works.Remove(VillageWorks.Fireworks);
        s.Works[VillageWorks.Fireworks] = 1234;
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(1234, VillageWorks.Given(back, VillageWorks.Fireworks));
        Assert.True(VillageWorks.Done(back, VillageWorks.Statue));
        Assert.Equal((3, "Robin"), (back.StatueOf!.HairStyle, back.StatueName));

        var friend = GameState.NewGame(42);
        var news = VillageWorks.Take(friend, VillageWorks.Tell(s));
        Assert.Equal(6, news.Count); // (not the fireworks; and how big the houses are comes with the buildings)
        Assert.NotNull(VillageWorks.StatueAt(friend.Outdoors));
        Assert.Empty(VillageWorks.Take(friend, VillageWorks.Tell(s)));
    }
}
