using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class ValleyTests
{
    static void Select(GameState s, string id)
    {
        int i = Array.FindIndex(s.Inventory.Slots, st => st?.Id == id);
        if (i < 0) throw new InvalidOperationException($"{id} not in bag");
        if (i >= Inventory.HotbarSize)
        {
            s.Inventory.Swap(i, 0);
            i = 0;
        }
        s.Inventory.Selected = i;
    }

    static (int X, int Y) ClearFarmTile(GameState s, int skip = 0)
    {
        var w = s.World;
        for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H; y++)
            for (int x = w.Farm.X; x < w.Farm.X + w.Farm.W; x++)
                if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y) && skip-- <= 0) return (x, y);
        throw new InvalidOperationException("no clear grass");
    }

    /// <summary>Every tile a walker can reach from a start tile, taking levels and stairs into account.</summary>
    static HashSet<(int, int)> Reachable(World w, (int X, int Y) start)
    {
        var seen = new HashSet<(int, int)> { start };
        var queue = new Queue<(int X, int Y)>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            int level = w.LevelAt(x, y);
            int stairs = w.GroundAt(x, y) == Ground.Stairs ? level : -1;
            foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (seen.Contains(n) || !w.InBounds(n.Item1, n.Item2)) continue;
                if (!w.CanStand(n.Item1, n.Item2, level, stairs)) continue;
                seen.Add(n);
                queue.Enqueue(n);
            }
        }
        return seen;
    }

    [Fact]
    public void The_quarry_and_the_lake_can_be_reached_from_the_cabin()
    {
        var w = WorldGen.Create(321);
        var seen = Reachable(w, w.Layout.CabinDoorFront);

        Assert.Contains(seen, t => w.LevelAt(t.Item1, t.Item2) == 2);
        Assert.Contains(seen, t => w.LevelAt(t.Item1, t.Item2) == 1);
        foreach (var house in w.Buildings.Where(b => b.Kind == BuildingKind.VillagerHouse))
            Assert.Contains((house.DoorFront.X, house.DoorFront.Y), seen);
        var stall = w.FindBuilding(BuildingKind.Stall)!;
        Assert.Contains((stall.X + 1, stall.Y + stall.H), seen);
        Assert.Contains((w.Layout.MerchantStop.X, w.Layout.MerchantStop.Y), seen);
    }

    [Fact]
    public void Walkers_cannot_step_off_a_cliff_but_can_take_the_stairs()
    {
        var w = new World(4, 6, 0);
        for (int i = 0; i < w.Ground.Length; i++) w.Ground[i] = Ground.Grass;
        for (int x = 0; x < 4; x++)
        {
            for (int y = 0; y < 2; y++) w.Level[w.Idx(x, y)] = 1;
            w.SetGround(x, 2, Ground.Cliff);
        }
        w.SetGround(1, 2, Ground.Stairs);
        w.SetGround(2, 2, Ground.Stairs);

        // Walking down at the edge: blocked by the cliff.
        var f = Physics.Footing.At(w, 8, 24);
        var (_, y1) = Physics.Move(w, 8, 24, 0, 40, ref f);
        Assert.True(y1 < 32, "stopped above the cliff");
        Assert.Equal(1, f.Level);

        // Walking down the stairs: ends up on the ground below.
        f = Physics.Footing.At(w, 32, 24);
        var (_, y2) = Physics.Move(w, 32, 24, 0, 40, ref f);
        Assert.True(y2 > 48, "went down the stairs");
        Assert.Equal(0, f.Level);

        // And from below, walking sideways into the cliff face is blocked.
        Assert.True(Physics.Collides(w, 8, 40, f));
    }

    [Fact]
    public void A_day_takes_ten_minutes_and_a_night_five()
    {
        var c = new GameClock();
        double t = 0;
        while (!c.IsNight)
        {
            c.Advance(0.5);
            t += 0.5;
        }
        Assert.InRange(t, 599, 601);
        t = 0;
        while (!c.IsPastPassOut)
        {
            c.Advance(0.5);
            t += 0.5;
        }
        Assert.InRange(t, 299, 301);
    }

    [Theory]
    [InlineData(Season.Summer, 660, 240)]
    [InlineData(Season.Fall, 540, 360)]
    [InlineData(Season.Winter, 390, 510)]
    public void Days_are_long_in_summer_and_nights_long_in_winter(Season season, double day, double night)
    {
        var c = new GameClock { Season = season };
        double t = 0;
        while (!c.IsNight)
        {
            c.Advance(0.5);
            t += 0.5;
        }
        Assert.InRange(t, day - 1, day + 1);
        t = 0;
        while (!c.IsPastPassOut)
        {
            c.Advance(0.5);
            t += 0.5;
        }
        Assert.InRange(t, night - 1, night + 1);
    }

    [Fact]
    public void The_sky_follows_the_season()
    {
        // Spring is the reference; winter dusk at 5:30 looks like a spring evening at 8.
        Assert.Equal(15f, GameClock.ToSolar(15f, Season.Spring), 3);
        Assert.Equal(20f, GameClock.ToSolar(17.5f, Season.Winter), 3);
        Assert.True(GameClock.ToSolar(7f, Season.Winter) < 6.3f);  // still dark at 7 in winter
        Assert.True(GameClock.ToSolar(20.5f, Season.Summer) < 20f); // still light at half past 8 in summer
        Assert.InRange(GameClock.ToSolar(1f, Season.Winter), 0f, 4f);   // and deep night after midnight
    }

    [Fact]
    public void Crafting_needs_the_ingredients_and_the_station()
    {
        var s = GameState.NewGame(9);
        var ev = new List<GameEvent>();
        var hand = new HashSet<Station> { Station.Hand };
        var torch = RecipeDb.All.First(r => r.Output == "torch");
        var bar = RecipeDb.All.First(r => r.Output == "copper_bar");

        Assert.False(s.Craft(torch, hand, ev));
        s.Inventory.Add("wood", 3);
        s.Inventory.Add("fiber", 1);
        int before = s.Inventory.Count("torch");
        Assert.True(s.Craft(torch, hand, ev));
        Assert.Equal(before + 2, s.Inventory.Count("torch"));
        Assert.Equal(2, s.Inventory.Count("wood"));
        Assert.Equal(0, s.Inventory.Count("fiber"));

        s.Inventory.Add("copper_ore", 5);
        s.Inventory.Add("coal", 1);
        Assert.False(s.Craft(bar, hand, ev));
        Assert.True(s.Craft(bar, new HashSet<Station> { Station.Hand, Station.Furnace }, ev));
        Assert.Equal(1, s.Inventory.Count("copper_bar"));
    }

    [Fact]
    public void Cooking_takes_any_fish()
    {
        var s = GameState.NewGame(9);
        var ev = new List<GameEvent>();
        s.Inventory.Add("pike", 1);
        var grill = RecipeDb.All.First(r => r.Output == "grilled_fish");
        Assert.True(s.Craft(grill, new HashSet<Station> { Station.Campfire }, ev));
        Assert.Equal(0, s.Inventory.Count("pike"));
        Assert.Equal(1, s.Inventory.Count("grilled_fish"));
    }

    [Fact]
    public void Torches_already_standing_can_be_picked_up_into_the_torch_slot()
    {
        // Torches aren't placed any more, but ones placed in older worlds still stand.
        var s = GameState.NewGame(10);
        var (x, y) = ClearFarmTile(s);
        var ev = new List<GameEvent>();
        s.World.ObjectAt(x, y) = WorldObject.Placed("torch");
        int torches = s.Inventory.Count("torch");

        Select(s, "pickaxe");
        s.UseSelected(x, y, ev);
        Assert.True(s.World.ObjectAt(x, y).IsEmpty);
        Assert.Equal(torches + 1, s.Inventory.Count("torch"));
    }

    [Fact]
    public void Gates_open_and_close()
    {
        var s = GameState.NewGame(10);
        var (x, y) = ClearFarmTile(s);
        s.World.ObjectAt(x, y) = WorldObject.Placed("gate");
        Assert.True(s.World.IsSolid(x, y));
        Assert.Equal(InteractResult.Handled, s.Interact(x, y, new()));
        Assert.False(s.World.IsSolid(x, y));
    }

    [Fact]
    public void Iron_ore_needs_a_copper_pickaxe()
    {
        var s = GameState.NewGame(11);
        var (x, y) = ClearFarmTile(s);
        s.World.ObjectAt(x, y) = WorldGen.OreRock("iron_ore", new Random(1));
        var ev = new List<GameEvent>();

        Select(s, "pickaxe");
        for (int i = 0; i < 10; i++) s.UseSelected(x, y, ev);
        Assert.Equal(ObjType.Ore, s.World.ObjectAt(x, y).Type);

        s.Inventory.Add("copper_pickaxe", 1);
        Select(s, "copper_pickaxe");
        for (int i = 0; i < 3; i++) s.UseSelected(x, y, ev);
        Assert.True(s.World.ObjectAt(x, y).IsEmpty);
        Assert.True(s.Inventory.Count("iron_ore") >= 1);
    }

    [Fact]
    public void Chests_keep_things_and_must_be_empty_to_move()
    {
        var s = GameState.NewGame(12);
        var (x, y) = ClearFarmTile(s);
        s.World.ObjectAt(x, y) = WorldObject.Placed("chest");
        Assert.Equal(InteractResult.OpenChest, s.Interact(x, y, new()));

        var chest = s.ChestAt(x, y);
        s.Inventory.Add("stone", 20);
        int slot = Array.FindIndex(s.Inventory.Slots, st => st?.Id == "stone");
        Assert.True(Inventory.Transfer(s.Inventory.Slots, slot, chest));
        Assert.Equal(0, s.Inventory.Count("stone"));
        Assert.Equal(20, chest[0]!.Count);

        var ev = new List<GameEvent>();
        Select(s, "axe");
        s.UseSelected(x, y, ev);
        Assert.Equal("chest", s.World.ObjectAt(x, y).Item);
        Assert.Contains(ev, e => e.Kind == Fx.Fail);
    }

    [Fact]
    public void Building_a_house_costs_materials_and_has_a_room_inside()
    {
        var s = GameState.NewGame(13);
        var bp = BlueprintDb.Get(BuildingKind.House);
        var ev = new List<GameEvent>();
        var w = s.Outdoors;
        int bx = w.Farm.X + 10, by = w.Farm.Y + 3;
        for (int y = by; y <= by + bp.H; y++)
            for (int x = bx; x < bx + bp.W; x++)
                w.ObjectAt(x, y) = default;

        Assert.False(s.Build(bp, bx, by, ev));
        s.Gold = 5000;
        s.Inventory.Add("wood", 99);
        s.Inventory.Add("wood", 99);
        s.Inventory.Add("stone", 99);
        Assert.True(s.Build(bp, bx, by, ev));
        Assert.Equal(4000, s.Gold);

        var house = w.BuildingAt(bx, by)!;
        Assert.Equal(InteractResult.Enter, s.Interact(house.Door.X, house.Door.Y, ev));
        s.Enter(house);
        Assert.True(s.World.IsInterior);
        Assert.Equal(InteractResult.Exit, s.Interact(WorldGen.RoomExit(s.World).X, WorldGen.RoomExit(s.World).Y, ev));

        // Beds only go indoors.
        s.Inventory.Add("bed", 1);
        Select(s, "bed");
        var inside = WorldGen.RoomEntry(s.World);
        s.UseSelected(inside.X - 3, inside.Y - 3, ev);
        Assert.Equal("bed", s.World.ObjectAt(inside.X - 3, inside.Y - 3).Item);
        s.GoOutside();
        Assert.Same(w, s.World);
    }

    [Fact]
    public void The_cabin_comes_furnished()
    {
        var s = GameState.NewGame(14);
        s.Enter(s.Outdoors.FindBuilding(BuildingKind.Cabin)!);
        Assert.Contains(s.World.Objects, o => o.Item == "bed");
        Assert.Contains(s.World.Objects, o => o.Item == "wardrobe");
    }

    [Fact]
    public void Clothes_are_bought_once_and_worn()
    {
        var s = GameState.NewGame(15);
        s.Gold = 2000;
        var ev = new List<GameEvent>();
        Assert.True(s.Buy("cloak_red", 1, ev, merchant: true));
        Assert.False(s.Buy("cloak_red", 1, ev, merchant: true));
        Assert.Equal(1400, s.Gold);

        s.Wear("cloak_red", ev);
        Assert.Equal("cloak_red", s.Look.Cloak);
        s.Wear("cloak_red", ev);
        Assert.Equal("", s.Look.Cloak);
        s.Wear("horned_helm", ev); // not owned
        Assert.NotEqual("horned_helm", s.Look.Hat);
    }

    [Fact]
    public void Chickens_lay_eggs_in_the_coop()
    {
        var s = GameState.NewGame(16);
        var coop = new Building(BuildingKind.Coop, 60, 12, 3, 2);
        s.Outdoors.AddBuilding(coop);
        s.Gold = 1000;
        var ev = new List<GameEvent>();
        Assert.True(s.Buy("chick", 1, ev));
        var hen = Assert.Single(s.Animals);
        Assert.Equal(coop.Id, hen.Home);

        for (int d = 0; d < 3; d++)
        {
            s.Pet(hen, ev);
            DayCycle.EndDay(s, false);
        }
        Assert.Contains(coop.Produce, p => p.Id == "egg");
        s.Interact(coop.X, coop.Y, ev);
        Assert.True(s.Inventory.Count("egg") >= 1);
        Assert.Empty(coop.Produce);
    }

    [Fact]
    public void Fish_bite_by_season_and_hour()
    {
        var rng = new Random(3);
        for (int i = 0; i < 200; i++)
        {
            var day = FishDb.Pick(rng, Season.Winter, 10, Weather.Sunny);
            Assert.True(day.Bites(Season.Winter, 10, Weather.Sunny));
            Assert.NotEqual("moonfish", day.Id);
        }
        Assert.Contains(Enumerable.Range(0, 300).Select(_ => FishDb.Pick(rng, Season.Summer, 22, Weather.Sunny).Id), id => id == "moonfish");
    }

    [Fact]
    public void A_merchant_comes_at_least_every_few_days()
    {
        var s = GameState.NewGame(17);
        int longest = 0, gap = 0;
        for (int d = 0; d < 40; d++)
        {
            DayCycle.EndDay(s, false);
            if (s.Merchant == null) longest = Math.Max(longest, ++gap);
            else
            {
                gap = 0;
                Assert.NotEmpty(s.Merchant.Stock);
                Assert.All(s.Merchant.Stock, id => Assert.True(ItemDb.Exists(id)));
            }
        }
        Assert.True(longest <= 3, $"longest wait was {longest} days");
    }

    [Fact]
    public void Everything_is_saved_and_loaded()
    {
        var s = GameState.NewGame(18, "Pine Hollow", new Appearance { Skin = 3, HairStyle = 2, Top = "sweater_cream" });
        var (x, y) = ClearFarmTile(s);
        s.World.ObjectAt(x, y) = WorldObject.Placed("chest");
        s.ChestAt(x, y)[3] = new ItemStack("crystal", 2);
        var coop = new Building(BuildingKind.Coop, 60, 14, 3, 2);
        s.Outdoors.AddBuilding(coop);
        s.Animals.Add(new Animal { Id = 1, Kind = AnimalKind.Chicken, Home = coop.Id, Name = "Pip", Hearts = 4 });
        coop.Produce.Add(new ItemStack("egg", 2));
        s.OwnedClothes.Add("wizard_hat");
        s.Inventory.Slots[30] = new ItemStack("iron_bar", 7);
        s.Clock.Minutes = 21 * 60 + 30;
        var cabin = s.Outdoors.FindBuilding(BuildingKind.Cabin)!;
        s.Enter(cabin);
        s.World.ObjectAt(4, 4) = WorldObject.Placed("floor_lamp");
        s.GoOutside();

        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path, new SavedSpot(cabin.Id, 100, 120));
            var l = SaveSystem.Load(path, out var spot);

            Assert.Equal("Pine Hollow", l.Name);
            Assert.Equal(3, l.Look.Skin);
            Assert.Equal("sweater_cream", l.Look.Top);
            Assert.Contains("wizard_hat", l.OwnedClothes);
            Assert.Equal(21 * 60 + 30, l.Clock.Minutes);
            Assert.Equal(7, l.Inventory.Slots[30]!.Count);
            Assert.Equal(2, l.Outdoors.ChestAt(x, y)[3]!.Count);
            Assert.Equal(s.Outdoors.Level, l.Outdoors.Level);
            var pip = Assert.Single(l.Animals);
            Assert.Equal("Pip", pip.Name);
            Assert.Equal(2, l.Outdoors.BuildingById(coop.Id)!.Produce[0].Count);
            Assert.Equal("floor_lamp", l.Interiors[cabin.Id].ObjectAt(4, 4).Item);
            Assert.Equal(new SavedSpot(cabin.Id, 100, 120), spot);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Old_saves_carry_over_gold_items_and_the_date()
    {
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """
                {"Version":1,"Seed":77,"Year":2,"Season":2,"Day":9,"Gold":4321,"GoatHearts":5,
                 "Slots":[{"Id":"hoe","Count":1},{"Id":"pumpkin","Count":12},null],
                 "Width":80,"Height":34,"Horizon":9,"Ground":"","Watered":""}
                """);
            var l = SaveSystem.Load(path);
            Assert.Equal(4321, l.Gold);
            Assert.Equal(5, l.GoatHearts);
            Assert.Equal(Season.Fall, l.Clock.Season);
            Assert.Equal(9, l.Clock.Day);
            Assert.Equal(2, l.Clock.Year);
            Assert.Equal(12, l.Inventory.Count("pumpkin"));
            Assert.Equal(1, l.Inventory.Count("hoe"));
            Assert.Equal(WorldGen.Width, l.World.Width);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void World_folders_get_safe_names()
    {
        Assert.StartsWith("pine-hollow", Worlds.NewId("Pine Hollow!"));
        Assert.DoesNotContain("/", Worlds.NewId("../../etc"));
        Assert.DoesNotContain(".", Worlds.NewId("../../etc"));
    }
}
