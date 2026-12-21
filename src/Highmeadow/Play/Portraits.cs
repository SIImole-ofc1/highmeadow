using Highmeadow.Art;
using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Highmeadow.Play;

/// <summary>
/// Who has a portrait, and what it shows. The valley's named people (Bruno, Baba Yaga, the travelling merchants,
/// everyone who keeps a shop or the land records, and the home village's own folk) are drawn head and shoulders,
/// with what their trade leaves on them; the rest of the villagers keep their little figure.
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
    public static BustLook Witch => new("witch", WitchActor.Look, BustScene.Marsh) { Hooked = true, Age = 2 };

    /// <summary>A travelling merchant, from their look.</summary>
    public static BustLook Merchant(Appearance look, int seed)
    {
        int r = seed & 0x7fffffff;
        return new BustLook($"merchant{r}", look, BustScene.Wagon)
        {
            Beard = look.Female ? Beard.None : (r % 5) switch { 0 => Beard.None, 1 => Beard.Stubble, 2 => Beard.Moustache, 3 => Beard.Short, _ => Beard.Full },
            Age = (r / 5) % 3 == 0 ? 1 : 0,
            Rosy = (r / 15) % 3 == 0,
        };
    }

    /// <summary>A villager's portrait, or null for a neighbour with no trade (they keep their little figure).</summary>
    public static BustLook? Of(Villager v, Appearance look)
    {
        var folk = VillagerDb.FolkOf(v);
        if (folk == null && v.Role == VillagerRole.Neighbor) return null;
        var b = new BustLook($"v{v.Id}:{v.Folk}", look, SceneOf(v.Role, folk));
        return folk?.Key switch
        {
            "tobiah" => b with { Beard = Beard.Moustache, Age = 2, Rosy = true },
            "marigold" => b with { Rosy = true },
            "hanne" => b with { Smudge = 1, Apron = 1, Rosy = true },
            "brannock" => b with { Beard = Beard.Full, Apron = 2, Age = 1 },
            "dorran" => b with { Beard = Beard.Short, Smudge = 2, Apron = 3 },
            "aldous" => b with { Beard = Beard.Long, Age = 2 },
            "ysolde" => b with { Scar = true, Age = 1 },
            _ => Seeded(b, v),
        };
    }

    /// <summary>Someone from another village: a beard or not, their years, and what their trade leaves on them.</summary>
    static BustLook Seeded(BustLook b, Villager v)
    {
        int r = v.LookSeed & 0x7fffffff;
        var beard = b.Look.Female ? Beard.None : (r % 7) switch
        {
            0 or 1 => Beard.None,
            2 => Beard.Stubble,
            3 => Beard.Moustache,
            4 => Beard.Short,
            5 => Beard.Full,
            _ => v.Role == VillagerRole.Elder ? Beard.Long : Beard.Moustache,
        };
        return b with
        {
            Beard = beard,
            Age = v.Role == VillagerRole.Elder ? 2 : (r / 7) % 3 == 0 ? 1 : 0,
            Smudge = v.Role switch { VillagerRole.Baker => 1, VillagerRole.Smith => 2, _ => 0 },
            Apron = v.Role switch { VillagerRole.Baker => 1, VillagerRole.Butcher => 2, VillagerRole.Smith => 3, _ => 0 },
            Rosy = v.Role is VillagerRole.Baker or VillagerRole.Fisher || (r / 21) % 4 == 0,
        };
    }

    static BustScene SceneOf(VillagerRole role, FolkDef? folk) => role switch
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
        _ => folk != null ? BustScene.Adventurer : BustScene.Village,
    };

    /// <summary>
    /// Draws a portrait centred in a frame: where they work behind them, then them, breathing slowly, blinking,
    /// and moving their mouth while their words are coming out.
    /// </summary>
    public static void Draw(SpriteBatch sb, Rectangle frame, BustLook b, float time, bool talking, float alpha = 1)
    {
        var at = new Rectangle(frame.X + (frame.Width - Sprites.BustW) / 2, frame.Y + (frame.Height - Sprites.BustH) / 2, Sprites.BustW, Sprites.BustH);
        sb.Draw(Sprites.BustBackdrop(b.Scene), at, Color.White * alpha);
        bool blink = time % 4f > 3.86f;
        int f = blink ? 1 : talking && (int)(time * 7) % 2 == 0 ? 2 : 0;
        int bob = time % 3.4f > 1.7f ? 1 : 0;
        sb.Draw(Sprites.Bust(b), new Rectangle(at.X, at.Y + bob, Sprites.BustW, Sprites.BustH - bob),
            new Rectangle(f * Sprites.BustW, 0, Sprites.BustW, Sprites.BustH - bob), Color.White * alpha);
    }
}
