using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

/// <summary>Walls, floors and ornaments to build with.</summary>
public class DecorTests
{
    static readonly string[] Walls = { "stone_wall", "brick_wall", "timber_wall", "hedge" };
    static readonly string[] Floors = { "cobble_floor", "brick_floor", "plank_floor" };

    static (int X, int Y) OpenRow(World w, int length)
    {
        for (int y = w.Farm.Y + 1; y < w.Farm.Y + w.Farm.H - 1; y++)
            for (int x = w.Farm.X; x + length <= w.Farm.X + w.Farm.W; x++)
                if (Enumerable.Range(0, length).All(i => w.GroundAt(x + i, y) == Ground.Grass && w.IsClear(x + i, y)
                    && w.GroundAt(x + i, y + 1) == Ground.Grass && w.IsClear(x + i, y + 1)))
                    return (x, y);
        throw new InvalidOperationException("no open row");
    }

    [Fact]
    public void Decorations_have_their_own_tab_and_every_one_can_be_made()
    {
        Assert.Equal(26 + Furnishings.Placed.Count(), RecipeDb.Decor.Count);
        Assert.All(RecipeDb.Decor, r => Assert.True(r.Def.Place is { Decor: true }));
        Assert.DoesNotContain(RecipeDb.Crafting, r => r.Def.Place is { Decor: true });
        Assert.Contains(RecipeDb.Crafting, r => r.Output == "torch");
        Assert.Equal(RecipeDb.All.Count, RecipeDb.Crafting.Count + RecipeDb.Decor.Count);
        // Bones from skeletons are good for something now.
        Assert.Contains(RecipeDb.Decor, r => r.Needs.Any(n => n.Item == "bone"));
    }

    [Fact]
    public void Walls_join_up_with_their_own_kind()
    {
        var s = GameState.NewGame(301);
        var w = s.World;
        var (x, y) = OpenRow(w, 4);
        for (int i = 0; i < 3; i++) w.ObjectAt(x + i, y) = WorldObject.Placed("stone_wall");
        w.ObjectAt(x + 1, y + 1) = WorldObject.Placed("stone_wall");
        w.ObjectAt(x + 3, y) = WorldObject.Placed("hedge");

        Assert.Equal(2, w.JoinMask(x, y, "stone_wall"));              // east only
        Assert.Equal(2 | 4 | 8, w.JoinMask(x + 1, y, "stone_wall"));  // east, south and west
        Assert.Equal(8, w.JoinMask(x + 2, y, "stone_wall"));          // a hedge to the east doesn't join
        Assert.Equal(1, w.JoinMask(x + 1, y + 1, "stone_wall"));
        Assert.Equal(0, w.JoinMask(x + 3, y, "hedge"));
    }

    [Fact]
    public void Walls_stop_you_floors_do_not()
    {
        foreach (var id in Walls)
        {
            var o = WorldObject.Placed(id);
            Assert.True(World.IsSolidObject(o), id);
            Assert.False(World.IsLowObject(o), $"{id} is too tall to jump");
        }
        foreach (var id in Floors)
        {
            Assert.False(World.IsSolidObject(WorldObject.Placed(id)), id);
            Assert.True(ItemDb.Get(id).Place is { Flat: true, Joins: true });
        }
    }

    [Fact]
    public void Decorations_are_placed_and_picked_up_again()
    {
        var s = GameState.NewGame(302);
        var (x, y) = OpenRow(s.World, 2);
        var ev = new List<GameEvent>();
        s.Inventory.Slots[0] = new ItemStack("owl_statue", 1);
        s.Inventory.Selected = 0;
        s.UseSelected(x, y, ev);
        Assert.Equal("owl_statue", s.World.ObjectAt(x, y).Item);
        Assert.True(s.World.IsSolid(x, y));

        s.Inventory.Slots[0] = new ItemStack("pickaxe", 1);
        s.UseSelected(x, y, ev);
        Assert.True(s.World.ObjectAt(x, y).IsEmpty);
        Assert.Equal(1, s.Inventory.Count("owl_statue"));
    }

    [Fact]
    public void Walls_belong_outside()
    {
        var s = GameState.NewGame(303);
        Assert.All(Walls, id => Assert.Equal(PlaceWhere.Outdoors, ItemDb.Get(id).Place!.Where));
        Assert.All(Floors, id => Assert.Equal(PlaceWhere.Anywhere, ItemDb.Get(id).Place!.Where));
        Assert.True(ItemDb.Get("bone_lantern").Place!.Light > 0);
        Assert.True(ItemDb.Get("shadow_lamp").Place!.Light > 0);
    }
}
