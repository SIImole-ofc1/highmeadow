using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>The torch slot: torches are carried in the other hand, not planted in the ground.</summary>
public class TorchTests
{
    [Fact]
    public void A_new_farmer_has_their_torches_in_the_torch_slot()
    {
        var s = GameState.NewGame(11);
        Assert.Equal(5, s.Inventory.Torch?.Count);
        Assert.DoesNotContain(s.Inventory.Slots, st => st?.Id == "torch");
        Assert.Equal(5, s.Inventory.Count("torch"));
    }

    [Fact]
    public void Torches_fill_the_torch_slot_first_then_the_bag()
    {
        var s = GameState.NewGame(12);
        Assert.Equal(0, s.Inventory.Add("torch", 100));
        Assert.Equal(99, s.Inventory.Torch!.Count);
        Assert.Equal(6, s.Inventory.Slots.Where(st => st?.Id == "torch").Sum(st => st!.Count));
        Assert.True(s.Inventory.Remove("torch", 100));    // the bag's go first, then the slot's
        Assert.Equal(5, s.Inventory.Torch!.Count);
    }

    [Fact]
    public void Using_a_torch_stows_it_instead_of_placing_it()
    {
        var s = GameState.NewGame(13);
        var w = s.World;
        int slot = Array.FindIndex(s.Inventory.Slots, 0, Inventory.HotbarSize, st => st == null);
        s.Inventory.Slots[slot] = new ItemStack("torch", 3);
        s.Inventory.Selected = slot;
        var (x, y) = (s.Outdoors.Layout.CabinDoorX + 2, s.Outdoors.Layout.CabinDoorY + 2);
        var ev = new List<GameEvent>();
        s.UseSelected(x, y, ev);
        Assert.Null(s.Inventory.Slots[slot]);
        Assert.Equal(8, s.Inventory.Torch!.Count);
        Assert.Contains(ev, e => e.Kind == Fx.Stow);
        Assert.NotEqual("torch", w.ObjectAt(x, y).Item);
    }

    [Fact]
    public void The_torch_slot_is_saved_and_old_bags_hand_their_torches_over()
    {
        var s = GameState.NewGame(14);
        s.Inventory.TorchSlot[0] = null;
        s.Inventory.Slots[20] = new ItemStack("torch", 7);   // as an older world would have it
        var path = Path.Combine(Path.GetTempPath(), $"highmeadow-test-{Guid.NewGuid():N}.json");
        try
        {
            SaveSystem.Save(s, path);
            var l = SaveSystem.Load(path);
            Assert.Equal(7, l.Inventory.Torch?.Count);
            Assert.Null(l.Inventory.Slots[20]);
            SaveSystem.Save(l, path);
            Assert.Equal(7, SaveSystem.Load(path).Inventory.Torch?.Count);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
