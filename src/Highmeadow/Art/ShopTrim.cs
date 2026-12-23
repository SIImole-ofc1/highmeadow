using Highmeadow.Core;
using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

/// <summary>
/// What a shop puts up outside as it gets on: flower pots and a garland over the door, then bunting, a lantern and a gilt
/// edge to its sign, then clipped trees and a board of stars, and at last a red carpet, a crown and a flag on the roof.
/// </summary>
public static partial class Sprites
{
    public static Sprite[] TrimPot = null!;       // [season]
    public static Sprite TrimTopiary = null!, TrimTopiarySnow = null!, TrimLantern = null!, TrimCarpet = null!, TrimMat = null!, TrimBalloons = null!;
    public static Sprite[] TrimGarland = null!;   // [season]
    public static Sprite[] TrimBunting = null!;   // [kind of shop]
    public static Sprite[] TrimStars = null!;     // [0: four stars, 1: five and a crown]
    public static Sprite[] TrimFlag = null!;      // [frame]
    public static Sprite[] ShopSignGilt = null!;  // [kind of shop]
    public const int BuntingW = 62, FlagFrames = 4;

    static void BuildShopTrim()
    {
        BuildWorks();
        TrimPot = Enumerable.Range(0, 4).Select(s => Yard(MakeTrimPot(s), $"trim_pot{s}")).ToArray();
        TrimTopiary = Yard(MakeTopiary(false), "trim_topiary");
        TrimTopiarySnow = Yard(MakeTopiary(true), "trim_topiary_snow");
        TrimLantern = Yard(MakeTrimLantern(), "trim_lantern");
        TrimCarpet = Bake(MakeTrimCarpet(), "trim_carpet");
        TrimMat = Bake(MakeTrimMat(), "trim_mat");
        TrimBalloons = Bake(MakeBalloons(), "trim_balloons");
        TrimGarland = Enumerable.Range(0, 4).Select(s => Bake(MakeTrimGarland(s), $"trim_garland{s}")).ToArray();
        TrimBunting = Enumerable.Range(0, ShopKinds).Select(k => Bake(MakeBunting(k), $"trim_bunting{k}")).ToArray();
        TrimStars = new[] { Bake(MakeStarBoard(4), "trim_stars4"), Bake(MakeStarBoard(5), "trim_stars5") };
        TrimFlag = Enumerable.Range(0, FlagFrames).Select(f => Bake(MakeTrimFlag(f), $"trim_flag{f}")).ToArray();
        ShopSignGilt = Enumerable.Range(0, ShopKinds).Select(k => Bake(MakeGiltSign(k), $"shop_sign_gilt{k}")).ToArray();
    }

    static readonly Color[][] SeasonBlooms =
    {
        new[] { Hex(0xF6A8C8), Hex(0xFFF0A0), Hex(0xE86A9A) }, new[] { Hex(0xE0384A), Hex(0xFFD24A), Hex(0xFFFFFF) },
        new[] { Hex(0xE0782A), Hex(0xF2C14E), Hex(0xB23A5A) }, new[] { Hex(0xD9343E), Hex(0xD9343E), Hex(0xF4F8FC) },
    };

    /// <summary>A terracotta pot with a round bush in it, in the flowers of the season.</summary>
    static Canvas MakeTrimPot(int s)
    {
        var c = new Canvas(11, 15);
        c.Ball(5.5f, 5.5f, 4.6f, 4.2f, LeafGL, LeafG, LeafGD);
        var bloom = SeasonBlooms[s];
        int i = 0;
        foreach (var (x, y) in new[] { (3, 3), (6, 2), (8, 5), (5, 5), (2, 6), (7, 8), (4, 8) }) c.Set(x, y, bloom[i++ % 3]);
        c.Rect(2, 9, 7, 2, Hex(0xD07A4A));
        c.HLine(2, 8, 9, Hex(0xF0A070));
        c.Rect(3, 11, 5, 3, Hex(0xB05E34));
        c.VLine(3, 11, 13, Hex(0xD07A4A));
        if (s == 3) c.HLine(3, 7, 1, Snow);
        return c;
    }

