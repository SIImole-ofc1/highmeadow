using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Baba Yaga's hut on chicken legs out in the marsh, and the magic clothes only she sells.</summary>
public class WitchTests
{
    static List<Building> Huts(World w) => w.Buildings.Where(b => b.Kind == BuildingKind.WitchHut).ToList();

    [Theory]
    [InlineData(3)]
    [InlineData(11)]
    [InlineData(41)]
    [InlineData(77)]
    [InlineData(123)]
    [InlineData(2024)]
    public void Every_new_valley_has_a_witch_hut_away_from_home(int seed)
    {
        var w = GameState.NewGame(seed).Outdoors;
        var huts = Huts(w);
        Assert.NotEmpty(huts);
        Assert.True(w.Layout.Witch);
        foreach (var b in huts)
        {
            Assert.True(Math.Abs(b.X - w.Layout.CabinDoorX) >= 40, $"a hut at {b.X} is on the farm's doorstep");
            var (sx, sy) = WitchHut.Spot(b);
            Assert.False(w.IsSolid(sx, sy), "the witch's spot by the cauldron is blocked");
            Assert.DoesNotContain(w.Layout.Villages, v => Math.Abs(v.X - (b.X + WitchHut.W / 2)) < 16);
        }
        // Where the valley has marsh, she lives in it.
        bool marsh = Enumerable.Range(w.MinX, w.Width - w.MinX).Any(x => w.Layout.BiomeAt(x) == Biome.Marsh);
        if (marsh && huts.Count > 0 && huts.Any(b => w.Layout.BiomeAt(b.X + 3) == Biome.Marsh) == false)
            Assert.Fail("there is marsh, but no hut stands in it");
    }

    [Fact]
    public void The_same_seed_puts_the_hut_in_the_same_place()
    {
        var a = Huts(GameState.NewGame(23).Outdoors).Select(b => (b.X, b.Y));
        var b = Huts(GameState.NewGame(23).Outdoors).Select(b => (b.X, b.Y));
        Assert.Equal(a, b);
    }

    [Fact]
    public void A_world_from_before_the_witch_gets_her_hut_when_loaded()
    {
        var s = GameState.NewGame(41);
        var data = SaveSystem.ToData(s);
        data.Outdoors.Buildings.RemoveAll(b => b.Kind == BuildingKind.WitchHut);
        data.Outdoors.Layout!.Witch = false;
        var back = SaveSystem.FromData(data);
        Assert.NotEmpty(Huts(back.Outdoors));
        Assert.True(back.Outdoors.Layout.Witch);
        // And it stays put through a save after that.
        var again = SaveSystem.FromData(SaveSystem.ToData(back));
        Assert.Equal(Huts(back.Outdoors).Select(b => (b.X, b.Y)), Huts(again.Outdoors).Select(b => (b.X, b.Y)));
    }

    [Fact]
    public void Magic_clothes_give_their_powers_only_while_worn()
    {
        var s = GameState.NewGame(5);
        Assert.Equal(0, s.Gear(Boost.WaterWalk));
        s.OwnedClothes.Add("mire_boots");
        var ev = new List<GameEvent>();
        s.Wear("mire_boots", ev);
        Assert.Equal(1, s.Gear(Boost.WaterWalk));
        Assert.Equal(1, s.Bonus(Boost.WaterWalk));
        s.Look.Shoes = "boots_brown";
        Assert.Equal(0, s.Gear(Boost.WaterWalk));
    }

    [Fact]
    public void Magic_goes_past_what_the_perks_alone_can_reach()
    {
        var s = GameState.NewGame(5);
        s.Look.Shoes = "league_boots";
        Assert.True(s.Capped(Boost.MoveSpeed, 0.25f) >= 0.45f);
        // The starry hat: spells cost less and mana comes back faster.
        var spell = Spells.All.First(sp => sp.Cost >= 6);
        int plain = s.ManaCost(spell);
        s.Look.Hat = "star_hat";
        Assert.True(s.ManaCost(spell) < plain);
    }

