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

    [Fact]
    public void Everybody_begins_at_the_first_rank_and_trade_brings_them_on()
    {
        var s = GameState.NewGame(42);
        foreach (var key in Trades)
        {
            var v = Who(s, key);
            Assert.True(ShopGrowth.Has(v), key);
            Assert.Equal(1, ShopGrowth.Rank(v));
            Assert.False(ShopGrowth.Growing(v));
        }
        var hanne = Who(s, "hanne");
        s.Gold = 100000;
        var ev = new List<GameEvent>();
        int before = hanne.Standing.Points;
        Assert.True(s.BuyFrom(hanne, "bread", 5, ev));
        Assert.True(hanne.Standing.Points > before);
        Assert.Contains(ev, e => e.Kind == Fx.Trade && e.ItemId == hanne.BondKey && e.Amount > 0);
        // There's only so much to a day's trade.
        for (int i = 0; i < 60; i++)
        {
            foreach (var st in s.Inventory.Slots.Where(st => st?.Id == "honey_cake").ToList()) s.Inventory.Remove("honey_cake", st!.Count);
            s.Inventory.Remove("bread", s.Inventory.Count("bread"));
            s.BuyFrom(hanne, "bread", 20, ev);
        }
        Assert.Equal(before + ShopGrowth.DealsADay, hanne.Standing.Points);
        s.Clock.Day++;
        s.Inventory.Remove("bread", s.Inventory.Count("bread"));
        Assert.True(s.BuyFrom(hanne, "bread", 1, ev));
        Assert.True(hanne.Standing.Points > before + ShopGrowth.DealsADay);
    }

    [Fact]
    public void A_rank_comes_overnight_one_at_a_time()
    {
        var s = GameState.NewGame(42);
        var dorran = Who(s, "dorran");
        ShopGrowth.Add(dorran, 5000, null);
        Assert.True(ShopGrowth.Growing(dorran));
        Assert.Equal(1, ShopGrowth.Rank(dorran));
        for (int rank = 2; rank <= ShopGrowth.MaxRank; rank++)
        {
            var day = DayCycle.EndDay(s, false);
            Assert.Contains(day.Grown, v => v == dorran);
            Assert.Equal(rank, ShopGrowth.Rank(dorran));
            Assert.True(ShopGrowth.OpensAgain(dorran, s.Clock.TotalDays));
        }
        Assert.DoesNotContain(DayCycle.EndDay(s, false).Grown, v => v == dorran);
        Assert.Equal(ShopGrowth.MaxRank, ShopGrowth.Rank(dorran));
        Assert.False(ShopGrowth.OpensAgain(dorran, s.Clock.TotalDays));
        Assert.Equal(1, ShopGrowth.ToNext(dorran));
    }

    [Fact]
    public void Bruno_the_witch_and_the_crate_count_too()
    {
        var s = GameState.NewGame(42);
        s.Gold = 100000;
        var ev = new List<GameEvent>();
        foreach (var (key, id) in new[] { ("bruno", "scarecrow"), ("witch", "torch") })
        {
            int before = Who(s, key).Standing.Points;
            Assert.True(s.BuyAt(Who(s, key), id, 2, ev, 200));
            Assert.Equal(before + 400 / ShopGrowth.GoldAPoint, Who(s, key).Standing.Points);
        }
        s.Shipped.Add(new ItemStack("pumpkin", 10));
        int had = Who(s, "tobiah").Standing.Points;
        var report = DayCycle.EndDay(s, false);
        Assert.True(report.Earned > 0 && report.Traded > 0);
        Assert.Equal(had + report.Traded + ShopGrowth.ADay, Who(s, "tobiah").Standing.Points);
    }

    [Fact]
    public void The_days_alone_bring_somebody_on_slowly()
    {
        var s = GameState.NewGame(7);
        int day = 0;
        for (; day < 200 && ShopGrowth.Rank(Who(s, "brannock")) < 2; day++) ShopGrowth.Night(s);
        Assert.InRange(day, 30, 50);
        Assert.All(Trades, k => Assert.Equal(2, ShopGrowth.Rank(Who(s, k))));
    }

    [Fact]
    public void What_was_done_in_an_older_world_counts()
    {
        var s = GameState.NewGame(42);
        s.Clock.Year = 2;
        var hanne = Who(s, "hanne");
        for (int i = 0; i < 6; i++) hanne.Bond.QuestsDone.Add("hanne" + i);
        foreach (var v in s.Everybody) v.Standing = new Standing();
        var data = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options), SaveSystem.Options)!;
        var back = SaveSystem.FromData(data);
        var there = Who(back, "hanne");
        Assert.True(there.Standing.Begun);
        Assert.True(there.Standing.Points >= 6 * ShopGrowth.ForQuest + s.Clock.TotalDays * ShopGrowth.ADay);
        Assert.True(there.Standing.Points > Who(back, "dorran").Standing.Points);
        // Only once.
        int points = there.Standing.Points;
        ShopGrowth.Begin(back);
        Assert.Equal(points, there.Standing.Points);
    }

    [Fact]
    public void Ranks_are_kept_with_the_world_brunos_and_the_witchs_too()
    {
        var s = GameState.NewGame(42);
        int n = 1;
        foreach (var key in Trades) (Who(s, key).Standing.Rank, Who(s, key).Standing.Points, Who(s, key).Standing.GrewOn, Who(s, key).Standing.Begun) = (1 + n % 5, 100 * n++, 3, true);
        var data = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(SaveSystem.ToData(s), SaveSystem.Options), SaveSystem.Options)!;
        var back = SaveSystem.FromData(data);
        n = 1;
        foreach (var key in Trades)
        {
            var st = Who(back, key).Standing;
            Assert.Equal((1 + n % 5, 100 * n++, 3), (st.Rank, st.Points, st.GrewOn));
        }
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
        tobiah.Standing.Rank = 3;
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
