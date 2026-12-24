using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>
/// The farm's own village: its market stand in place of the old shipping box, its shops and its people,
/// and older worlds getting it when they load.
/// </summary>
public class HomeVillageTests
{
    static readonly string[] Everyone = { "tobiah", "marigold", "hanne", "brannock", "dorran", "aldous", "ysolde", "ilse", "vesna" };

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
        foreach (int id in home.Houses) Assert.InRange(cabin.X - w.BuildingById(id)!.X, 8, 44);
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

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(777)]
    [InlineData(1234)]
    [InlineData(90001)]
    public void The_farmers_house_and_brunos_stand_are_on_the_square(int seed)
    {
        var w = GameState.NewGame(seed).Outdoors;
        var l = w.Layout;
        var cabin = w.FindBuilding(BuildingKind.Cabin)!;
        var fountain = w.FindBuilding(BuildingKind.Fountain)!;
        var stall = Assert.Single(w.Buildings, b => b.Kind == BuildingKind.Stall);
        int road = l.RoadAt(cabin.X + 2);
        Assert.True(l.InVillage);
        // The house in the front row over the road from the fountain, its path running down to the road.
        Assert.InRange(road - (cabin.Y + cabin.H), 1, 3);
        Assert.InRange(fountain.X - cabin.X, 0, 4);
        for (int y = l.CabinDoorY; y < road; y++) Assert.Equal(Ground.Path, w.GroundAt(l.CabinDoorX, y));
        // Bruno beside the fountain, with room to stand in front of him.
        Assert.InRange(Math.Abs(stall.X - fountain.X), 3, 7);
        Assert.InRange(stall.Y - fountain.Y, -1, 1);
        Assert.True(w.CanStand(stall.X + 1, stall.Y + stall.H, 0));
        // The merchants pull up on the road, with the fountain just to the left of them.
        Assert.InRange(l.MerchantStopX - fountain.X, 1, 5);
        Assert.Equal(l.RoadAt(l.MerchantStopX), l.MerchantStopY);
    }

    [Fact]
    public void Merchants_stop_up_to_five_tiles_right_of_the_fountain_at_a_place_of_their_own()
    {
        var l = GameState.NewGame(5).Outdoors.Layout;
        var stops = Enumerable.Range(0, 300).Select(i => new MerchantVisit { LookSeed = i * 7919 }.StopX(l) - l.MerchantStopX).ToList();
        Assert.Equal(Enumerable.Range(0, MerchantVisit.Reach + 1), stops.Distinct().OrderBy(d => d));
        // (The same visit is at the same place for everybody playing.)
        Assert.Equal(new MerchantVisit { LookSeed = 99 }.StopX(l), new MerchantVisit { LookSeed = 99 }.StopX(l));
    }

    /// <summary>A farm as it was before 1.1.15: the house up the hill, and Bruno a walk away.</summary>
    static GameState OldFarm(int seed, out int newX, out int newY)
    {
        var s = GameState.NewGame(seed);
        var w = s.Outdoors;
        var l = w.Layout;
        var cabin = w.FindBuilding(BuildingKind.Cabin)!;
        (newX, newY) = (cabin.X, cabin.Y);
        var stall = w.FindBuilding(BuildingKind.Stall)!;
        w.SetBuildings(w.Buildings.Where(b => b != stall).ToList());
        for (int y = stall.Y - 1; y <= stall.Y + stall.H; y++)
            for (int x = stall.X - 2; x < stall.X + 5; x++)
                if (w.InBounds(x, y) && w.BuildingAt(x, y) == null) { w.SetGround(x, y, Ground.Grass); w.ObjectAt(x, y) = default; }
        for (int y = cabin.Y - 6; y < cabin.Y + 5; y++)
            for (int x = cabin.X - 1; x < cabin.X + 5; x++) { w.SetGround(x, y, Ground.Grass); w.ObjectAt(x, y) = default; }
        cabin.Y -= 6;
        w.SetBuildings(w.Buildings.ToList());
        l.CabinDoorY -= 6;
        for (int y = l.CabinDoorY; y < l.RoadAt(cabin.X + 2); y++)
            foreach (int x in new[] { cabin.X + 2, cabin.X + 3 }) w.SetGround(x, y, Ground.Path);
        w.AddBuilding(new Building(BuildingKind.Stall, cabin.X + 40, l.RoadAt(cabin.X + 41) - 3, 3, 2));
        l.InVillage = false;
        // The home waystone stood by the door up there too.
        foreach (var stone in s.Waystones) w.ObjectAt(stone.X, stone.Y) = default;
        s.Waystones.Clear();
        Assert.NotNull(Waystones.PlaceHome(s));
        return s;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    [InlineData(2024)]
    public void An_older_farm_comes_down_to_the_square_with_everything_on_it(int seed)
    {
        var s = OldFarm(seed, out int hx, out int hy);
        var w = s.Outdoors;
        // Standing where the house will: a full chest, a fence and some paving.
        w.ObjectAt(hx + 1, hy + 1) = WorldObject.Placed("chest");
        s.ChestAt(hx + 1, hy + 1)[4] = new ItemStack("crystal", 9);
        w.ObjectAt(hx, hy + 2) = WorldObject.Of(ObjType.Fence);
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-move-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var back = SaveSystem.Load(path, out _);
            var b = back.Outdoors;
            Assert.True(back.MovedIn);
            Assert.True(b.Layout.InVillage);
            var cabin = b.FindBuilding(BuildingKind.Cabin)!;
            Assert.InRange(cabin.X - hx, -2, 4);
            Assert.Equal(b.Layout.RoadAt(cabin.X + 2) - 5, cabin.Y);
            Assert.Equal((cabin.X + 2, cabin.Y + 3), (b.Layout.CabinDoorX, b.Layout.CabinDoorY));
            var stall = Assert.Single(b.Buildings, x => x.Kind == BuildingKind.Stall);
            Assert.InRange(Math.Abs(stall.X - b.FindBuilding(BuildingKind.Fountain)!.X), 3, 7);

            // Nothing is lost: the chest stands on the farm with its nine crystals, wherever it had to go.
            var chests = new List<(int X, int Y)>();
            for (int y = 0; y < b.Height; y++)
                for (int x = b.MinX; x < b.Width; x++)
                    if (b.ObjectAt(x, y) is { Type: ObjType.Placed, Item: "chest" }) chests.Add((x, y));
            var chest = Assert.Single(chests);
            Assert.Null(b.BuildingAt(chest.X, chest.Y));
            Assert.Equal(9, back.ChestAt(chest.X, chest.Y).Sum(i => i is { Id: "crystal" } ? i.Count : 0));
            Assert.Contains(back.Waystones, w => w.Name == "Home" && Math.Abs(w.X - b.Layout.CabinDoorX) <= 6);

            // Only once: the next time it's opened, everything stays where it is.
            SaveSystem.Save(back, path);
            var again = SaveSystem.Load(path, out _);
            Assert.False(again.MovedIn);
            Assert.Equal((cabin.X, cabin.Y), (again.Outdoors.FindBuilding(BuildingKind.Cabin)!.X, again.Outdoors.FindBuilding(BuildingKind.Cabin)!.Y));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_house_goes_round_the_farmers_crops()
    {
        var s = OldFarm(7, out int hx, out int hy);
        var w = s.Outdoors;
        w.SetGround(hx, hy, Ground.Tilled);
        w.Crops[w.Idx(hx, hy)] = new Crop { CropId = "potato" };
        Assert.NotNull(WorldGen.MoveIntoVillage(w));
        Assert.NotNull(w.CropAt(hx, hy));
        Assert.Null(w.BuildingAt(hx, hy));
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
    public void The_garden_shop_sells_whats_ripe_and_no_seeds()
    {
        var s = GameState.NewGame(11);
        var marigold = s.Villagers.Single(v => v.Folk == "marigold");
        Assert.Equal("Garden Shop", marigold.ShopName);
        // (Even while it's small it's all ripe, and there are potatoes all year round.)
        foreach (var season in Enum.GetValues<Season>())
        {
            var little = VillagerDb.Stock(marigold, season);
            Assert.All(little, d => Assert.True(d.Kind is ItemKind.Crop or ItemKind.Forage, d.Id));
            Assert.Contains(little, d => d.Id == "potato");
        }
        marigold.Standing.Rank = 2;
        foreach (var season in Enum.GetValues<Season>())
        {
            var stock = VillagerDb.Stock(marigold, season);
            Assert.True(stock.Count >= 7, $"{season}: only {stock.Count}");
            Assert.All(stock, d => Assert.True(d.Kind is ItemKind.Crop or ItemKind.Forage || d.Id == "honey", d.Id));
            Assert.DoesNotContain(stock, d => d.Id == "tobacco");
            Assert.Contains(stock, d => d.Id == "potato");   // (out of the cellar, all year round)
            foreach (var c in CropDb.Usual.Where(c => c.GrowsIn(season) && c.Id != "tobacco")) Assert.Contains(stock, d => d.Id == c.Id);
        }
        Assert.True(marigold.KeepsShop);
        Assert.False(marigold.Buys);
        Assert.True(VillagerDb.StandOpen(6 * 60) && !VillagerDb.StandOpen(19 * 60));
    }

    [Fact]
    public void What_is_picked_in_the_morning_runs_out_till_tomorrow()
    {
        var s = GameState.NewGame(12);
        s.Gold = 100000;
        var marigold = s.Villagers.Single(v => v.Folk == "marigold");
        var potato = ItemDb.Get("potato");
        int first = s.LeftAt(marigold, potato);
        Assert.InRange(first, 2, 16);
        var ev = new List<GameEvent>();
        int gold = s.Gold;
        Assert.True(s.BuyFrom(marigold, "potato", 1, ev));
        Assert.Equal(gold - s.Cost(VillagerDb.PriceOf(potato), marigold), s.Gold);
        Assert.Equal(first - 1, s.LeftAt(marigold, potato));
        // Asking for more than there are gets what's there, and then there's nothing.
        Assert.True(s.BuyFrom(marigold, "potato", 99, ev));
        Assert.Equal(first, s.Inventory.Count("potato"));
        Assert.Equal(0, s.LeftAt(marigold, potato));
        gold = s.Gold;
        Assert.False(s.BuyFrom(marigold, "potato", 1, ev));
        Assert.Equal(gold, s.Gold);
        // It's remembered when the game is saved, and forgotten in the night.
        var again = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(0, again.LeftAt(again.Villagers.Single(v => v.Folk == "marigold"), potato));
        DayCycle.EndDay(s, passedOut: false);
        Assert.True(s.LeftAt(marigold, potato) >= 2);
        // Nobody else runs out.
        Assert.Equal(int.MaxValue, s.LeftAt(s.Villagers.Single(v => v.Folk == "hanne"), ItemDb.Get("bread")));
    }

    [Fact]
    public void Bruno_has_next_seasons_seeds_in_the_last_week()
    {
        var s = GameState.NewGame(13);
        s.Somebody("bruno")!.Standing.Rank = 2;
        s.Clock.Day = GameClock.DaysPerSeason - 7;
        Assert.DoesNotContain(s.ShopStock(), d => d.Id == "tomato_seeds");
        s.Clock.Day++;
        Assert.Contains(s.ShopStock(), d => d.Id == "tomato_seeds");
        Assert.Contains(s.ShopStock(), d => d.Id == "radish_seeds");
        Assert.Contains(s.ShopStock(), d => d.Id == "sprinkler");
        Assert.True(GameState.PriceOf(ItemDb.Get("sprinkler"), merchant: false) > ItemDb.Get("sprinkler").SellPrice);
        Assert.Equal(s.ShopStock().Count, s.ShopStock().Distinct().Count());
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

    [Theory]
    [InlineData(21, false)]
    [InlineData(99, false)]
    [InlineData(1234, true)]
    public void Ilse_and_Vesna_move_into_an_older_village_and_nothing_of_the_farmers_is_touched(int seed, bool built)
    {
        var s = GameState.NewGame(seed);
        var w = s.Outdoors;
        var site = w.Layout.Villages.Single(v => v.Home);
        // Back to seven: their houses gone, and the friendships of the others as they were.
        foreach (var who in new[] { "ilse", "vesna" })
        {
            int i = site.Folk.IndexOf(who);
            var b = w.BuildingById(site.Houses[i])!;
            w.Buildings.Remove(b);
            w.SetBuildings(w.Buildings.ToList());
            // (In one of them the farmer has built where the houses would go.)
            if (built) for (int x = b.X; x < b.X + 4; x += 2) w.ObjectAt(x, b.Y + 1) = WorldObject.Placed("chest");
            site.Folk.RemoveAt(i);
            site.Houses.RemoveAt(i);
            s.Villagers.RemoveAll(v => v.Folk == who);
        }
        s.Villagers.Single(v => v.Folk == "hanne").Friendship = 55;
        int chests = Count(w), before = s.Villagers.Count;

        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        var home = back.Outdoors.Layout.Villages.Single(v => v.Home);
        Assert.Equal(Everyone.OrderBy(k => k), home.Folk.OrderBy(k => k));
        Assert.Equal(before + 2, back.Villagers.Count);
        Assert.Equal(back.Villagers.Count, back.Villagers.Select(v => v.Id).Distinct().Count());
        Assert.Equal(55, back.Villagers.Single(v => v.Folk == "hanne").Friendship);
        Assert.Equal(chests, Count(back.Outdoors));
        int stand = back.Outdoors.Buildings.Single(b => b.Kind == BuildingKind.ShippingBin).X;
        foreach (var who in new[] { "ilse", "vesna" })
        {
            var house = back.Outdoors.BuildingById(back.Villagers.Single(v => v.Folk == who).HomeId)!;
            Assert.Equal(BuildingKind.VillagerHouse, house.Kind);
            Assert.InRange(Math.Abs(house.X - stand), 5, 80);
            // The path runs from the door to the road.
            for (int y = house.Y + house.H; y < back.Outdoors.Layout.RoadAt(house.X + 2); y++)
                Assert.True(back.Outdoors.GroundAt(house.X + 2, y) is Ground.Path or Ground.Water);
        }
        // And only once.
        var again = SaveSystem.FromData(SaveSystem.ToData(back));
        Assert.Equal(back.Villagers.Count, again.Villagers.Count);
        Assert.Equal(9, again.Outdoors.Layout.Villages.Single(v => v.Home).Houses.Count);

        static int Count(World w)
        {
            int n = 0;
            for (int y = 0; y < w.Height; y++)
                for (int x = w.MinX; x < w.Width; x++)
                    if (w.ObjectAt(x, y) is { Type: ObjType.Placed, Item: "chest" }) n++;
            return n;
        }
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
        Assert.Equal(9, home.Houses.Count);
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