    [Fact]
    public void Only_the_witch_sells_magic_clothes()
    {
        var magic = ClothingDb.Witch.ToList();
        Assert.Equal(19, magic.Count); // 9 clothes and 10 magic accessories
        foreach (var c in magic)
        {
            Assert.False(c.Starter);
            Assert.False(c.Sewn);
            Assert.False(string.IsNullOrWhiteSpace(c.Gift));
            Assert.True(ItemDb.Exists(c.Id));
        }
        // Not on the merchants' backs, and not in their wagons.
        var rng = new Random(1);
        for (int i = 0; i < 300; i++)
        {
            var look = Appearance.Random(rng);
            foreach (var slot in Enum.GetValues<ClothingSlot>())
                Assert.False(ClothingDb.Get(look.Worn(slot)) is { Magic: true });
            var visit = MerchantVisit.Roll(rng, 30, new HashSet<string>(), Season.Spring);
            if (visit != null) Assert.DoesNotContain(visit.Stock, id => ClothingDb.Get(id) is { Magic: true });
        }
    }

    [Fact]
    public void Buying_a_magic_hat_from_the_witch()
    {
        var s = GameState.NewGame(5);
        s.Gold = 5000;
        var ev = new List<GameEvent>();
        Assert.True(s.Buy("star_hat", 1, ev));
        Assert.Contains("star_hat", s.OwnedClothes);
        Assert.Equal(5000 - 2400, s.Gold);
    }

    [Fact]
    public void Only_about_half_the_marshes_have_a_witch()
    {
        // Every world's first witch is certain; after that, each marsh is a coin toss.
        int runs = 0, huts = 0;
        foreach (int seed in Enumerable.Range(1, 16).Select(i => i * 37))
        {
            var w = GameState.NewGame(seed).Outdoors;
            for (int i = 0; i < 8; i++) WorldGen.Extend(w, seed, east: true);
            var all = Huts(w);
            var first = all.OrderBy(b => Math.Abs(b.X - w.Layout.CabinDoorX)).FirstOrDefault();
            for (int x = w.MinX; x < w.Width;)
            {
                if (w.Layout.BiomeAt(x) != Biome.Marsh) { x++; continue; }
                int a = x;
                while (x < w.Width && w.Layout.BiomeAt(x) == Biome.Marsh) x++;
                bool In(Building b) => b.X + WitchHut.W / 2 >= a && b.X + WitchHut.W / 2 < x;
                if (x - a < 14 || first != null && In(first)) continue;
                // Too close to another witch to have one anyway.
                if (all.Any(b => !In(b) && Math.Abs(b.X - (a + x) / 2) < 160)) continue;
                runs++;
                if (all.Any(In)) huts++;
            }
        }
        Assert.True(runs >= 8, $"only {runs} marshes to look at");
        Assert.InRange(huts / (double)runs, 0.2, 0.8);
    }

    [Fact]
    public void Each_witch_sells_her_own_handful_of_magic_things()
    {
        var stocks = Enumerable.Range(0, 12).Select(i => WitchHut.Stock(41, new Building { X = 100 + i * 200, Kind = BuildingKind.WitchHut }, rank: 2)).ToList();
        foreach (var st in stocks)
        {
            Assert.InRange(st.Count, WitchHut.StockSize + 7, WitchHut.StockSize + 9);
            Assert.Equal(st.Count, st.Distinct().Count());
            Assert.All(st, id => Assert.True(ClothingDb.Get(id) is { Magic: true } || ItemDb.Exists(id)));
        }
        Assert.True(stocks.Select(st => string.Join(",", st.OrderBy(x => x))).Distinct().Count() >= 6, "the witches all sell the same things");
        // The same hut always has the same wares.
        Assert.Equal(stocks[3], WitchHut.Stock(41, new Building { X = 700, Kind = BuildingKind.WitchHut }, rank: 2));
        // At first there's little of it, the cauldron always; and every rank adds to what there was.
        var hut = new Building { X = 700, Kind = BuildingKind.WitchHut };
        var had = WitchHut.Stock(41, hut);
        Assert.Equal(WitchHut.SmallStock + Witchcraft.SmallWares, had.Count);
        Assert.Contains(Witchcraft.Cauldron, had);
        for (int rank = 2; rank <= ShopGrowth.MaxRank; rank++)
        {
            var now = WitchHut.Stock(41, hut, rank);
            Assert.True(now.Count > had.Count);
            Assert.All(had, id => Assert.Contains(id, now));
            had = now;
        }
    }
}