    /// <summary>A little tree clipped into two balls and a point, in a blue glazed pot.</summary>
    static Canvas MakeTopiary(bool snow)
    {
        var c = new Canvas(11, 27);
        Color l = Hex(0x7AC05A), m = Hex(0x3E8A3A), d = Hex(0x1F5426);
        c.VLine(5, 6, 20, Hex(0x6E4426));
        c.Ball(5.5f, 14.5f, 4.6f, 4.2f, l, m, d);
        c.Ball(5.5f, 7, 3.4f, 3.2f, l, m, d);
        c.Ball(5.5f, 2.5f, 1.8f, 1.9f, l, m, d);
        c.Rect(2, 20, 7, 2, Hex(0x5A8AD0));
        c.HLine(2, 8, 20, Hex(0xA8CCF8));
        c.Rect(3, 22, 5, 4, Hex(0x34589E));
        c.VLine(3, 22, 25, Hex(0x5A8AD0));
        c.HLine(3, 7, 24, Hex(0xF2C14E));
        if (snow)
        {
            c.HLine(4, 6, 0, Snow);
            c.HLine(3, 7, 4, Snow);
            c.HLine(3, 8, 10, Snow);
        }
        return c;
    }

    static Canvas MakeTrimLantern()
    {
        var c = new Canvas(7, 11);
        Color iron = Hex(0x3A343C);
        c.HLine(0, 4, 0, iron);
        c.VLine(3, 0, 2, iron);
        c.HLine(1, 5, 3, Hex(0xE0B050));
        c.Rect(1, 4, 5, 5, Hex(0xFFE08A));
        c.VLine(1, 4, 8, iron);
        c.VLine(5, 4, 8, iron);
        c.Rect(3, 5, 1, 3, Hex(0xFFF8DC));
        c.HLine(1, 5, 9, Hex(0xE0B050));
        return c;
    }

    /// <summary>A red runner from the doorstep down to the path, edged with gold.</summary>
    static Canvas MakeTrimCarpet()
    {
        var c = new Canvas(14, 22);
        for (int y = 0; y < 22; y++)
            for (int x = 0; x < 14; x++)
            {
                var col = x is 0 or 13 ? Hex(0x7A1422) : x is 1 or 12 ? Hex(0xF2C14E) : ((x + y) % 4 == 0 ? Hex(0xC83244) : Hex(0xB82236));
                if (y < 2) col = col.Mul(0.72f);
                if (y >= 19) col = y == 21 ? (x % 2 == 0 ? Hex(0xF2C14E) : Color.Transparent) : y == 19 ? Hex(0xF2C14E) : col;
                c.Set(x, y, col);
            }
        return c;
    }

    static Canvas MakeTrimMat()
    {
        var c = new Canvas(13, 5);
        c.Rect(0, 0, 13, 5, Hex(0x5A3A22));
        c.Rect(1, 1, 11, 3, Hex(0xB07A44));
        c.HLine(3, 9, 2, Hex(0xE8C890));
        return c;
    }

    /// <summary>Three balloons on their strings, for the day it opens again.</summary>
    static Canvas MakeBalloons()
    {
        var c = new Canvas(17, 26);
        foreach (int x in new[] { 4, 8, 12 }) c.Line(x, 9, 8, 25, Hex(0xF4ECD8));
        c.Ball(4, 7, 3.6f, 4.2f, Hex(0xFF9AA0), Hex(0xE0384A), Hex(0x9A1E30));
        c.Ball(12.5f, 8, 3.6f, 4.2f, Hex(0xA8D0FF), Hex(0x4A86E0), Hex(0x24489A));
        c.Ball(8.5f, 4.5f, 3.6f, 4.2f, Hex(0xFFF4B0), Hex(0xF2C14E), Hex(0xB07A1E));
        foreach (var (x, y) in new[] { (3, 5), (7, 2), (11, 6) }) c.Set(x, y, Color.White);
        return c;
    }

    /// <summary>Leaves and flowers wound over a door.</summary>
    static Canvas MakeTrimGarland(int s)
    {
        var c = new Canvas(19, 9);
        for (int i = 0; i <= 18; i++)
        {
            float t = i / 18f;
            int y = (int)MathF.Round(1 + 5 * MathF.Pow(2 * t - 1, 4));
            c.Set(i, y, i % 3 == 0 ? LeafGL : LeafG);
            c.Set(i, y + 1, LeafGD);
            if (i % 2 == 0) c.Set(i, Math.Max(0, y - 1), LeafG);
        }
        int k = 0;
        foreach (int i in new[] { 1, 4, 7, 9, 11, 14, 17 })
        {
            int y = (int)MathF.Round(1 + 5 * MathF.Pow(2 * (i / 18f) - 1, 4));
            var col = SeasonBlooms[s][k++ % 3];
            c.Set(i, y, col);
            c.Set(i + 1, y, col.Mul(0.8f));
        }
        return c;
    }

