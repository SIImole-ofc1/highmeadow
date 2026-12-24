using Highmeadow.Core;

namespace Highmeadow.Core.Tests;

public class HowOftenTests
{
    static World Grown(int seed, Often often)
    {
        var s = GameState.NewGame(seed, rules: new WorldRules { Villages = often, Castles = often, Crypts = often, Witches = often });
        for (int i = 0; i < 3; i++)
        {
            s.GrowValleyNear(s.Outdoors.Width - 1);
            s.GrowValleyNear(s.Outdoors.MinX);
        }
        return s.Outdoors;
    }

    static int Count(World w, BuildingKind kind) => w.Buildings.Count(b => b.Kind == kind);

    [Fact]
    public void FewerIsFewer()
    {
        var kinds = new[] { BuildingKind.Castle, BuildingKind.Crypt, BuildingKind.WitchHut };
        var sums = new Dictionary<Often, int[]>();
        foreach (var often in Enum.GetValues<Often>())
        {
            var all = new int[4];
            foreach (int seed in new[] { 7, 42, 1234 })
            {
                var w = Grown(seed, often);
                for (int k = 0; k < 3; k++)
                {
                    int n = Count(w, kinds[k]);
                    Assert.True(n >= 1, $"{often} {seed}: no {kinds[k]}");
                    all[k] += n;
                }
                int villages = w.Layout.Villages.Count(v => v.Houses.Count > 1);
                Assert.True(villages >= 1);
                all[3] += villages;
            }
            sums[often] = all;
        }
        for (int k = 0; k < 4; k++)
        {
            Assert.True(sums[Often.Big][k] > sums[Often.Medium][k], $"{k}: {sums[Often.Big][k]} {sums[Often.Medium][k]}");
            Assert.True(sums[Often.Medium][k] >= sums[Often.Small][k], $"{k}: {sums[Often.Medium][k]} {sums[Often.Small][k]}");
        }
    }

    [Fact]
    public void ItsKeptWithTheWorld()
    {
        var s = GameState.NewGame(5, rules: new WorldRules { Villages = Often.Small, Castles = Often.Medium });
        var back = SaveSystem.FromData(SaveSystem.ToData(s));
        Assert.Equal((Often.Small, Often.Medium, Often.Big), (back.Outdoors.Layout.VillagesOften, back.Outdoors.Layout.CastlesOften, back.Outdoors.Layout.CryptsOften));
    }

    [Fact]
    public void WithoutAChoiceAWorldIsAsItAlwaysWas()
    {
        var rules = new WorldRules();
        Assert.Equal((Often.Big, Often.Big, Often.Big, Often.Big), (rules.Villages, rules.Castles, rules.Crypts, rules.Witches));
    }
}
