using Highmeadow.Core;
using Xunit;

namespace Highmeadow.Core.Tests;

public class BiomeTests
{
    static IEnumerable<World> Valleys() => Enumerable.Range(1, 12).Select(seed => WorldGen.Create(seed * 31));

    static int Columns(World w, Biome b) => Enumerable.Range(w.Layout.Start, w.Layout.Biomes.Length).Count(x => w.Layout.BiomeAt(x) == b);

    [Fact]
    public void TheNewLandsTurnUpAcrossValleys()
    {
        var worlds = Valleys().ToList();
        foreach (var b in new[] { Biome.Marsh, Biome.MapleWood, Biome.BlossomGrove })
            Assert.True(worlds.Any(w => Columns(w, b) > 20), $"no {b} in twelve valleys");
    }

    [Fact]
    public void EachNewLandGrowsItsOwnTrees()
    {
        foreach (var w in Valleys())
            for (int y = w.Horizon + 1; y < w.Height; y++)
                for (int x = w.MinX; x < w.Width; x++)
                {
                    var o = w.ObjectAt(x, y);
                    if (o.Type == ObjType.Oak && o.Variant >= WorldGen.WillowVariant) Assert.Equal(Biome.Marsh, w.Layout.BiomeAt(x));
                    else if (o.Type == ObjType.Oak && o.Variant >= WorldGen.MapleVariant) Assert.Equal(Biome.MapleWood, w.Layout.BiomeAt(x));
                    else if (o.Type == ObjType.Birch && o.Variant >= WorldGen.CherryVariant) Assert.Equal(Biome.BlossomGrove, w.Layout.BiomeAt(x));
                }
    }

    [Fact]
    public void SeedlingsComeUpAsTheLandsOwnTrees()
    {
        var rng = new Random(3);
        Assert.Contains(Enumerable.Range(0, 30).Select(_ => WorldGen.TreeFor(Biome.MapleWood, rng)), o => o.Type == ObjType.Oak && o.Variant is >= 3 and < 6);
        Assert.Contains(Enumerable.Range(0, 30).Select(_ => WorldGen.TreeFor(Biome.BlossomGrove, rng)), o => o.Type == ObjType.Birch && o.Variant >= 3);
        Assert.Contains(Enumerable.Range(0, 30).Select(_ => WorldGen.TreeFor(Biome.Marsh, rng)), o => o.Type == ObjType.Oak && o.Variant >= 6);
    }

    [Fact]
    public void AMarshIsFullOfLittlePonds()
    {
        int water = 0, cols = 0;
        foreach (var w in Valleys())
            for (int x = w.MinX; x < w.Width; x++)
            {
                if (w.Layout.BiomeAt(x) != Biome.Marsh) continue;
                cols++;
                for (int y = w.Horizon + 1; y < w.Height; y++)
                    if (w.GroundAt(x, y) == Ground.Water) water++;
            }
        Assert.True(cols > 0);
        Assert.True(water / (float)cols > 0.8f, $"only {water} water tiles over {cols} marsh columns");
    }

    static (int X, int Y) FindClearGrass(GameState s)
    {
        var w = s.World;
        for (int y = w.Farm.Y; y < w.Farm.Y + w.Farm.H; y++)
            for (int x = w.Farm.X; x < w.Farm.X + w.Farm.W; x++)
                if (w.GroundAt(x, y) == Ground.Grass && w.IsClear(x, y)) return (x, y);
        throw new InvalidOperationException("no clear grass on the farm");
    }

    [Fact]
    public void FellingAMapleSaysWhichKindFell()
    {
        var s = GameState.NewGame(1234);
        var w = s.World;
        var (x, y) = FindClearGrass(s);
        w.ObjectAt(x, y) = WorldObject.Of(ObjType.Oak, WorldGen.MapleVariant + 1, 1);
        for (int i = 0; i < Inventory.Size; i++)
            if (s.Inventory.Slots[i]?.Id == "axe") s.Inventory.Selected = i;
        var ev = new List<GameEvent>();
        for (int i = 0; i < 8 && w.ObjectAt(x, y).Type == ObjType.Oak; i++) s.UseSelected(x, y, ev);
        var fall = ev.Single(e => e.Kind == Fx.TreeFall);
        Assert.Equal((int)ObjType.Oak, fall.Amount & 0xFF);
        Assert.Equal(WorldGen.MapleVariant + 1, fall.Amount >> 8);
    }
}
