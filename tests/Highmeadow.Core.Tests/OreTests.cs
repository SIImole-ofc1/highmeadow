using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Ores grow back, so mining never runs dry.</summary>
public class OreTests
{
    static (int X, int Y) FindOre(World w)
    {
        for (int x = w.MinX; x < w.Width; x++)
            for (int y = w.Horizon + 1; y < w.Height; y++)
                if (w.ObjectAt(x, y).Type == ObjType.Ore && WorldGen.IsQuarryTile(w, x, y)) return (x, y);
        throw new InvalidOperationException("no ore in the highlands");
    }

    static void Mine(GameState s, int x, int y)
    {
        s.Inventory.Slots[0] = new ItemStack("mithril_pickaxe", 1);
        s.Inventory.Selected = 0;
        s.Energy = s.MaxEnergy;
        var ev = new List<GameEvent>();
        for (int i = 0; i < 20 && !s.World.ObjectAt(x, y).IsEmpty; i++) s.UseSelected(x, y, ev);
    }

    [Fact]
    public void A_mined_vein_grows_back_where_it_was()
    {
        var s = GameState.NewGame(77);
        var (x, y) = FindOre(s.World);
        string ore = s.World.ObjectAt(x, y).Item!;
        Mine(s, x, y);
        Assert.True(s.World.ObjectAt(x, y).IsEmpty);
        Assert.Single(s.World.OreBeds);

        for (int night = 0; night < WorldGen.OreRegrowDays(ore); night++)
        {
            Assert.NotEqual(ObjType.Ore, s.World.ObjectAt(x, y).Type);
            DayCycle.EndDay(s, false);
        }
        Assert.Equal(ObjType.Ore, s.World.ObjectAt(x, y).Type);
        Assert.Equal(ore, s.World.ObjectAt(x, y).Item);
        Assert.Empty(s.World.OreBeds);
    }

    [Fact]
    public void Mined_veins_are_saved()
    {
        var s = GameState.NewGame(78);
        var (x, y) = FindOre(s.World);
        Mine(s, x, y);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        var bed = Assert.Single(back.Outdoors.OreBeds);
        Assert.Equal((x, y), (bed.X, bed.Y));
    }

    [Fact]
    public void Stripped_highlands_fill_up_again()
    {
        var s = GameState.NewGame(79);
        var w = s.World;
        int Ores() => w.Objects.Count(o => o.Type == ObjType.Ore);
        int before = Ores();
        // Mined out long ago, before veins were remembered.
        for (int i = 0; i < w.Objects.Length; i++)
            if (w.Objects[i].Type == ObjType.Ore) w.Objects[i] = default;
        Assert.Equal(0, Ores());

        for (int night = 0; night < 7; night++) DayCycle.EndDay(s, false);
        int after = Ores();
        Assert.True(after >= 10, $"only {after} ores after a week");
        Assert.True(after <= before * 2, $"{after} ores is far more than the {before} it started with");
    }
}
