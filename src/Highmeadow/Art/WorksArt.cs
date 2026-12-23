using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>What the village puts up with the farmer's gold (see <see cref="VillageWorks"/>): the flags over the market, and the statue.</summary>
public static partial class Sprites
{
    /// <summary>The flags between the market's two lamp posts, five tiles apart.</summary>
    public static Sprite MarketFlags = null!;
    public const int StatueW = 20, StatueH = 40;

    static readonly Color[] Gilt = { Hex(0x4A2A10), Hex(0x7E4C16), Hex(0xB5781F), Hex(0xE0A630), Hex(0xF8CF5C), Hex(0xFFF1B4) };

    static void BuildWorks()
    {
        MarketFlags = Bake(MakeMarketFlags(), "market_flags");
        Placed[VillageWorks.StatueItem] = new[] { Bake(MakeStatue(new Appearance()), "placed_hero_statue") };
    }

    static Canvas MakeMarketFlags()
    {
        const int W = 81;
        var c = new Canvas(W, 20);
        var cols = new[] { Hex(0xC8463A), Hex(0xF4E8CC), Hex(0x3F7FB4), Hex(0xF2C14E), Hex(0x4E9A4A) };
        for (int x = 0; x < W; x++)
        {
            float t = x / (W - 1f);
            int y = (int)MathF.Round(8 * 4 * t * (1 - t));
            c.Set(x, y, Hex(0x4A3428));
            int f = (x - 2) % 8;
            if (x < 2 || f > 6) continue;
            var col = cols[(x - 2) / 8 % cols.Length];
            int tall = 9 - 2 * Math.Abs(f - 3);
            for (int i = 1; i <= tall; i++) c.Set(x, y + i, i == 1 ? col.Mul(0.8f) : f >= 4 || i == tall ? col.Mul(0.82f) : col);
        }
        return c;
    }

    /// <summary>
    /// A farmer in gold, arms in the air, on a block of pale stone with a plate on it. It touches nothing shared, so it can
    /// be painted on a worker thread.
    /// </summary>
    public static Canvas MakeStatue(Appearance look)
    {
        var c = new Canvas(StatueW, StatueH);
        // The block: a step, the stone, and a ledge the farmer stands on.
        Color edge = Hex(0x4C4650), dark = Hex(0x8C8590), mid = Hex(0xB4AEB4), light = Hex(0xD8D3D2), hi = Hex(0xF2EEE8);
        void Slab(int x0, int x1, int y0, int y1)
        {
            c.Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1, mid);
            c.HLine(x0, x1, y0, hi);
            c.VLine(x0, y0, y1, light);
            c.VLine(x1, y0, y1, dark);
            c.HLine(x0, x1, y1, dark);
        }
        Slab(1, 18, 37, 39);
        Slab(3, 16, 29, 36);
        Slab(2, 17, 27, 29);
        c.Rect(6, 32, 8, 3, Gilt[2]);
        c.HLine(6, 13, 32, Gilt[4]);
        c.HLine(7, 12, 33, Gilt[1]);
        var man = PaintFarmer(look, 0, PoseCheerA);
        int foot = 0;
        for (int y = 0; y < man.H; y++)
            for (int x = 0; x < man.W; x++)
                if (man.Get(x, y).A > 128) foot = y;
        for (int y = 0; y < man.H; y++)
            for (int x = 0; x < man.W; x++)
            {
                var p = man.Get(x, y);
                if (p.A <= 128) continue;
                // Only how light it was is left of its colours; the side away from the sun is a shade darker.
                float l = (p.R * 0.32f + p.G * 0.5f + p.B * 0.18f) / 255f;
                l = l < 0.22f ? l * 0.7f : 0.24f + (l - 0.22f) * 0.98f + (x < man.W / 2 ? 0.07f : -0.05f);
                c.Set(x + (StatueW - man.W) / 2, y + 28 - foot, Gilt[Math.Clamp((int)(l * Gilt.Length), 0, Gilt.Length - 1)]);
            }
        c.Set(2, 38, edge);
        c.Set(17, 38, edge);
        return c;
    }
}
