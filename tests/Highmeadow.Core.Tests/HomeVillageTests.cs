using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>
/// The farm's own village: its market stand in place of the old shipping box, its shops and its people,
/// and older worlds getting it when they load.
/// </summary>
public class HomeVillageTests
{
    static readonly string[] Everyone = { "tobiah", "marigold", "hanne", "brannock", "dorran", "aldous", "ysolde" };

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(777)]
    [InlineData(2024)]
    public void A_new_world_has_the_home_village_round_the_cabin(int seed)
    {
        var s = GameState.NewGame(seed);
        var w = s.Outdoors;
        var home = Assert.Single(w.Layout.Villages, v => v.Home);
        Assert.True(w.Layout.HomeVillage);
        Assert.Equal(Everyone.OrderBy(k => k), home.Folk.OrderBy(k => k));

        // The market stand, not a box, just along the road from the cabin's path; every house within a
        // short walk of the cabin; the fountain across the road from its door.
        var stand = Assert.Single(w.Buildings, b => b.Kind == BuildingKind.ShippingBin);
        Assert.Equal((WorldGen.StandW, WorldGen.StandH), (stand.W, stand.H));
        var cabin = w.FindBuilding(BuildingKind.Cabin)!;
        Assert.InRange(cabin.X - stand.X, 4, 8);
        foreach (int id in home.Houses) Assert.InRange(cabin.X - w.BuildingById(id)!.X, 8, 40);
        var fountain = w.FindBuilding(BuildingKind.Fountain)!;
        Assert.InRange(fountain.X - cabin.X, 0, 4);
        Assert.True(fountain.Y > w.Layout.RoadAt(fountain.X) && fountain.Y < w.Layout.RoadAt(fountain.X) + 6);
        // Nothing of the village is on the farmer's land.
        foreach (var b in w.Buildings.Where(b => home.Houses.Contains(b.Id) || b == stand || b == fountain))
            Assert.False(w.Layout.Owns(b.X, b.Y) || w.Layout.Owns(b.X + b.W - 1, b.Y + b.H - 1));

        foreach (var key in Everyone)
        {
            var v = Assert.Single(s.Villagers, v => v.Folk == key);
            Assert.Equal(VillagerDb.FolkByKey(key)!.Name, v.Name);
            Assert.Equal(home.Name, v.Village);
            Assert.Equal(BuildingKind.VillagerHouse, w.BuildingById(v.HomeId)!.Kind);
        }
        Assert.Equal(s.Villagers.Count, s.Villagers.Select(v => v.Id).Distinct().Count());
    }

    [Fact]
    public void The_butcher_pays_more_for_meat_than_the_stand()
    {
        var s = GameState.NewGame(3);
        var tobiah = s.Villagers.Single(v => v.Folk == "tobiah");
        var brannock = s.Villagers.Single(v => v.Folk == "brannock");
        var venison = ItemDb.Get("venison");
        Assert.Equal((int)MathF.Round(venison.SellPrice * s.ShipRate), s.OfferFor(tobiah, venison));
        Assert.True(s.OfferFor(brannock, venison) >= s.OfferFor(tobiah, venison) * 3 / 2);
        // Brannock wants meat only; Tobiah takes anything but tools.
        Assert.Equal(0, s.OfferFor(brannock, ItemDb.Get("potato")));
        Assert.True(s.OfferFor(tobiah, ItemDb.Get("potato")) > 0);
        Assert.Equal(0, s.OfferFor(tobiah, ItemDb.Get("hoe")));
    }

    [Fact]
    public void Selling_at_the_stand_pays_now_and_counts_as_shipping()
    {
        var s = GameState.NewGame(8);
        var tobiah = s.Villagers.Single(v => v.Folk == "tobiah");
        s.Inventory.Add("egg", 4);
        int gold = s.Gold, shipped = s.Counter(Achievements.Shipped);
        Assert.True(s.SellTo(tobiah, "egg", 4, new List<GameEvent>()));
        Assert.Equal(gold + 4 * s.OfferFor(tobiah, ItemDb.Get("egg")), s.Gold);
        Assert.Equal(shipped + 4, s.Counter(Achievements.Shipped));
    }

    [Fact]
    public void The_seed_shop_has_next_seasons_seeds_too()
    {
        var s = GameState.NewGame(11);
        var marigold = s.Villagers.Single(v => v.Folk == "marigold");
        var stock = VillagerDb.Stock(marigold, Season.Spring).Select(d => d.Id).ToHashSet();
        foreach (var c in CropDb.All.Where(c => c.GrowsIn(Season.Spring) || c.GrowsIn(Season.Summer)))
            Assert.Contains(c.SeedId, stock);
        Assert.True(marigold.KeepsShop);
        Assert.False(marigold.Buys);
        Assert.True(VillagerDb.StandOpen(6 * 60) && !VillagerDb.StandOpen(19 * 60));
    }

    [Fact]
    public void Folk_say_their_own_hello_first()
    {
        var s = GameState.NewGame(5);
        var ysolde = s.Villagers.Single(v => v.Folk == "ysolde");
        Assert.Equal("Retired Adventurer", ysolde.Title);
        string hello = VillagerDb.Greeting(ysolde, s, new Random(1));
        Assert.Contains("Ysolde", hello);
        Assert.Equal("Market Keeper", s.Villagers.Single(v => v.Folk == "tobiah").Title);
    }

    [Fact]
    public void An_old_world_gets_the_village_when_loaded_and_the_box_goes()
    {
        var s = GameState.NewGame(21);
        var w = s.Outdoors;
        // Make it look like a world from before the home village: no village, a box by the cabin.
        var site = w.Layout.Villages.Single(v => v.Home);
        var gone = site.Houses.ToHashSet();
        w.SetBuildings(w.Buildings.Where(b => !gone.Contains(b.Id) && b.Kind is not (BuildingKind.ShippingBin or BuildingKind.Fountain)));
        foreach (var id in gone)
            foreach (var b in w.Buildings.Where(b => b.Id == id).ToList()) w.Buildings.Remove(b);
        w.Layout.Villages.Remove(site);
        s.Villagers.RemoveAll(v => v.Folk != null);
        var (dx, dy) = w.Layout.CabinDoorFront;
        w.AddBuilding(new Building(BuildingKind.ShippingBin, dx + 3, dy - 1, 1, 1));
        w.Layout.HomeVillage = false;
        int before = s.Villagers.Count;

        var loaded = SaveSystem.FromData(SaveSystem.ToData(s));
        var lw = loaded.Outdoors;
        Assert.True(lw.Layout.HomeVillage);
        Assert.Single(lw.Layout.Villages, v => v.Home);
        var stand = Assert.Single(lw.Buildings, b => b.Kind == BuildingKind.ShippingBin);
        Assert.Equal(WorldGen.StandW, stand.W);
        Assert.True(loaded.Villagers.Count >= before + 4);
        Assert.Equal(loaded.Villagers.Count, loaded.Villagers.Select(v => v.Id).Distinct().Count());
        Assert.Contains(loaded.Villagers, v => v.Folk == "tobiah");

        // And only once.
        var again = SaveSystem.FromData(SaveSystem.ToData(loaded));
        Assert.Single(again.Outdoors.Layout.Villages, v => v.Home);
        Assert.Equal(loaded.Villagers.Count, again.Villagers.Count);
    }

    [Fact]
    public void A_village_built_down_the_road_moves_to_the_cabin_with_its_people()
    {
        var s = GameState.NewGame(31);
        var w = s.Outdoors;
        var site = w.Layout.Villages.Single(v => v.Home);
        string name = site.Name;
        int region = site.Region;
        // Make it look like 1.0.92's: the same village, its houses and stand moved 60 columns east, past the stall.
        foreach (var b in w.Buildings.Where(b => site.Houses.Contains(b.Id) || b.Kind is BuildingKind.ShippingBin or BuildingKind.Fountain).ToList())
        {
            w.Buildings.Remove(b);
            var moved = new Building(b.Kind, b.X + 70, b.Y, b.W, b.H) { Style = b.Style };
            w.AddBuilding(moved);
            int i = site.Houses.IndexOf(b.Id);
            if (i >= 0) site.Houses[i] = moved.Id;
            foreach (var v in s.Villagers.Where(v => v.HomeId == b.Id)) v.HomeId = moved.Id;
        }
        for (int i = 0; i < w.Objects.Length; i++)
            if (w.Objects[i].Type == ObjType.Bench) w.Objects[i] = default;
        w.Layout.HomeByCabin = false;
        var tobiah = s.Villagers.Single(v => v.Folk == "tobiah");
        tobiah.Friendship = 35;
        int people = s.Villagers.Count;
        var oldSpots = site.Houses.Select(id => (w.BuildingById(id)!.X, w.BuildingById(id)!.Y)).ToList();

        var loaded = SaveSystem.FromData(SaveSystem.ToData(s));
        var lw = loaded.Outdoors;
        Assert.True(lw.Layout.HomeByCabin);
        var home = Assert.Single(lw.Layout.Villages, v => v.Home);
        Assert.Equal(name, home.Name);
        Assert.Equal(region, home.Region);
        var cabin = lw.FindBuilding(BuildingKind.Cabin)!;
        var stand = Assert.Single(lw.Buildings, b => b.Kind == BuildingKind.ShippingBin);
        Assert.InRange(cabin.X - stand.X, 4, 8);
        Assert.Single(lw.Buildings, b => b.Kind == BuildingKind.Fountain);
        Assert.Equal(7, home.Houses.Count);
        // The same people, each in their new house, friendships kept.
        Assert.Equal(people, loaded.Villagers.Count);
        foreach (var key in Everyone)
        {
            var v = loaded.Villagers.Single(v => v.Folk == key);
            Assert.Equal(home.Houses[home.Folk.IndexOf(key)], v.HomeId);
        }
        Assert.Equal(35, loaded.Villagers.Single(v => v.Folk == "tobiah").Friendship);
        // Nothing is left down the road.
        Assert.All(oldSpots, p => Assert.Null(lw.BuildingAt(p.X, p.Y)));
    }

    [Theory]
    [InlineData(HouseStyles.Ukrainian)]
    [InlineData(HouseStyles.Alpine)]
    public void The_country_picked_for_a_new_world_builds_every_village(int region)
    {
        var s = GameState.NewGame(9, rules: new WorldRules { HouseRegion = region });
        var w = s.Outdoors;
        Assert.Equal(region, w.Layout.HouseRegion);
        Assert.All(w.Layout.Villages, v => Assert.Equal(region, v.Region));
        foreach (var v in w.Layout.Villages)
            foreach (int id in v.Houses)
                Assert.Equal(region, HouseStyles.RegionOf(w.BuildingById(id)!.Style));
        // And villages the valley grows later, too.
        Assert.Equal(region, HouseStyles.PickRegion(w.Layout, w.Width + 200, 20));
        // Mixed, the default, gives the villages different countries.
        var mixed = GameState.NewGame(9).Outdoors;
        Assert.Equal(-1, mixed.Layout.HouseRegion);
        Assert.True(mixed.Layout.Villages.Select(v => v.Region).Distinct().Count() > 1);
    }

    [Fact]
    public void Land_next_to_the_farm_stays_cheap()
    {
        var s = GameState.NewGame(17);
        var stand = s.Outdoors.FindBuilding(BuildingKind.ShippingBin)!;
        var nearStand = new TileRect(stand.X, stand.Y + 6, 2, 2);
        Assert.Equal(18, VillagerDb.LandPricePerTile(s.Outdoors, nearStand));
        Assert.NotNull(VillagerDb.LandProblem(s.Outdoors, new TileRect(stand.X, stand.Y, 2, 2)));
    }
}
