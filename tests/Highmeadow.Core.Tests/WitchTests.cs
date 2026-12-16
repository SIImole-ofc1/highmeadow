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
        Assert.Equal(9, magic.Count);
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
}
