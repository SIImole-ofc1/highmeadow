using Highmeadow.Engine;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Highmeadow.Engine.ColorX;

namespace Highmeadow.Art;

public static partial class Sprites
{
    public static Texture2D[][] Pine = null!;    // [season][variant] 32x48
    public static Texture2D[][] Birch = null!;   // [season][variant] 32x48
    public static Texture2D[] Stump = null!;     // [pine, birch] 16x16
    public static Texture2D[][] Rock = null!;    // [season][variant] 16x16
    public static Texture2D[] Boulder = null!;   // [season] 24x22
    public static Texture2D[][] Weed = null!;    // [season][variant]
    public static Texture2D[] Twig = null!;      // [variant]
    public static Texture2D[][] Flower = null!;  // [season][variant]
    public static Texture2D[] Fence = null!;     // [season]
    public static Texture2D[] Lantern = null!;   // [season] 16x32
    public static Texture2D[][] Bush = null!;    // [season][variant]
    public static Texture2D[] Bench = null!;     // [season] 32x16
    public static Texture2D[] Lilypad = null!;   // [variant]

    static readonly Color TrunkDark = Hex(0x3E2716), Trunk = Hex(0x5A3B24), TrunkLight = Hex(0x7A5233);

    static void BuildNature()
    {
        Pine = new Texture2D[4][];
        Birch = new Texture2D[4][];
        Rock = new Texture2D[4][];
        Boulder = new Texture2D[4];
        Weed = new Texture2D[4][];
        Flower = new Texture2D[4][];
        Fence = new Texture2D[4];
        Lantern = new Texture2D[4];
        Bush = new Texture2D[4][];
        Bench = new Texture2D[4];
        for (int s = 0; s < 4; s++)
        {
            Pine[s] = Enumerable.Range(0, 3).Select(v => Bake(MakePine(s, v), $"pine{s}{v}")).ToArray();
            Birch[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeBirch(s, v), $"birch{s}{v}")).ToArray();
            Rock[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeRock(s, v), $"rock{s}{v}")).ToArray();
            Boulder[s] = Bake(MakeBoulder(s), $"boulder{s}");
            Weed[s] = Enumerable.Range(0, 3).Select(v => Bake(MakeWeed(s, v), $"weed{s}{v}")).ToArray();
            Flower[s] = Enumerable.Range(0, 8).Select(v => Bake(v < 4 ? MakeFlower(s, v) : MakeFlowerMore(s, v), $"flower{s}{v}")).ToArray();
            Fence[s] = Bake(MakeFence(s), $"fence{s}");
            Lantern[s] = Bake(MakeLantern(s), $"lantern{s}");
            Bush[s] = Enumerable.Range(0, 2).Select(v => Bake(MakeBush(s, v), $"bush{s}{v}")).ToArray();
            Bench[s] = Bake(MakeBench(s), $"bench{s}");
        }
        Stump = new[] { Bake(MakeStump(false), "stump0"), Bake(MakeStump(true), "stump1") };
        Twig = new[] { Bake(MakeTwig(0), "twig0"), Bake(MakeTwig(1), "twig1") };
        Lilypad = Enumerable.Range(0, 3).Select(v => Bake(MakeLilypad(v), $"lily{v}")).ToArray();
    }

    /// <summary>Adds snow on every painted pixel that has open sky above it.</summary>
    static void SnowCap(Canvas c, int minY = 0, float drip = 0.5f, int seed = 0)
    {
        var top = new List<(int, int)>();
        for (int y = minY; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                if (c.Has(x, y) && !c.Has(x, y - 1)) top.Add((x, y));
        foreach (var (x, y) in top)
        {
            c.Set(x, y, Snow);
            if (H(x, y, seed + 77) < drip) c.Tint(x, y + 1, SnowShade);
        }
    }

    static Canvas MakePine(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(32, 48);

        // Trunk with a little root flare.
        c.Rect(14, 38, 4, 9, Trunk);
        c.VLine(14, 38, 46, TrunkLight);
        c.VLine(17, 38, 46, TrunkDark);
        c.Set(13, 46, Trunk);
        c.Set(18, 46, TrunkDark);

        int j = v - 1;
        var tiers = new (int Top, int Bottom, int Half)[]
        {
            (22, 41, 14 + (v == 2 ? -1 : 0)),
            (14, 32, 11 + j),
            (7, 23, 8),
            (1, 14, 5),
        };

        for (int t = 0; t < tiers.Length; t++)
        {
            var (top, bottom, half) = tiers[t];
            for (int y = top; y <= bottom; y++)
            {
                float k = (y - top) / (float)(bottom - top);
                int hw = (int)MathF.Round(1 + k * (half - 1));
                if ((y + v + t) % 3 == 0 && hw > 2) hw--;
                for (int x = 16 - hw; x <= 15 + hw; x++)
                {
                    float rel = (x - 15.5f) / (hw + 0.5f);
                    Color col = rel < -0.3f ? p.PineLight : rel > 0.4f ? p.PineDark : p.Pine;
                    float n = H(x, y, 1000 + v);
                    if (n < 0.08f) col = p.PineDark;
                    else if (n > 0.93f && rel < 0.2f) col = p.PineLight;
                    c.Set(x, y, col);
                }
            }
            // Ragged hanging needles along the bottom edge.
            for (int x = 16 - half + 1; x <= 15 + half - 1; x += 2)
                if (H(x, t, 1010 + v) > 0.35f) c.Set(x, bottom + 1, (x - 15.5f) < 0 ? p.Pine : p.PineDark);

            // Shadow cast onto the tier below.
            if (t > 0)
            {
                for (int x = 16 - half; x <= 15 + half; x++)
                    for (int dy = 2; dy <= 3; dy++)
                        c.Tint(x, bottom + dy, p.PineDark);
            }
        }

        if (s == 0)
        {
            // Fresh spring tips.
            for (int y = 0; y < 42; y++)
                for (int x = 0; x < 32; x++)
                    if (c.Has(x, y) && !c.Has(x, y - 1) && H(x, y, 1020) < 0.5f) c.Set(x, y, Hex(0x6DA867));
        }

        c.Outline(Hex(0x14291F));
        if (p.Snow) SnowCap(c, 0, 0.6f, 1030 + v);
        return c;
    }

    static Canvas MakeBirch(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(32, 48);
        Color bark = Hex(0xE8E4DA), barkLight = Hex(0xF6F3EC), barkShade = Hex(0xBDB6A8), mark = Hex(0x3A3530);

        bool bare = p.Snow;
        int trunkTop = bare ? 6 : 20;
        for (int y = trunkTop; y <= 46; y++)
        {
            bool thin = y < 18;
            c.Set(15, y, barkLight);
            c.Set(16, y, bark);
            if (!thin) c.Set(17, y, barkShade);
        }
        for (int y = trunkTop + 2; y <= 45; y += 1)
        {
            if (H(y, v, 1100) < 0.22f)
            {
                int mx = H(y, v, 1101) < 0.5f ? 15 : 16;
                c.Set(mx, y, mark);
                c.Set(mx + 1, y, mark);
            }
        }
        c.Set(14, 46, barkShade);
        c.Set(18, 46, barkShade);

        if (bare)
        {
            Color twig = Hex(0x8C7E72);
            var branches = new (int, int, int, int)[]
            {
                (16, 22, 8, 13), (16, 20, 24, 12), (16, 15, 10, 7), (16, 13, 22, 6), (15, 26, 10, 22), (17, 25, 23, 21),
            };
            foreach (var (x0, y0, x1, y1) in branches) c.Line(x0, y0, x1 + v - 1, y1, twig);
            c.Line(9, 13, 7, 10, twig);
            c.Line(23, 12, 26, 10, twig);
            c.Line(10, 7, 9, 4, twig);
            c.Line(22, 6, 24, 3, twig);
            c.Outline(Hex(0x3A302A));
            SnowCap(c, 0, 0.3f, 1110 + v);
            return c;
        }

        c.Line(17, 30, 21, 26, barkShade);

        var blobs = new (float X, float Y, float Rx, float Ry)[]
        {
            (16, 10, 7, 6), (10, 16, 6.5f, 5.5f), (22, 15, 6.5f, 5.5f), (12, 22, 6, 4.5f), (20, 22, 6, 4.5f), (16, 17, 7.5f, 6.5f),
        };
        foreach (var (bx, by, rx, ry) in blobs)
        {
            float jx = (H((int)bx, v, 1120) - 0.5f) * 2, jy = (H((int)by, v, 1121) - 0.5f) * 2;
            c.Ball(bx + jx, by + jy, rx, ry, p.LeafLight, p.Leaf, p.LeafDark, 0.3f, -0.25f);
        }
        // Leaf texture
        for (int y = 0; y < 30; y++)
            for (int x = 0; x < 32; x++)
            {
                if (!c.Has(x, y) || x is >= 15 and <= 17 && y > 24) continue;
                float n = H(x, y, 1130 + v);
                if (n < 0.07f) c.Set(x, y, p.LeafDark);
                else if (n > 0.94f) c.Set(x, y, p.LeafLight);
            }
        if (s == 2)
        {
            // A few leaves already on their way down.
            c.Set(7, 28, p.LeafLight);
            c.Set(25, 30, p.Leaf);
        }
        c.Outline(s == 2 ? Hex(0x5A2A14) : Hex(0x1E3A1A));
        return c;
    }

    static Canvas MakeStump(bool birch)
    {
        var c = new Canvas(16, 16);
        Color side = birch ? Hex(0xE2DDD2) : Trunk, sideDark = birch ? Hex(0xB5AE9F) : TrunkDark;
        c.Rect(3, 8, 10, 6, side);
        c.VLine(3, 8, 13, birch ? Hex(0xF6F3EC) : TrunkLight);
        c.VLine(12, 8, 13, sideDark);
        if (birch)
        {
            c.Set(5, 10, Hex(0x3A3530));
            c.Set(6, 10, Hex(0x3A3530));
            c.Set(9, 12, Hex(0x3A3530));
        }
        c.Set(2, 13, side);
        c.Set(13, 13, sideDark);
        c.Ellipse(8, 8, 5, 2.6f, Hex(0xC9A274));
        c.Ellipse(8, 8, 3, 1.4f, Hex(0xB08A5E));
        c.Set(8, 8, Hex(0x9B7652));
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeRock(int s, int v)
    {
        var c = new Canvas(16, 16);
        float rx = 5.2f + v * 0.6f, ry = 4f + (v == 2 ? -0.6f : 0.2f);
        c.Ball(8, 10.5f, rx, ry, StoneLight, Stone, StoneDark);
        c.Set(6, 8, StoneHi);
        c.Set(7, 8, StoneHi);
        c.Set(5, 9, StoneHi);
        if (v != 1)
        {
            c.Set(9, 10, StoneDark);
            c.Set(10, 11, StoneDark);
        }
        if (s is 0 or 1)
        {
            c.Set(10, 8, Hex(0x6E9A4A));
            c.Set(11, 8, Hex(0x6E9A4A));
        }
        c.Outline(Hex(0x3A3B46));
        if (Pal[s].Snow) SnowCap(c, 0, 0.5f, 1200 + v);
        return c;
    }

    static Canvas MakeBoulder(int s)
    {
        var c = new Canvas(24, 22);
        c.Ball(12, 14, 10.5f, 7, StoneLight, Stone, StoneDark);
        c.Ball(8, 10, 6, 5.5f, StoneLight, Stone, StoneDark);
        c.Ball(15, 9.5f, 6, 5, StoneLight, Stone, StoneDark);
        c.Line(12, 9, 13, 14, StoneDark);
        c.Line(13, 14, 11, 18, StoneDark);
        c.Set(6, 7, StoneHi);
        c.Set(7, 6, StoneHi);
        c.Set(14, 6, StoneHi);
        c.Set(13, 7, StoneHi);
        if (s is 0 or 1)
        {
            for (int x = 6; x < 18; x++)
                if (H(x, 0, 1300) < 0.4f) c.Tint(x, 6 + (int)(H(x, 1, 1301) * 2), Hex(0x6E9A4A));
        }
        c.Outline(Hex(0x3A3B46));
        if (Pal[s].Snow) SnowCap(c, 0, 0.6f, 1310);
        return c;
    }

    static Canvas MakeWeed(int s, int v)
    {
        var c = new Canvas(16, 16);
        Color dark, mid, light;
        switch (s)
        {
            case 2: dark = Hex(0x6E5E2E); mid = Hex(0x8F7C3C); light = Hex(0xB09A52); break;
            case 3: dark = Hex(0x7A6A58); mid = Hex(0x8C7B66); light = Hex(0xA69580); break;
            default: dark = Hex(0x3C7431); mid = Hex(0x55933F); light = Hex(0x78B556); break;
        }
        int blades = 5 + v;
        for (int b = 0; b < blades; b++)
        {
            float a = -MathHelper.PiOver2 + (b - (blades - 1) / 2f) * 0.42f + (H(b, v, 1400) - 0.5f) * 0.3f;
            float len = 5 + H(b, v, 1401) * 4;
            int tx = (int)MathF.Round(8 + MathF.Cos(a) * len), ty = (int)MathF.Round(14 + MathF.Sin(a) * len);
            c.Line(8, 14, tx, ty, b % 2 == 0 ? mid : light);
            c.Set(tx, ty, light);
        }
        c.Set(7, 14, dark);
        c.Set(8, 14, dark);
        c.Set(9, 14, dark);
        if (v == 1 && s is 0 or 1)
        {
            c.Rect(10, 5, 2, 2, Hex(0xF2D14B));
            c.Set(11, 5, Hex(0xFFF0A0));
        }
        c.Outline(s == 3 ? Hex(0x4A3E34) : Hex(0x24421C));
        if (Pal[s].Snow) SnowCap(c, 0, 0.2f, 1410 + v);
        return c;
    }

    static Canvas MakeTwig(int v)
    {
        var c = new Canvas(16, 16);
        if (v == 0)
        {
            c.Line(3, 12, 12, 8, Wood, 2);
            c.Line(3, 12, 12, 8, WoodLight);
            c.Line(8, 10, 10, 6, Wood);
        }
        else
        {
            c.Line(2, 10, 13, 11, Wood, 2);
            c.Line(2, 10, 13, 11, WoodLight);
            c.Line(6, 10, 5, 7, Wood);
            c.Line(10, 11, 12, 8, Wood);
        }
        c.Outline(Outline);
        return c;
    }

    static Canvas MakeFlower(int s, int v)
    {
        var p = Pal[s];
        var c = new Canvas(16, 16);
        Color stem = s == 2 ? Hex(0x6E7434) : Hex(0x3F7A33);
        if (p.Snow)
        {
            c.Ball(8, 12, 5, 3, Snow, Hex(0xE2EAF3), SnowShade);
            c.Line(8, 9, 7, 5, Hex(0x8C7B66));
            c.Line(7, 5, 6, 4, Hex(0x8C7B66));
            c.Outline(Hex(0x9AA9BF));
            return c;
        }
        var heads = v switch
        {
            0 => new[] { (5, 7), (9, 5), (12, 9) },
            1 => new[] { (6, 6), (10, 8) },
            2 => new[] { (4, 9), (8, 5), (11, 7), (8, 10) },
            _ => new[] { (7, 6), (11, 5), (5, 10) },
        };
        var color = p.Flowers[v % 4];
        foreach (var (hx, hy) in heads) c.Line(hx, hy, 8, 14, stem);
        c.Set(6, 12, Hex(0x5A9A40));
        c.Set(10, 12, Hex(0x5A9A40));
        foreach (var (hx, hy) in heads)
        {
            c.Set(hx - 1, hy, color);
            c.Set(hx + 1, hy, color);
            c.Set(hx, hy - 1, color);
            c.Set(hx, hy + 1, color.Mul(0.8f));
            c.Set(hx, hy, color == Hex(0xF7F4EA) || v == 2 ? Hex(0xF2C14E) : color.Mul(1.2f));
        }
        return c;
    }

    static Canvas MakeFence(int s)
    {
        var c = new Canvas(16, 16);
        // Rails
        c.HLine(0, 15, 5, WoodLight);
        c.HLine(0, 15, 6, Wood);
        c.HLine(0, 15, 10, WoodLight);
        c.HLine(0, 15, 11, Wood);
        // Post
        c.Rect(6, 3, 3, 12, Wood);
        c.VLine(6, 3, 14, WoodHi);
        c.VLine(8, 3, 14, WoodDark);
        c.Set(7, 2, WoodLight);
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            c.HLine(0, 15, 4, Snow);
            c.HLine(6, 8, 1, Snow);
            c.Set(7, 0, Snow);
        }
        return c;
    }

    static Canvas MakeLantern(int s)
    {
        var c = new Canvas(16, 32);
        Color iron = Hex(0x3D3A3A), ironLight = Hex(0x5C5858);
        c.Rect(7, 12, 2, 17, iron);
        c.VLine(7, 12, 28, ironLight);
        c.Rect(5, 28, 6, 3, StoneDark);
        c.HLine(5, 10, 28, Stone);
        // Lamp box
        c.Rect(4, 4, 8, 9, iron);
        c.Rect(5, 5, 6, 7, Hex(0xF7D57A));
        c.Rect(5, 5, 2, 3, Hex(0xFFF1C2));
        c.VLine(7, 5, 11, iron);
        c.VLine(8, 5, 11, iron);
        // Roof
        c.Poly(iron, new Vector2(3, 4.5f), new Vector2(8, 0), new Vector2(13, 4.5f));
        c.Set(7, 0, ironLight);
        c.Outline(Outline);
        if (Pal[s].Snow) SnowCap(c, 0, 0.2f, 1500);
        return c;
    }

    static Canvas MakeBush(int s, int v)
    {
        var c = new Canvas(16, 16);
        var p = Pal[s];
        if (p.Snow)
        {
            c.Ball(8, 10, 7, 5.5f, Snow, Hex(0xE2EAF3), SnowShade);
            c.Line(4, 7, 3, 4, Hex(0x6B5444));
            c.Line(11, 6, 13, 3, Hex(0x6B5444));
            c.Outline(Hex(0x8D9BB3));
            return c;
        }
        Color dark, mid, light;
        if (s == 2)
        {
            dark = Hex(0x8A3524);
            mid = Hex(0xB54E33);
            light = Hex(0xD9774A);
        }
        else
        {
            dark = Hex(0x2F6A2C);
            mid = Hex(0x438A3A);
            light = Hex(0x62A84C);
        }
        c.Ball(8, 10, 7, 5.5f, light, mid, dark);
        c.Ball(5, 9, 3.5f, 3, light, mid, dark);
        c.Ball(11, 8.5f, 3.5f, 3, light, mid, dark);
        for (int i = 0; i < 10; i++)
        {
            int x = 2 + (int)(H(i, v, 1600) * 12), y = 5 + (int)(H(i, v, 1601) * 9);
            c.Tint(x, y, H(i, v, 1602) < 0.5f ? dark : light);
        }
        if (s == 1)
        {
            foreach (var (bx, by) in new[] { (5, 9), (9, 7), (11, 11), (7, 12) })
            {
                c.Set(bx + v, by, Hex(0xD93B3B));
                c.Set(bx + v, by - 1, Hex(0xF27A6E));
            }
        }
        if (s == 0)
        {
            foreach (var (bx, by) in new[] { (6, 7), (10, 9), (8, 12) })
                c.Set(bx + v, by, Hex(0xFBF3F6));
        }
        c.Outline(Hex(0x1C3A1A));
        return c;
    }

    static Canvas MakeBench(int s)
    {
        var c = new Canvas(32, 16);
        // Legs and back posts
        c.Rect(4, 2, 2, 13, WoodDark);
        c.Rect(26, 2, 2, 13, WoodDark);
        // Backrest
        c.Rect(2, 3, 28, 2, WoodLight);
        c.HLine(2, 29, 4, Wood);
        c.Rect(2, 6, 28, 2, WoodLight);
        c.HLine(2, 29, 7, Wood);
        // Seat
        c.Rect(1, 9, 30, 3, WoodHi);
        c.HLine(1, 30, 11, Wood);
        c.HLine(1, 30, 12, WoodDark);
        c.Outline(Outline);
        if (Pal[s].Snow)
        {
            c.HLine(2, 29, 2, Snow);
            c.HLine(1, 30, 8, Snow);
        }
        return c;
    }

    static Canvas MakeLilypad(int v)
    {
        var c = new Canvas(16, 16);
        c.Ball(8, 9, 5.5f, 3.6f, Hex(0x6DB85E), Hex(0x4E9A48), Hex(0x3A7A38));
        // Notch
        c.Set(9, 8, Color.Transparent);
        c.Set(10, 7, Color.Transparent);
        c.Set(11, 7, Color.Transparent);
        c.Set(10, 8, Color.Transparent);
        c.Set(9, 9, Hex(0x3A7A38));
        c.Outline(Hex(0x2C5E2E));
        if (v == 2)
        {
            c.Set(6, 7, Hex(0xF2A0C0));
            c.Set(5, 8, Hex(0xF2A0C0));
            c.Set(7, 8, Hex(0xF2A0C0));
            c.Set(6, 9, Hex(0xE07AA0));
            c.Set(6, 8, Hex(0xF2D14B));
        }
        return c;
    }
}
