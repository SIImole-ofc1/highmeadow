using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class BedTests
{
    [Fact]
    public void There_are_sixteen_and_each_can_be_made_and_slept_in()
    {
        Assert.Equal(16, Beds.All.Count);
        Assert.Equal(16, Beds.All.Select(b => b.Name).Distinct().Count());
        Assert.Single(Beds.All, b => b.Price == 0);
        foreach (var bed in Beds.All)
        {
            Assert.True(Beds.Is(bed.Id) && ItemDb.Get(bed.Id).Name == bed.Name, bed.Id);
            Assert.Contains(RecipeDb.Decor, r => r.Output == bed.Id);
        }
        Assert.False(Beds.Is(null) || Beds.Is("home_bed") || Beds.Is("chest"));
    }

    [Fact]
    public void One_from_the_board_is_paid_for_once_and_the_farms_from_then_on()
    {
        var s = GameState.NewGame(42);
        var cabin = s.Outdoors.FindBuilding(BuildingKind.Cabin)!;
        var room = s.InteriorOf(cabin);
        var at = Assert.Single(Beds.In(room, cabin.Kind));
        var dear = Beds.All.First(b => b.Id == "bed_moon");
        s.Gold = dear.Price - 1;
        Assert.False(Beds.Change(s, room, cabin.Kind, null, dear.Id));
        Assert.Equal((dear.Price - 1, Beds.Plain), (s.Gold, room.ObjectAt(at.X, at.Y).Item));
        s.Gold = dear.Price + 5;
        Assert.True(Beds.Change(s, room, cabin.Kind, null, dear.Id));
        Assert.Equal((5, "bed_moon"), (s.Gold, room.ObjectAt(at.X, at.Y).Item));
        // Back to the old one and to the new one again, for nothing; and it's all still so after a night's save.
        Assert.True(Beds.Change(s, room, cabin.Kind, null, Beds.Plain));
        var again = SaveSystem.FromData(SaveSystem.ToData(s));
        cabin = again.Outdoors.FindBuilding(BuildingKind.Cabin)!;
        room = again.InteriorOf(cabin);
        Assert.True(Beds.Owned(again, dear) && Beds.Change(again, room, cabin.Kind, null, dear.Id));
        Assert.Equal((5, "bed_moon"), (again.Gold, room.ObjectAt(at.X, at.Y).Item));
        Assert.Equal(at, Assert.Single(Beds.In(room, cabin.Kind)));
    }
}
