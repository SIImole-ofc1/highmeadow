using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The fifteen summoned bosses, their summoning items, and one of each in the world at a time.</summary>
public class SummonTests
{
    static GameState WithMakings(SummonDef d, int seed = 3, int times = 1)
    {
        var s = GameState.NewGame(seed);
        foreach (var (item, n) in d.Needs) s.Inventory.Add(item, n * times);
        return s;
    }

    static readonly HashSet<Station> Everywhere = Enum.GetValues<Station>().ToHashSet();

    [Fact]
    public void Fifteen_bosses_each_with_its_own_item()
    {
        Assert.Equal(15, Summons.All.Length);
        Assert.Equal(15, Summons.All.Select(d => d.Item).Distinct().Count());
        Assert.Equal(15, Summons.All.Select(d => d.Boss).Distinct().Count());
        Assert.Equal(15, Summons.All.Select(d => d.Name).Distinct().Count());
        foreach (var d in Summons.All)
        {
            Assert.True(Monsters.IsBoss(d.Boss));
            Assert.True(Summons.IsSummoned(d.Boss));
            Assert.False(Monsters.IsVaultBoss(d.Boss));
            Assert.Equal(d.Epithet, Monsters.Epithet(d.Boss));
            Assert.Equal(d.Kind, Monsters.Name(d.Boss));
            Assert.True(Monsters.MaxHp(d.Boss, 1) >= 90);
            Assert.True(Monsters.MaxHp(d.Boss, 2) > Monsters.MaxHp(d.Boss, 1));
            Assert.True(Monsters.Damage(d.Boss) >= 10);
            var rng = new Random(5);
            for (int i = 0; i < 500; i++) Assert.NotEqual(d.Boss, Monsters.Pick(rng, 60, 23 * 60, true, 40));
        }
    }

    [Fact]
    public void Summoning_items_are_made_from_things_in_the_valley_and_stay_in_the_bag()
    {
        foreach (var d in Summons.All)
        {
            var item = ItemDb.Get(d.Item);
            Assert.True(item.Bound);
            Assert.False(item.Sellable);
            Assert.Equal(d.ItemName, item.Name);
            var r = Assert.Single(RecipeDb.All, r => r.Output == d.Item);
            Assert.Equal(1, r.Count);
            Assert.Equal(CraftCat.Magic, RecipeDb.CategoryOf(r));
            Assert.Contains(r, RecipeDb.Crafting);
            foreach (var n in r.Needs) Assert.NotNull(ItemDb.Get(n.Item));
            Assert.NotEmpty(Summons.Hoard(d.Boss));
            foreach (var (h, _) in Summons.Hoard(d.Boss)) Assert.NotNull(ItemDb.Get(h));
        }
    }

    [Fact]
    public void Only_one_of_each_until_its_boss_is_beaten()
    {
        var d = Summons.Of("harvest_lantern")!;
        var s = WithMakings(d, times: 2);
        var r = RecipeDb.All.Single(r => r.Output == d.Item);
        var ev = new List<GameEvent>();
        Assert.True(s.Craft(r, Everywhere, ev));
        Assert.Equal(1, s.Inventory.Count(d.Item));
        Assert.True(s.SummonLocks.ContainsKey(d.Item));

        // A second can't be made while the first is about...
        ev.Clear();
        Assert.False(s.Craft(r, Everywhere, ev));
        Assert.Contains(ev, e => e.Text != null && e.Text.Contains("You already have the Harvest Lantern"));
        Assert.Equal(1, s.Inventory.Count(d.Item));

        // ...nor while its boss is up...
        s.Inventory.Remove(new Need(d.Item, 1));
        Summons.Raised(s, d.Item);
        ev.Clear();
        Assert.False(s.Craft(r, Everywhere, ev));
        Assert.Contains(ev, e => e.Text != null && e.Text.Contains("Gourdolph"));

        // ...and once it's beaten, it can be made again.
        Assert.True(Summons.Free(s, d.Item));
        Assert.True(s.Craft(r, Everywhere, ev));
        Assert.Equal(1, s.Inventory.Count(d.Item));
        // Another kind is free all along.
        Assert.Null(Summons.Locked(s, "brass_key"));
    }

    [Fact]
    public void A_friend_holding_one_is_named()
    {
        var s = GameState.NewGame(2);
        Summons.Claim(s, "moon_lantern", "friend-1", "Robin");
        Assert.Contains("Robin has the Moon Lantern", Summons.Locked(s, "moon_lantern"));
        Assert.Contains("You already have", Summons.Locked(s, "moon_lantern", "friend-1"));
    }

    [Fact]
    public void Who_has_what_is_kept_with_the_world()
    {
        var s = GameState.NewGame(2);
        Summons.Claim(s, "snow_globe", "", "Ada");
        Summons.Raised(s, "ember_egg");
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal("Ada", back.SummonLocks["snow_globe"].WhoName);
        Assert.False(back.SummonLocks["snow_globe"].Up);
        Assert.True(back.SummonLocks["ember_egg"].Up);
        Assert.Equal(2, back.SummonLocks.Count);
    }

    [Fact]
    public void Each_summoned_boss_leaves_its_hoard_a_purse_and_plenty_of_xp()
    {
        foreach (var d in Summons.All)
        {
            var s = GameState.NewGame(4);
            var ev = new List<GameEvent>();
            int gold = s.Gold, level = s.Level, xp = s.Xp;
            s.MonsterDefeated(d.Boss, ev);
            Assert.True(s.Gold > gold, $"{d.Boss} leaves a purse");
            Assert.True(s.Level > level || s.Xp - xp >= 100, $"{d.Boss} gives plenty of xp");
            var (first, _) = Summons.Hoard(d.Boss)[0];
            Assert.True(s.Inventory.Count(first) >= 1, $"{d.Boss} leaves {first}");
            Assert.Equal(1, s.Counter("beast:" + d.Boss.ToString().ToLowerInvariant()));
        }
    }

    [Fact]
    public void The_journey_book_says_how_to_call_each_one()
    {
        foreach (var d in Summons.All)
        {
            var page = Assert.Single(Bestiary.All, p => p.Kind == d.Boss);
            Assert.True(page.Boss);
            Assert.Contains(d.ItemName, page.Where);
            Assert.True(page.ListName.Length <= 16, page.ListName);
        }
    }
}
