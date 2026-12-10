using System.Text.Json.Nodes;
using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Waystones: the home stone, placing and taking them, names, stars, and saving.</summary>
public class WaystoneTests
{
    static (int X, int Y) FreeTileNear(GameState s, int x, int y)
    {
        var w = s.Outdoors;
        for (int r = 1; r < 30; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int tx = x + dx, ty = y + dy;
                    if (w.InBounds(tx, ty) && w.GroundAt(tx, ty) == Ground.Grass && w.IsClear(tx, ty) && !w.IsSolid(tx, ty + 1)
                        && s.CantPlace(ItemDb.Get(Waystones.Id), tx, ty) == null)
                        return (tx, ty);
                }
        throw new InvalidOperationException("no free tile");
    }

    static string SavePath() => Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");

    [Fact]
    public void A_new_world_has_a_starred_home_stone_by_the_cabin()
    {
        var s = GameState.NewGame(1234);
        var home = Assert.Single(s.Waystones);
        Assert.Equal("Home", home.Name);
        Assert.True(home.Starred);
        var door = s.Outdoors.Layout.CabinDoorFront;
        Assert.InRange(Math.Abs(home.X - door.X), 1, 6);
        Assert.Equal(Waystones.Id, s.Outdoors.ObjectAt(home.X, home.Y).Item);
        var (lx, ly) = Waystones.Landing(s.Outdoors, home);
        Assert.False(s.Outdoors.IsSolid(lx, ly));
    }

    [Fact]
    public void Placing_a_stone_names_it_after_the_place_and_picking_it_up_takes_it_off_the_list()
    {
        var s = GameState.NewGame(1234);
        var village = s.Outdoors.Layout.Villages.First();
        var (x, y) = FreeTileNear(s, village.X, village.Y);
        s.Inventory.Slots[s.Inventory.Selected] = new ItemStack(Waystones.Id, 1);
        var ev = new List<GameEvent>();
        s.UseSelected(x, y, ev);
        var placed = Waystones.At(s, x, y);
        Assert.NotNull(placed);
        Assert.Equal(village.Name, placed!.Name);
        Assert.Equal(InteractResult.OpenWaystones, s.Interact(x, y, ev));

        // A second stone in the same village gets a number.
        var (x2, y2) = FreeTileNear(s, x + 2, y);
        s.Inventory.Slots[s.Inventory.Selected] = new ItemStack(Waystones.Id, 1);
        s.UseSelected(x2, y2, ev);
        Assert.Equal(village.Name + " 2", Waystones.At(s, x2, y2)!.Name);

        Assert.True(s.RemoveWaystone(placed, ev));
        Assert.Null(Waystones.At(s, x, y));
        Assert.True(s.Outdoors.ObjectAt(x, y).IsEmpty);
        Assert.Equal(1, s.Inventory.Count(Waystones.Id));
    }

    [Fact]
    public void Starred_stones_come_first_then_west_to_east()
    {
        var s = GameState.NewGame(1234);
        s.Waystones.Clear();
        s.Waystones.Add(new Waystone { X = 300, Y = 10, Name = "East" });
        s.Waystones.Add(new Waystone { X = 20, Y = 10, Name = "West" });
        s.Waystones.Add(new Waystone { X = 500, Y = 10, Name = "Far", Starred = true });
        Assert.Equal(new[] { "Far", "West", "East" }, Waystones.Ordered(s).Select(w => w.Name));
    }

    [Fact]
    public void Names_are_trimmed_and_an_empty_name_goes_back_to_the_place()
    {
        var s = GameState.NewGame(1234);
        var home = s.Waystones[0];
        Assert.Equal("Sunny hill", Waystones.CleanName(s, home, "  Sunny hill  "));
        Assert.Equal(Waystones.MaxName, Waystones.CleanName(s, home, new string('a', 40)).Length);
        Assert.Equal("Home", Waystones.CleanName(s, home, "   "));
    }

    [Fact]
    public void Names_and_stars_are_saved()
    {
        var s = GameState.NewGame(1234);
        s.Waystones[0].Name = "Hearth";
        s.Waystones[0].Starred = false;
        var path = SavePath();
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);
            var home = Assert.Single(l.Waystones);
            Assert.Equal("Hearth", home.Name);
            Assert.False(home.Starred);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void A_world_saved_before_waystones_gets_its_home_stone()
    {
        var s = GameState.NewGame(1234);
        var home = s.Waystones[0];
        s.Outdoors.ObjectAt(home.X, home.Y) = default;
        s.Waystones.Clear();
        var path = SavePath();
        try
        {
            SaveSystem.Save(s, path);
            var json = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
            Assert.True(json.Remove("Waystones"));
            File.WriteAllText(path, json.ToJsonString());
            var l = SaveSystem.Load(path);
            var stone = Assert.Single(l.Waystones);
            Assert.Equal("Home", stone.Name);
            Assert.Equal(Waystones.Id, l.Outdoors.ObjectAt(stone.X, stone.Y).Item);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