    /// <summary>Little flags on a line, sagging from one corner of the house to the other, in the shop's colours.</summary>
    static Canvas MakeBunting(int k)
    {
        var c = new Canvas(BuntingW, 13);
        var (stripe, light) = AwningColours[k];
        for (int x = 0; x < BuntingW; x++)
        {
            float t = x / (BuntingW - 1f);
            int y = (int)MathF.Round(6 * 4 * t * (1 - t));
            c.Set(x, y, Hex(0x4A3428));
            int f = (x - 1) % 6;
            if (f is < 0 or > 4) continue;
            var col = ((x - 1) / 6 % 3) switch { 0 => stripe, 1 => light, _ => Hex(0xF2C14E) };
            int tall = f switch { 0 or 4 => 2, 1 or 3 => 4, _ => 6 };
            for (int i = 1; i <= tall; i++) c.Set(x, y + i, i == tall ? col.Mul(0.72f) : col);
        }
        return c;
    }

    static void TinyStar(Canvas c, int x, int y, Color l, Color d)
    {
        c.Set(x + 1, y, l);
        c.HLine(x, x + 2, y + 1, l);
        c.Set(x, y + 2, d);
        c.Set(x + 2, y + 2, d);
    }

    /// <summary>A lacquered board with the shop's stars on it, and a crown on that when it has all five.</summary>
    static Canvas MakeStarBoard(int stars)
    {
        int w = stars * 5 + 5, crown = stars == 5 ? 6 : 0;
        var c = new Canvas(w, 8 + crown);
        c.Rect(0, crown, w, 8, Outline);
        c.Rect(1, crown + 1, w - 2, 6, stars == 5 ? Hex(0x8A1F2E) : Hex(0x1F5450));
        c.HLine(1, w - 2, crown + 1, Hex(0xF2BE3E));
        c.HLine(1, w - 2, crown + 6, Hex(0x9C5E1A));
        for (int i = 0; i < stars; i++) TinyStar(c, 3 + i * 5, crown + 2, Hex(0xFFF0A8), Hex(0xE0A02E));
        if (crown > 0)
        {
            int m = w / 2;
            c.Rect(m - 5, 2, 11, 5, Outline);
            c.HLine(m - 4, m + 4, 5, Hex(0xD8962A));
            c.HLine(m - 4, m + 4, 4, Hex(0xFFE27A));
            foreach (int x in new[] { m - 4, m, m + 4 }) { c.Set(x, 3, Hex(0xFFE27A)); c.Set(x, 2, Hex(0xFFE27A)); }
            c.Set(m, 1, Outline);
            c.Set(m, 2, Hex(0xE0384A));
            foreach (int x in new[] { m - 2, m + 2 }) { c.Set(x, 2, Color.Transparent); }
        }
        return c;
    }

    /// <summary>A long red pennant on a gilt pole, flying.</summary>
    static Canvas MakeTrimFlag(int frame)
    {
        var c = new Canvas(24, 26);
        c.VLine(1, 1, 25, Hex(0x9C5E1A));
        c.VLine(2, 1, 25, Hex(0xF2C14E));
        c.Rect(1, 0, 2, 2, Hex(0xFFF0A8));
        for (int x = 3; x < 23; x++)
        {
            float t = (x - 3) / 20f, wave = MathF.Sin(t * 5.5f - frame * MathF.Tau / FlagFrames) * (0.4f + 2 * t);
            int half = (int)MathF.Round(4.4f * (1 - t * 0.85f)), mid = 7 + (int)MathF.Round(wave);
            float lit = 0.86f + 0.22f * MathF.Cos(t * 5.5f - frame * MathF.Tau / FlagFrames);
            for (int y = mid - half; y <= mid + half; y++) c.Set(x, y, (Math.Abs(y - mid) <= half / 3 ? Hex(0xF2C14E) : Hex(0xC02A3C)).Mul(lit));
            c.Set(x, mid - half - 1, Outline);
            c.Set(x, mid + half + 1, Outline);
        }
        return c;
    }

    /// <summary>The sign on its bracket again, larger in effect: gilt all round, and gleaming.</summary>
    static Canvas MakeGiltSign(int k)
    {
        var c = MakeShopSign(k);
        for (int x = 0; x < 12; x++) { c.Set(x, 2, Hex(0xFFE27A)); c.Set(x, 12, Hex(0xB0701E)); }
        for (int y = 2; y < 13; y++) { c.Set(0, y, Hex(0xF2C14E)); c.Set(11, y, Hex(0xD8962A)); }
        foreach (var (x, y) in new[] { (0, 2), (11, 2), (0, 12), (11, 12) }) c.Set(x, y, Hex(0xFFF6C8));
        // A pendant under it.
        c.VLine(5, 13, 14, Hex(0xD8962A));
        c.VLine(6, 13, 14, Hex(0xF2C14E));
        c.Set(5, 15, Hex(0xF2C14E));
        c.Set(6, 15, Hex(0xFFE27A));
        return c;
    }
}
