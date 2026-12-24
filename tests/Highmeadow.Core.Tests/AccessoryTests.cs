using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The accessories: glasses, jewellery, watches, packs and capes, and where each comes from.</summary>
public class AccessoryTests
{
    static IEnumerable<ClothingDef> Accessories => ClothingDb.All.Where(c => c.Accessory);

    [Fact]
    public void There_are_seventy_accessories_and_five_only_friends_can_give_with_their_own_names()
    {
        Assert.Equal(70, Accessories.Count(c => !Quests.Unique.Contains(c.Id)));
        Assert.Equal(5, Accessories.Count(c => Quests.Unique.Contains(c.Id)));
        Assert.Equal(ClothingDb.All.Count, ClothingDb.All.Select(c => c.Id).Distinct().Count());
        foreach (var slot in new[] { ClothingSlot.Glasses, ClothingSlot.Neck, ClothingSlot.Wrist, ClothingSlot.Back, ClothingSlot.Cloak })
            Assert.True(Accessories.Count(c => c.Slot == slot) >= 12, $"{slot} has a good choice");
    }

    [Fact]
    public void A_few_are_picked_in_the_creator_and_the_rest_come_from_the_valley()
    {
        var starters = Accessories.Where(c => c.Starter).ToList();
        Assert.InRange(starters.Count, 5, 12);
        Assert.All(starters, c => Assert.False(c.Sewn || c.Found || c.Magic));
        foreach (var slot in new[] { ClothingSlot.Glasses, ClothingSlot.Neck, ClothingSlot.Wrist, ClothingSlot.Back, ClothingSlot.Cloak })
            Assert.NotEmpty(ClothingDb.Starters(slot));
        // Bought from merchants, sewn at the loom, found in chests, or sold by the witch.
        Assert.True(Accessories.Count(c => !c.Starter && !c.Sewn && !c.Found && !c.Magic) >= 20);
        Assert.True(Accessories.Count(c => c.Sewn) >= 6);
        Assert.True(Accessories.Count(c => c.Found) >= 6);
        Assert.True(Accessories.Count(c => c.Magic) >= 6);
    }

    [Fact]
    public void Every_sewn_one_has_a_loom_recipe_and_every_found_one_a_chest()
    {
        foreach (var c in Accessories.Where(c => c.Sewn))
            Assert.Contains(RecipeDb.All, r => r.Output == c.Id && r.Station == Station.Loom);
        var chests = Dungeons.CastleClothes.Concat(Dungeons.CryptClothes).ToHashSet();
        foreach (var c in Accessories.Where(c => c.Found)) Assert.Contains(c.Id, chests);
        Assert.All(chests, id => Assert.NotNull(ClothingDb.Get(id)));
    }

    [Fact]
    public void Merchants_never_carry_what_is_found_sewn_or_magic()
    {
        var owned = new HashSet<string>();
        for (int seed = 0; seed < 300; seed++)
        {
            var v = MerchantVisit.Roll(new Random(seed), 5, owned, Season.Summer);
            if (v == null) continue;
            foreach (var id in v.Stock.Where(id => ClothingDb.Get(id) != null))
                Assert.False(ClothingDb.Get(id) is { Found: true } or { Sewn: true } or { Magic: true }, id);
        }
    }

    [Fact]
    public void The_witch_sells_magic_trinkets_too()
    {
        var witch = ClothingDb.Witch.ToList();
        Assert.Contains(witch, c => c.Slot == ClothingSlot.Glasses);
        Assert.Contains(witch, c => c.Slot == ClothingSlot.Neck);
        Assert.Contains(witch, c => c.Slot == ClothingSlot.Back);
        Assert.All(witch, c => Assert.False(string.IsNullOrEmpty(c.Gift)));
    }

    [Fact]
    public void Accessories_go_on_and_come_off_again_and_their_powers_count()
    {
        var s = GameState.NewGame(3);
        var ev = new List<GameEvent>();
        s.OwnedClothes.Add("owl_specs");
        s.Wear("owl_specs", ev);
        Assert.Equal("owl_specs", s.Look.Glasses);
        Assert.True(s.Gear(Boost.NightSight) > 0);
        s.Wear("owl_specs", ev);
        Assert.Equal("", s.Look.Glasses);
        Assert.Equal(0, s.Gear(Boost.NightSight));
    }

    [Fact]
    public void A_new_farmer_owns_what_they_picked_and_old_worlds_get_the_starters()
    {
        var look = new Appearance { Glasses = "glasses_round", Back = "pack_canvas", Cloak = "cape_short_brown" };
        var s = GameState.NewGame(4, "Ashdale", look);
        Assert.Contains("glasses_round", s.OwnedClothes);
        Assert.Contains("pack_canvas", s.OwnedClothes);
        Assert.DoesNotContain("watch_leather", s.OwnedClothes);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(look.Key, back.Look.Key);
        Assert.DoesNotContain("watch_leather", back.OwnedClothes);

        // A world saved before the accessories: its wardrobe gets the starter ones once.
        var data = SaveSystem.ToData(s);
        data.Counters?.Remove("accessories");
        var old = SaveSystem.FromData(data);
        Assert.Contains("watch_leather", old.OwnedClothes);
        Assert.Contains("cape_short_green", old.OwnedClothes);
    }

    [Fact]
    public void The_people_on_the_road_keep_their_clothes()
    {
        // Accessories are only added to how people looked: no hat, top or cloak changes, and nothing rare.
        for (int seed = 0; seed < 400; seed++)
        {
            var a = Appearance.Random(new Random(seed));
            foreach (var slot in new[] { ClothingSlot.Hat, ClothingSlot.Top, ClothingSlot.Bottom, ClothingSlot.Shoes, ClothingSlot.Cloak })
                Assert.False(ClothingDb.Get(a.Worn(slot)) is { Accessory: true });
            foreach (var slot in new[] { ClothingSlot.Glasses, ClothingSlot.Neck, ClothingSlot.Wrist, ClothingSlot.Back })
                Assert.False(ClothingDb.Get(a.Worn(slot)) is { Found: true } or { Magic: true });
        }
    }
}
