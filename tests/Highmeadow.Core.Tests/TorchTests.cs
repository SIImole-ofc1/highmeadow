using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Torches are ordinary things in the bag: set them down where you want light.</summary>
public class TorchTests
{
    [Fact]
    public void A_new_farmer_has_their_torches_in_the_bag()
    {
        var s = GameState.NewGame(11);
        Assert.Null(s.Inventory.Torch);
        Assert.Equal(5, s.Inventory.Count("torch"));
        Assert.Contains(s.Inventory.Slots, st => st?.Id == "torch");
    }

    [Fact]
    public void Torches_go_in_the_bag_like_anything_else()
    {
        var s = GameState.NewGame(12);
        Assert.Equal(0, s.Inventory.Add("torch", 100));
        Assert.Null(s.Inventory.Torch);
        Assert.Equal(105, s.Inventory.Count("torch"));
        Assert.True(s.Inventory.Remove("torch", 100));
        Assert.Equal(5, s.Inventory.Count("torch"));
    }

    [Fact]
    public void Using_a_torch_sets_it_down()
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
    public void An_old_torch_slot_empties_into_the_bag()
    {
        var s = GameState.NewGame(14);
        int had = s.Inventory.Count("torch");
        s.Inventory.TorchSlot[0] = new ItemStack("torch", 7);   // as a world from the torch-slot days would have it
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);
            Assert.Null(l.Inventory.Torch);
            Assert.Equal(had + 7, l.Inventory.Count("torch"));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
