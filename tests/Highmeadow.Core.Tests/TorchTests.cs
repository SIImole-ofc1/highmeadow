using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The torch box: torches carried in the other hand. They can still be set down anywhere.</summary>
public class TorchTests
{
    [Fact]
    public void A_new_farmer_has_their_torches_in_the_torch_box()
    {
        var s = GameState.NewGame(12);
        Assert.Equal(5, s.Inventory.Torch?.Count);
        Assert.DoesNotContain(s.Inventory.Slots, st => st?.Id == "torch");
    }

    [Fact]
    public void Torches_fill_the_torch_box_first_then_the_bag()
    {
        var s = GameState.NewGame(12);
        Assert.Equal(0, s.Inventory.Add("torch", 100));
        Assert.Equal(Inventory.MaxStack, s.Inventory.Torch!.Count);
        Assert.Equal(105, s.Inventory.Count("torch"));
        Assert.True(s.Inventory.Remove("torch", 100));    // the bag's go first, then the box's
        Assert.Equal(5, s.Inventory.Torch!.Count);
    }

    [Fact]
    public void Using_a_torch_from_the_hotbar_sets_it_down()
    {
        var s = GameState.NewGame(13);
        var w = s.World;
        int slot = Array.FindIndex(s.Inventory.Slots, 0, Inventory.HotbarSize, st => st == null);
        s.Inventory.Slots[slot] = new ItemStack("torch", 3);
        s.Inventory.Selected = slot;
        var door = s.World.Layout.CabinDoorFront;
        int x = door.X + 3, y = door.Y + 2;
        w.SetGround(x, y, Ground.Grass);
        w.ObjectAt(x, y) = default;
        var ev = new List<GameEvent>();
        s.UseSelected(x, y, ev);
        Assert.True(w.HasPlaced(x, y, "torch"));
        Assert.Equal(2, s.Inventory.Slots[slot]!.Count);
    }

    [Fact]
    public void G_sets_torches_down_from_the_box_first()
    {
        var s = GameState.NewGame(13);
        var w = s.World;
        var door = s.World.Layout.CabinDoorFront;
        int x = door.X + 3, y = door.Y + 2;
        w.SetGround(x, y, Ground.Grass);
        w.ObjectAt(x, y) = default;
        Assert.True(s.PlaceTorch(x, y, new List<GameEvent>()));
        Assert.True(w.HasPlaced(x, y, "torch"));
        Assert.Equal(4, s.Inventory.Torch!.Count);
    }

    [Fact]
    public void The_torch_box_is_saved()
    {
        var s = GameState.NewGame(14);
        s.Inventory.TorchSlot[0] = new ItemStack("torch", 7);
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            Assert.Equal(7, SaveSystem.Load(path).Inventory.Torch?.Count);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Worlds_from_the_days_without_the_box_move_their_torches_into_it_once()
    {
        var s = GameState.NewGame(14);
        s.Inventory.TorchSlot[0] = null;
        s.Inventory.Slots[20] = new ItemStack("torch", 7);   // as 1.0.69 to 1.0.73 would have it
        s.Counters.Remove("torchbox");
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);
            Assert.Equal(7, l.Inventory.Torch?.Count);
            Assert.Null(l.Inventory.Slots[20]);
            // Later loads leave torches that were put back in the bag alone.
            l.Inventory.Slots[3] = new ItemStack("torch", 2);
            SaveSystem.Save(l, path);
            Assert.Equal(2, SaveSystem.Load(path).Inventory.Slots[3]?.Count);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
