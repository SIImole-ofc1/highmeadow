using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;

namespace Highmeadow.Play;

/// <summary>
/// Everybody's portrait, head and shoulders, with what their years and their trade leave on them: Bruno, Baba Yaga,
/// the travelling merchants, the home village's own folk, everyone who keeps a shop, and every neighbour and
/// traveller in the valley. (<see cref="LiveFace"/> brings one to life.)
/// </summary>
public static class Portraits
{
    /// <summary>Bruno at his seed stall: green felt hat, a big grey beard, braces over his shirt.</summary>
    public static readonly BustLook Bruno = new("bruno", new Appearance { Body = 0, Skin = 1, HairStyle = 0, HairColor = 13, Eyes = 0 }, BustScene.Stall)
    {
        Beard = Beard.Long,
        BeardColor = 0x9C8C7A,
        Age = 2,
        Rosy = true,
        Suspenders = 0x7A3B2E,
        Shirt = new ClothingDef("bruno_shirt", "", ClothingSlot.Top, ClothingDb.Tunic, 0xEDE0C4, 0xC8B898, 0, false, ""),
        OwnHat = new ClothingDef("bruno_hat", "", ClothingSlot.Hat, ClothingDb.AlpineHat, 0x3F6B45, 0xE8D27A, 0, false, ""),
    };

    /// <summary>Baba Yaga by her cauldron, in her starry hat.</summary>
    public static readonly BustLook Witch = new("witch", WitchActor.Look, BustScene.Marsh) { Hooked = true, Age = 2 };

    /// <summary>A travelling merchant in front of their wagon.</summary>
    public static BustLook Merchant(MerchantVisit visit)
    {
        var look = VillagerDb.MerchantLook(visit);
        var known = VillagerDb.MerchantByName(visit.Name);
        int r = visit.LookSeed & 0x7fffffff;
        var b = new BustLook("merchant:" + visit.Name, look, BustScene.Wagon) { Age = Years(known?.Stage ?? LifeStage.Grown) };
        return visit.Name switch
        {
            "Old Tobin" => b with { Beard = Beard.Long, Rosy = true },
            "Garrick Vane" => b with { Beard = Beard.Moustache },
            "Corvin Ashby" => b with { Beard = Beard.Full, Rosy = true },
            "Fennick Roe" => b with { Rosy = true },
            _ when known != null || look.Female => b,
            _ => b with { Beard = (r % 5) switch { 0 => Beard.None, 1 => Beard.Stubble, 2 => Beard.Moustache, 3 => Beard.Short, _ => Beard.Full } },
        };
    }

    static int Years(LifeStage stage) => stage switch { LifeStage.Young => 0, LifeStage.Grown => 1, _ => 2 };

    /// <summary>A villager's portrait: their look, their years, and their shop or a corner of the village behind them.</summary>
    public static BustLook Of(Villager v, Appearance look)
    {
        var folk = VillagerDb.FolkOf(v);
        if (folk?.Key == "bruno") return Bruno;
        if (folk?.Key == "witch") return Witch;
        var b = new BustLook($"v{v.Id}:{v.Folk}:{v.LookSeed}", look, SceneOf(v, folk));
        return folk?.Key switch
        {
            "tobiah" => b with { Beard = Beard.Moustache, Age = 2, Rosy = true },
            "marigold" => b with { Rosy = true },
            "hanne" => b with { Smudge = 1, Apron = 1, Rosy = true },
            "brannock" => b with { Beard = Beard.Full, Apron = 2, Age = 1 },
            "dorran" => b with { Beard = Beard.Short, Smudge = 2, Apron = 3 },
            "aldous" => b with { Beard = Beard.Long, Age = 2 },
            "ysolde" => b with { Scar = true, Age = 1 },
            "ilse" => b with { Scene = BustScene.Evening },
            "vesna" => b with { Scene = BustScene.Lane, Rosy = true },
            _ => Seeded(b, v),
        };
    }

    /// <summary>Someone from the valley: a beard or not, their years, and what their trade leaves on them.</summary>
    static BustLook Seeded(BustLook b, Villager v)
    {
        int r = v.LookSeed & 0x7fffffff;
        var stage = VillagerDb.StageOf(v);
        var beard = b.Look.Female ? Beard.None : stage switch
        {
            LifeStage.Young => (r % 7) switch { 0 or 1 or 2 or 3 => Beard.None, 4 => Beard.Moustache, _ => Beard.Stubble },
            LifeStage.Grown => (r % 7) switch { 0 => Beard.None, 1 => Beard.Stubble, 2 => Beard.Moustache, 3 or 4 => Beard.Short, _ => Beard.Full },
            _ => (r % 7) switch { 0 => Beard.None, 1 or 2 => Beard.Moustache, 3 => Beard.Short, 4 => Beard.Full, _ => Beard.Long },
        };
        return b with
        {
            Beard = beard,
            Age = Years(stage),
            Smudge = v.Role switch { VillagerRole.Baker => 1, VillagerRole.Smith => 2, _ => 0 },
            Apron = v.Role switch { VillagerRole.Baker => 1, VillagerRole.Butcher => 2, VillagerRole.Smith => 3, _ => 0 },
            Rosy = v.Role is VillagerRole.Baker or VillagerRole.Fisher || (r / 21) % 4 == 0,
        };
    }

    static readonly BustScene[] About =
        { BustScene.Village, BustScene.Lane, BustScene.Orchard, BustScene.Kitchen, BustScene.Riverside, BustScene.Barn, BustScene.Evening };

    static BustScene SceneOf(Villager v, FolkDef? folk) => v.Passing ? BustScene.Lane : v.Role switch
    {
        VillagerRole.Elder => BustScene.Hall,
        VillagerRole.Baker => BustScene.Bakery,
        VillagerRole.Smith => BustScene.Smithy,
        VillagerRole.Butcher => BustScene.Butcher,
        VillagerRole.Florist => BustScene.Florist,
        VillagerRole.Fisher => BustScene.Tackle,
        VillagerRole.Trader => BustScene.Store,
        VillagerRole.Seeds => BustScene.Garden,
        VillagerRole.Buyer => BustScene.Market,
        _ => folk != null ? BustScene.Adventurer : About[(int)((uint)Seeds.Mix(v.LookSeed, 3, 71) % About.Length)],
    };
}
