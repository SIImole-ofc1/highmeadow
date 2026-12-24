using Highmeadow.Core;
using Xunit;

namespace Highmeadow.Core.Tests;

public class BiomeSizeTests
{
    static GameState Game(int seed, BiomeSize lands, int grow = 0)
    {
        var s = GameState.NewGame(seed, rules: new WorldRules { Lands = lands });
        for (int i = 0; i < grow; i++)
        {
            s.GrowValleyNear(s.Outdoors.Width - 1);
            s.GrowValleyNear(s.Outdoors.MinX);
        }
        return s;
    }

    /// <summary>How wide the lands are from one border to the next, leaving out home, the first ore hills and the two cut off at the ends.</summary>
    static List<(Biome Land, int Wide)> Lands(World w)
    {
        var all = new List<(Biome, int)>();
        for (int x = w.MinX; x < w.Width;)
        {
            int a = x;
            while (x < w.Width && w.Layout.BiomeAt(x) == w.Layout.BiomeAt(a)) x++;
            if (a > w.MinX && x < w.Width) all.Add((w.Layout.BiomeAt(a), x - a));
        }
        return all;
    }

    [Theory]
    [InlineData(BiomeSize.Small, 1)]
    [InlineData(BiomeSize.Big, 2)]
    [InlineData(BiomeSize.Giant, 4)]
    [InlineData(BiomeSize.Titanic, 8)]
    public void LandsAreThatManyTimesAsWide(BiomeSize size, int times)
    {
        for (int seed = 1; seed <= 3; seed++)
        {
            var w = Game(seed, size, grow: 3 + 2 * times).Outdoors;
            int home = w.Layout.CabinDoorX;
            var lands = Lands(w);
            Assert.True(lands.Count >= 6, $"{size} {seed}: {lands.Count} lands in {w.Span}");
            Assert.All(lands, l => Assert.InRange(l.Wide, 16, 82 * times + 1));
            // (The nearest few are shorter on purpose: only the far ones are measured.)
            var far = Lands(w).Where(l => l.Land is not (Biome.Quarry or Biome.Meadow)).Select(l => l.Wide).OrderDescending().Take(3).ToList();
            Assert.All(far, wide => Assert.True(wide >= 42 * times, $"{size} {seed}: {wide}"));
        }
    }

    [Fact]
    public void SmallIsTheValleyAsItAlwaysWas()
    {
        var a = WorldGen.Create(77);
        var b = WorldGen.Create(77, -1, BiomeSize.Small);
        Assert.Equal(a.Layout.Biomes, b.Layout.Biomes);
        Assert.Equal(BiomeSize.Small, new WorldRules().Lands);
        Assert.Equal(BiomeSize.Small, new WorldLayout().Lands);
    }

    [Theory]
    [InlineData(BiomeSize.Big)]
    [InlineData(BiomeSize.Giant)]
    [InlineData(BiomeSize.Titanic)]
    public void AWideValleyHasAllAFarmerNeeds(BiomeSize size)
    {
        for (int seed = 1; seed <= 12; seed++)
        {
            var s = Game(seed, size);
            var w = s.Outdoors;
            int home = w.Layout.CabinDoorX;
            string at = $"{size} {seed}";
            Assert.True(w.Layout.Villages.Count(v => !v.Home && v.Houses.Count > 1) >= 2, at + ": villages");
            Assert.True(w.Buildings.Any(b => b.Kind == BuildingKind.Crypt), at + ": crypts");
            Assert.True(w.Buildings.Any(b => b.Kind == BuildingKind.Castle), at + ": castles");
            int ore = Enumerable.Range(w.MinX, w.Span).Where(x => Enumerable.Range(0, w.Height).Any(y => w.ObjectAt(x, y).Type == ObjType.Ore)).Select(x => Math.Abs(x - home)).DefaultIfEmpty(9999).Min();
            Assert.True(ore < 150, $"{at}: the first ore is {ore} away");
            Assert.Contains(Enumerable.Range(w.MinX, w.Span), x => w.Layout.BiomeAt(x) == Biome.Quarry);
            // Somewhere to fish that isn't at the world's end.
            int water = Enumerable.Range(w.MinX, w.Span).Where(x => Enumerable.Range(0, w.Height).Count(y => w.GroundAt(x, y) == Ground.Water) >= 3).Select(x => Math.Abs(x - home)).DefaultIfEmpty(9999).Min();
            Assert.True(water < 260, $"{at}: the first water is {water} away");
        }
    }

    [Fact]
    public void EveryWideValleyFindsItsWitchBeforeLong()
    {
        for (int seed = 1; seed <= 12; seed++)
            Assert.True(Game(seed, BiomeSize.Titanic, grow: 2).Outdoors.Buildings.Any(b => b.Kind == BuildingKind.WitchHut), $"seed {seed}");
    }

    [Fact]
    public void AWideLandGoesOnAfterSavingAndLoading()
    {
        var s = Game(5, BiomeSize.Giant, grow: 1);
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal(BiomeSize.Giant, back.Outdoors.Layout.Lands);
        Assert.Equal(BiomeSize.Giant, back.Rules.Lands);
        s.GrowValleyNear(s.Outdoors.Width - 1);
        back.GrowValleyNear(back.Outdoors.Width - 1);
        Assert.Equal(s.Outdoors.Layout.Biomes, back.Outdoors.Layout.Biomes);
    }
}
