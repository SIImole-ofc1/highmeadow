using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class SixthBatchTests
{
    [Fact]
    public void Tools_swords_and_staves_sell_but_not_cans_or_rods()
    {
        foreach (var id in new[] { "axe", "iron_pickaxe", "iron_sword", "crystal_sword", "fire_staff" })
            Assert.True(ItemDb.Get(id).Sellable && ItemDb.Get(id).SellPrice > 0, id);
        foreach (var id in new[] { "watering_can", "copper_can", "iron_can", "fishing_rod" })
            Assert.False(ItemDb.Get(id).Sellable, id);
        Assert.True(ItemDb.Get("iron_axe").SellPrice > ItemDb.Get("axe").SellPrice);
    }

    [Fact]
    public void A_tool_is_only_shipped_when_asked_twice()
    {
        var s = GameState.NewGame(31);
        var bin = s.World.FindBuilding(BuildingKind.ShippingBin)!;
        s.Inventory.Slots[s.Inventory.Selected] = new ItemStack("iron_axe", 1);
        var ev = new List<GameEvent>();
        s.Interact(bin.X, bin.Y, ev);
        Assert.Empty(s.Shipped);
        s.Interact(bin.X, bin.Y, ev);
        Assert.Contains(s.Shipped, st => st.Id == "iron_axe");
    }

    [Fact]
    public void A_torch_from_the_torch_slot_can_be_set_down()
    {
        var s = GameState.NewGame(32);
        var door = s.World.Layout.CabinDoorFront;
        int x = door.X + 3, y = door.Y + 2;
        s.World.SetGround(x, y, Ground.Grass);
        s.World.ObjectAt(x, y) = default;
        int before = s.Inventory.Torch!.Count;
        Assert.True(s.PlaceTorch(x, y, new List<GameEvent>()));
        Assert.True(s.World.HasPlaced(x, y, "torch"));
        Assert.Equal(before - 1, s.Inventory.Torch?.Count ?? 0);
    }

    [Fact]
    public void Shops_open_at_eight()
    {
        Assert.Equal(8 * 60, GameState.StallOpens);
        Assert.Equal(8 * 60, MerchantVisit.Arrives);
    }

    [Fact]
    public void Nothing_is_shot_or_thrown_through_a_wall()
    {
        var w = new World(10, 5, 0);
        for (int i = 0; i < w.Ground.Length; i++) w.Ground[i] = Ground.Floor;
        for (int y = 0; y < 5; y++) w.SetGround(5, y, Ground.Wall);
        Assert.False(Physics.ClearShot(w, 24, 40, 140, 40));
        Assert.False(Physics.ClearShot(w, 24, 40, 140, 40, lobbed: true));
        Assert.True(Physics.ClearShot(w, 24, 40, 70, 40));
        // Water doesn't stop an arrow.
        w.SetGround(5, 2, Ground.Water);
        Assert.True(Physics.ClearShot(w, 24, 40, 140, 40));
    }
}
