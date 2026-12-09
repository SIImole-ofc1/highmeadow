using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class FarmingTests
{
    static GameState NewState() => GameState.NewGame(1234);

    static (int X, int Y) FindClearGrass(GameState s)
    {
        var w = s.World;
        for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H; y++)
            for (int x = w.Farm.X; x < w.Farm.X + w.Farm.W; x++)
                if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y)) return (x, y);
        throw new InvalidOperationException("no clear grass on the farm");
    }

    static void Select(GameState s, string id)
    {
        for (int i = 0; i < Inventory.Size; i++)
            if (s.Inventory.Slots[i]?.Id == id)
            {
                s.Inventory.Selected = i;
                return;
            }
        throw new InvalidOperationException($"{id} not in bag");
    }

    [Fact]
    public void Hoe_turns_grass_into_soil_and_costs_energy()
    {
        var s = NewState();
        var (x, y) = FindClearGrass(s);
        Select(s, "hoe");
        var ev = new List<GameEvent>();

        Assert.True(s.UseSelected(x, y, ev));

        Assert.Equal(Ground.Tilled, s.World.GroundAt(x, y));
        Assert.Equal(100 - GameState.ToolEnergy, s.Energy);
        Assert.Contains(ev, e => e.Kind == Fx.Till);
    }

    [Fact]
    public void Seeds_only_plant_on_tilled_soil_in_their_season()
    {
        var s = NewState();
        var (x, y) = FindClearGrass(s);
        Select(s, "radish_seeds");
        var ev = new List<GameEvent>();

        s.UseSelected(x, y, ev);
        Assert.Null(s.World.CropAt(x, y));

        s.World.SetGround(x, y, Ground.Tilled);
        s.UseSelected(x, y, ev);
        Assert.Equal("radish", s.World.CropAt(x, y)!.CropId);
        Assert.Equal(14, s.Inventory.Count("radish_seeds"));

        s.Inventory.Add("pumpkin_seeds", 1);
        Select(s, "pumpkin_seeds");
        s.World.SetGround(x + 1, y, Ground.Tilled);
        s.World.ObjectAt(x + 1, y) = default;
        ev.Clear();
        s.UseSelected(x + 1, y, ev);
        Assert.Null(s.World.CropAt(x + 1, y));
        Assert.Contains(ev, e => e.Kind == Fx.Fail && e.Text!.Contains("won't grow"));
    }

    [Fact]
    public void Crops_grow_only_on_watered_days_and_can_be_harvested()
    {
        var s = NewState();
        var p = s.World.Layout.PreTilled;
        int x = p.X, y = p.Y;
        Select(s, "radish_seeds");
        var ev = new List<GameEvent>();
        s.UseSelected(x, y, ev);
        s.Weather = Weather.Sunny;

        // A dry night: no growth.
        DayCycle.EndDay(s, passedOut: false);
        Assert.Equal(0, s.World.CropAt(x, y)!.Stage);
        Assert.Equal(0, s.World.CropAt(x, y)!.DaysInStage);

        // Water for four days: radish is ripe.
        for (int d = 0; d < 4; d++)
        {
            s.World.Watered[s.World.Idx(x, y)] = true;
            DayCycle.EndDay(s, passedOut: false);
        }
        Assert.True(s.World.CropAt(x, y)!.IsMature);

        ev.Clear();
        Assert.Equal(InteractResult.Handled, s.Interact(x, y, ev));
        Assert.Null(s.World.CropAt(x, y));
        Assert.True(s.Inventory.Count("radish") >= 1);
        Assert.Contains(ev, e => e.Kind == Fx.Harvest);
    }

    [Fact]
    public void Regrowing_crops_come_back_after_harvest()
    {
        var crop = new Crop("blueberry");
        for (int i = 0; i < crop.Def.DaysToMature; i++) crop.Grow();
        Assert.True(crop.IsMature);

        crop.ResetForRegrow();
        Assert.False(crop.IsMature);
        for (int i = 0; i < crop.Def.RegrowDays; i++) crop.Grow();
        Assert.True(crop.IsMature);
    }

    [Fact]
    public void Watering_uses_water_and_empty_can_fails()
    {
        var s = NewState();
        var p = s.World.Layout.PreTilled;
        Select(s, "watering_can");
        s.Water = 1;
        var ev = new List<GameEvent>();

        s.UseSelected(p.X, p.Y, ev);
        Assert.True(s.World.IsWatered(p.X, p.Y));
        Assert.Equal(0, s.Water);

        ev.Clear();
        s.UseSelected(p.X + 1, p.Y, ev);
        Assert.False(s.World.IsWatered(p.X + 1, p.Y));
        Assert.Contains(ev, e => e.Kind == Fx.Fail);
    }

    [Fact]
    public void Soil_is_watered_once_and_plain_ground_takes_no_water()
    {
        var s = NewState();
        var p = s.World.Layout.PreTilled;
        Select(s, "watering_can");
        s.Water = 10;
        float energy = s.Energy;
        var ev = new List<GameEvent>();

        s.UseSelected(p.X, p.Y, ev);
        Assert.Equal(9, s.Water);

        // Again on the same soil: already watered, so nothing is poured.
        ev.Clear();
        s.UseSelected(p.X, p.Y, ev);
        Assert.Equal(9, s.Water);
        Assert.Empty(ev);

        // On grass: nothing happens either.
        var (gx, gy) = FindClearGrass(s);
        s.UseSelected(gx, gy, ev);
        Assert.Equal(9, s.Water);
        Assert.False(s.World.IsWatered(gx, gy));
        Assert.Equal(energy - 1, s.Energy);
    }

    [Fact]
    public void Holding_the_can_moves_on_to_the_next_dry_soil_in_reach()
    {
        var s = NewState();
        var p = s.World.Layout.PreTilled;
        var w = s.World;
        int fx = p.X + 2, fy = p.Y + p.H; // standing just below the soil

        // The target itself comes first while it is dry.
        Assert.Equal((p.X, p.Y), s.NextDrySoil(fx, fy, p.X, p.Y));

        // Plant one patch: soil with a crop is watered before bare soil.
        w.Crops[w.Idx(p.X + 4, p.Y)] = new Crop("radish");
        w.Watered[w.Idx(p.X, p.Y)] = true;
        Assert.Equal((p.X + 4, p.Y), s.NextDrySoil(fx, fy, p.X, p.Y));

        // When everything in reach is watered there is nothing left to do.
        for (int y = p.Y; y < p.Y + p.H; y++)
            for (int x = p.X; x < p.X + p.W; x++)
                w.Watered[w.Idx(x, y)] = true;
        Assert.Null(s.NextDrySoil(fx, fy, p.X, p.Y));

        // Soil further than the reach is left alone.
        w.Watered[w.Idx(p.X, p.Y)] = false;
        Assert.Null(s.NextDrySoil(p.X + 10, p.Y, p.X + 10, p.Y));
    }

    [Fact]
    public void Well_refills_the_watering_can()
    {
        var s = NewState();
        var well = s.World.FindBuilding(BuildingKind.Well)!;
        Select(s, "watering_can");
        s.Water = 0;
        var ev = new List<GameEvent>();

        s.UseSelected(well.X, well.Y, ev);

        Assert.Equal(s.CanCapacity, s.Water);
        Assert.Contains(ev, e => e.Kind == Fx.Refill);
    }

    [Fact]
    public void Chopping_a_tree_leaves_a_stump_and_gives_wood()
    {
        var s = NewState();
        var w = s.World;
        var (x, y) = FindClearGrass(s);
        w.ObjectAt(x, y) = WorldObject.Of(ObjType.Pine, 0, 6);
        Select(s, "axe");
        var ev = new List<GameEvent>();

        for (int i = 0; i < 6; i++) s.UseSelected(x, y, ev);

        Assert.Equal(ObjType.Stump, w.ObjectAt(x, y).Type);
        Assert.InRange(s.Inventory.Count("wood"), 5, 7);
        Assert.Contains(ev, e => e.Kind == Fx.TreeFall);

        for (int i = 0; i < 3; i++) s.UseSelected(x, y, ev);
        Assert.True(w.ObjectAt(x, y).IsEmpty);
    }

    [Fact]
    public void Exhausted_farmer_cannot_swing_tools()
    {
        var s = NewState();
        var (x, y) = FindClearGrass(s);
        s.Energy = 0;
        Select(s, "hoe");
        var ev = new List<GameEvent>();

        Assert.False(s.UseSelected(x, y, ev));
        Assert.Equal(Ground.Grass, s.World.GroundAt(x, y));
        Assert.Contains(ev, e => e.Kind == Fx.Fail);
    }

    [Fact]
    public void Eating_restores_energy_up_to_the_max()
    {
        var s = NewState();
        s.Energy = 70;
        Select(s, "hot_cocoa");
        var ev = new List<GameEvent>();

        s.UseSelected(0, 0, ev);

        Assert.Equal(100, s.Energy);
        Assert.Equal(1, s.Inventory.Count("hot_cocoa"));
    }

    [Fact]
    public void Shipping_bin_pays_out_overnight()
    {
        var s = NewState();
        var bin = s.World.FindBuilding(BuildingKind.ShippingBin)!;
        s.Inventory.Add("potato", 3);
        Select(s, "potato");
        var ev = new List<GameEvent>();

        s.Interact(bin.X, bin.Y, ev);
        Assert.Equal(0, s.Inventory.Count("potato"));
        Assert.Equal(240, s.ShippedValue);

        int before = s.Gold;
        var report = DayCycle.EndDay(s, passedOut: false);

        Assert.Equal(240, report.Earned);
        Assert.Equal(before + 240, s.Gold);
        Assert.Empty(s.Shipped);
    }

    [Fact]
    public void Tools_cannot_be_shipped()
    {
        var s = NewState();
        var bin = s.World.FindBuilding(BuildingKind.ShippingBin)!;
        Select(s, "hoe");
        var ev = new List<GameEvent>();

        s.Interact(bin.X, bin.Y, ev);

        Assert.Equal(1, s.Inventory.Count("hoe"));
        Assert.Empty(s.Shipped);
    }

    [Fact]
    public void Passing_out_costs_gold_and_half_energy()
    {
        var s = NewState();
        s.Gold = 1000;
        var report = DayCycle.EndDay(s, passedOut: true);

        Assert.Equal(100, report.GoldLost);
        Assert.Equal(900, s.Gold);
        Assert.Equal(50, s.Energy);
    }

    [Fact]
    public void Shop_sells_seasonal_seeds_and_checks_gold()
    {
        var s = NewState();
        var stock = s.ShopStock();
        Assert.Contains(stock, d => d.Id == "potato_seeds");
        Assert.DoesNotContain(stock, d => d.Id == "pumpkin_seeds");

        var ev = new List<GameEvent>();
        s.Gold = 50;
        Assert.True(s.Buy("potato_seeds", 1, ev));
        Assert.Equal(10, s.Gold);
        Assert.False(s.Buy("potato_seeds", 1, ev));
        Assert.Equal(1, s.Inventory.Count("potato_seeds"));
    }

    [Fact]
    public void Crops_out_of_season_wither_when_the_season_changes()
    {
        var s = NewState();
        var p = s.World.Layout.PreTilled;
        s.World.Crops[s.World.Idx(p.X, p.Y)] = new Crop("radish");
        s.Clock.Day = GameClock.DaysPerSeason;

        var report = DayCycle.EndDay(s, passedOut: false);

        Assert.True(report.NewSeason);
        Assert.Equal(Season.Summer, s.Clock.Season);
        Assert.True(s.World.CropAt(p.X, p.Y)!.Dead);
    }

    [Fact]
    public void Petting_the_goat_builds_friendship_once_a_day()
    {
        var s = NewState();
        var ev = new List<GameEvent>();
        s.PetGoat(ev);
        s.PetGoat(ev);
        Assert.Equal(1, s.GoatHearts);

        s.GoatHearts = 2;
        s.GoatPettedToday = false;
        s.PetGoat(ev);
        Assert.Equal(1, s.Inventory.Count("goat_milk"));
    }
}
